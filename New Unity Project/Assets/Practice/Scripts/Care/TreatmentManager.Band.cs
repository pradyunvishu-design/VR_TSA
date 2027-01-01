using UnityEngine;
using BandStep = First180.Practice.BandPractice.Step;
using BandSignal = First180.Practice.BandPractice.Signal;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        internal readonly BandPractice band = new BandPractice();
        TreatmentTool attachedBand;
        TreatmentTarget attachedSite;

        // Pick up where the wearer is, even after pausing, loss of tracking
        // or a change between controllers. Never resume through a barrier.
        internal bool FindBand(Ray ray,Transform hand,bool choose)
        {
            if (held || !attachedBand || !attachedBand.Fitted || !attachedBand.Accessible ||
                !attachedSite || !attachedSite.isActiveAndEnabled || !room || room.Suspended ||
                !room.EmergencyActive || !band.Attached || band.Phase==BandStep.Complete ||
                room.encounter.SelectedPatient!=attachedSite.patientId || !hand) return false;
            var eye=Camera.main;
            Vector3 target=attachedSite.transform.position;
            if (!eye || (eye.transform.position-target).sqrMagnitude>2.65f*2.65f ||
                !Visible(eye.transform.position,attachedSite)) return false;
            if (Assisted)
            {
                var toward=target-ray.origin;
                float distance=Vector3.Dot(toward,ray.direction);
                if (!(distance>.025f && distance<2.55f) ||
                    (toward-ray.direction*distance).sqrMagnitude>.124f*.124f || !Visible(ray.origin,attachedSite))
                    return false;
            }
            else
            {
                var glove=hand.GetComponentInChildren<ResponderHand>(true);
                var pinch=glove && glove.Valid ? glove.Pinch.position : hand.position+hand.forward*.08f;
                if ((target-pinch).sqrMagnitude>.155f*.155f || !Visible(pinch,attachedSite)) return false;
            }
            if (choose) Take(attachedBand,hand,true);
            return !choose || held==attachedBand;
        }
        public string BandStage => band.Phase.ToString();
        Vector3 strapStart;
        Quaternion lastTurn;
        float badBand, reverseTravel;
        public float ApplicationTime => band.LockedAt;

        bool BandGrip => held && held.actionId == "tourniquet" && band.Attached;
        bool BandSupport => BandGrip && (band.Phase == BandStep.Pull || band.Phase == BandStep.Clip);

        // Signed rotation about the actual rod normal. A turn starts in the user's own
        // neutral wrist pose. Releasing and regripping never supplies a free rotation.
        static float Roll(Quaternion from, Quaternion to, Vector3 normal)
        {
            var delta = to * Quaternion.Inverse(from);
            float projection = delta.x*normal.x + delta.y*normal.y + delta.z*normal.z;
            float angle = 2f * Mathf.Atan2(projection,delta.w) * Mathf.Rad2Deg;
            return angle > 180f ? angle - 360f : angle < -180f ? angle + 360f : angle;
        }

        void HandleBandGrip()
        {
            if (held.Art) held.Art.gameObject.SetActive(!band.Attached);
            if (!band.Attached) return;
            if (!room.Assessment)
                Report(band.Phase switch
                {
                    BandStep.Pull => "The buckle is fastened. Pull the strap snug before using the rod.",
                    BandStep.Turn => "Turn the rod until there is no new bleeding. Regrip as needed.",
                    BandStep.Clip => "No new bleeding. Secure the rod in the clip.",
                    BandStep.Time => "Mark the application time for EMS. Leave the device in place.",
                    _ => "The time is recorded. Leave the device in place."
                });
        }

        void StopBand(bool technical)
        {
            badBand = 0;
            band.Stop(technical);
            if (held && held.Art) held.Art.gameObject.SetActive(!held.Fitted);
        }

        void UseBand(in ToolFrame frame)
        {
            var action = held.actionId;
            ShowAim(frame, "Alignment", Centering(frame), 0f, .5f);
            var attempt = room.encounter;
            if (attempt.Has(action)) return;
            var t = frame.target;
            int selected = attempt.SelectedPatient;
            bool person = t && t.patientId==selected;
            if (attempt.Evaluate(action) != CareDecision.Recorded)
            {
                if (!frame.pressed || !person) { latched = false; badBand = 0; }
                else if (!latched && (badBand+=frame.dt)>=.29f)
                {
                    latched = true;
                    Commit(action);
                }
                return;
            }

            var site = SiteFor(selected,action);
            if (!site || selected < 0 || selected >= room.patients.Length) return;
            var actor = room.CastStage ? room.CastStage.ActorFor(room.patients[selected].transform) : null;
            var normal = actor && actor.BandNormal.sqrMagnitude > .5f ? actor.BandNormal : Outward(site);
            bool placed = site == t && (frame.assisted || Vector3.Dot(frame.axis,-normal) > .20f);
            var seat = site.transform.position;
            var device = actor ? actor.AppliedBand : null;
            var spindle = device && device.Windlass ? device.Windlass.position : seat;
            var tab = device ? device.StrapTip : seat;
            var clip = device ? device.ClipPoint : seat;
            if (held.Desktop && !band.Attached)
                held.PresentAt(frame.pressed && person?t:null,-normal,frame.dt,false);

            bool reach = frame.assisted ? placed : Visible(frame.tip,site) &&
                Vector3.Distance(frame.tip,spindle)<.166f;
            bool atTab = frame.assisted ? placed : frame.secondaryVisible && Vector3.Distance(frame.pinch,tab) < .118f;
            bool atClip = frame.assisted ? placed : frame.secondaryVisible && Vector3.Distance(frame.pinch,clip) < .115f;
            var pull = frame.pinch - seat - strapStart;
            // Permit a sideways or outward draw. Pushing through the simulated arm
            // cannot tighten the strap even if the total distance would qualify.
            float draw = !frame.assisted && Vector3.Dot(pull,normal) < -.027f ? -1f : pull.magnitude;
            float delta = !frame.assisted && band.Touching && band.Phase==BandStep.Turn ?
                Roll(lastTurn,frame.orientation,normal) : 0f;
            if (!frame.assisted && BandSupport && !frame.secondaryVisible)
            {
                band.Stop(true);
                status = "Second controller lost. Reconnect or use one-hand controls.";
                return;
            }
            var before = band.Phase;
            float rotation = band.Rotation;
            var signal = band.Input(frame.assisted,frame.pressed,frame.secondary,person,placed,atTab,reach,atClip,
                draw,delta,frame.dt,room.elapsed,room.Visit.story);
            lastTurn = frame.orientation;
            progress = band.Phase == BandStep.Pull ? band.Stroke : 0;
            // Keep the applied rod's raw rotation independent of the hidden
            // load. Its goal and remaining travel belong to Training only.
            if (before == BandStep.Pull)
            {
                float pullAmount = signal == BandSignal.Taut ? 1f : band.Stroke;
                skill.Display(action, "Strap travel", pullAmount, pullAmount, .95f);
            }
            else if (before == BandStep.Turn)
            {
                reverseTravel += Mathf.Max(0f, rotation - band.Rotation);
                skill.Display(action, "Rod rotation", band.Rotation / 180f, band.Tension,
                    band.Tension > 0f ? band.Rotation / band.Tension / 180f : 1f);
            }
            if (signal == BandSignal.Enough)
                skill.Motion(action, reverseTravel <= 8f);
            else if (signal is BandSignal.Taut or BandSignal.Clipped or BandSignal.Timed)
                skill.Motion(action, true);
            else if (signal == BandSignal.Buckled)
                skill.Motion(action, skill.InZone);
            else if (signal is BandSignal.Misplaced or BandSignal.EarlyClip or BandSignal.Lost)
                skill.Motion(action, false);
            switch (signal)
            {
                case BandSignal.Misplaced:
                    Miss("Locate the arm wound. Choose a point toward the shoulder, avoiding the wound and joint.");
                    break;
                case BandSignal.Buckled:
                    attachedBand=held;
                    attachedSite=site;
                    held.RemainAt(site.transform);
                    HandleBandGrip();
                    Emit("band.buckle");
                    Pulse(.22f);
                    Note("band_site","Band placed clear of the wound and joint");
                    Report(frame.assisted ? "Hold R or the upper face button over the strap to pull it tight." :
                        "Use your free trigger at the strap end. Draw it away with a short, controlled pull.");
                    break;
                case BandSignal.Grasp:
                    if (band.Phase==BandStep.Pull) strapStart = frame.pinch - seat;
                    Pulse(.13f,.032f,band.Phase==BandStep.Pull);
                    break;
                case BandSignal.Lost:
                    Report("Keep the strap in your grip until it is snug. Try again.");
                    break;
                case BandSignal.Taut:
                    Emit("band.strap");
                    Pulse(.33f,.054f,true);
                    Note("band_taut","Strap tensioned");
                    Report(frame.assisted ? "Release, then hold F or the trigger at the rod. Watch for a change in bleeding." :
                        "Hold the rod with your trigger. Rotate gently, release and regrip until no new blood appears.");
                    break;
                case BandSignal.EarlyClip:
                    Miss("Bleeding continues. Tighten the rod until bleeding stops before securing it.");
                    break;
                case BandSignal.Enough:
                    room.Primary?.Course?.SetFlowStopped();
                    room.encounter.Note("flow_stopped",room.elapsed,"No new blood visible",ActionKind.Condition);
                    room.observation = "No fresh blood appears on the dressing.";
                    Report(frame.assisted ? "No new bleeding. Release, then hold R or the upper face button to secure the clip." :
                        "No new bleeding. Secure the rod with the free trigger at the clip.");
                    break;
                case BandSignal.Clipped:
                    room.Primary?.Course?.SecureWindlass();
                    room.encounter.Note("band_locked",band.LockedAt,"Windlass secured",ActionKind.Milestone);
                    Emit("band.lock");
                    Pulse(.36f,.045f,true);
                    Report("Release, then mark the time on the tab with F or trigger. Leave the device in place.");
                    break;
                case BandSignal.Timed:
                    Note("time_tab","Marked application at " + CaseMetrics.Time(band.LockedAt));
                    Emit("band.mark");
                    Commit(action);
                    break;
            }
        }
    }
}
