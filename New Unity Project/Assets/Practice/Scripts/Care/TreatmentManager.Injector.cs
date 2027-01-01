using UnityEngine;
using Signal = First180.Practice.InjectorPractice.Signal;
using Phase = First180.Practice.InjectorPractice.Phase;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        InjectorPractice injector = new InjectorPractice();
        Vector3 capOrigin, lastInjectorAxis;
        TreatmentTarget injectionSite;
        TreatmentTarget trainerApproach;
        Vector3 initialTip;
        Quaternion initialTurn;
        float approachSeconds;
        bool retryDrill, cancelReach;
        float guardView;
        TreatmentTool retainedTrainer;
        internal bool InspectionDue => injector.State==Phase.Guard || injector.State==Phase.Lift;
        internal string InspectionHint => retainedTrainer ?
            held ? "Release the tool. Press E or grip to recheck the retained trainer." :
            "Your used trainer is retained. Press E or grip to take it back for inspection." :
            injector.State==Phase.Lift ? "Lift straight away from the thigh. Inspect the orange guard from the side." :
            Assisted ? "Check the guard with R or the upper face button." :
            "Turn the trainer sideways and look at the orange guard.";

        // An interrupted used device stays with the responder, never back in
        // the patient's pouch. A fresh grip can only resume guard inspection.
        internal bool ContinueInspection(Transform hand)
        {
            if (!hand || !retainedTrainer || held || !room || room.Suspended ||
                !room.EmergencyActive || room.result!=null || injector.State!=Phase.Guard) return false;
            var item=retainedTrainer;
            item.gameObject.SetActive(true);
            item.SetAccessible(true);
            Take(item,hand,true);
            if (held!=item)
            {
                item.SetAccessible(false);
                item.gameObject.SetActive(false);
                return false;
            }
            retainedTrainer=null;
            guardView=0;
            if (item.Desktop) item.PresentAt(null,Vector3.forward,.1f,true);
            Note("trainer_resumed","Retained trainer picked up after interrupted inspection");
            if (!room.Assessment) Report(InspectionHint);
            return true;
        }

        void EndPendingInspection()
        {
            // Switching patients or explicitly handing over without finishing
            // the check has the same consequence as putting down the trainer.
            if (injector.State!=Phase.Guard || held && held.actionId=="epinephrine") return;
            room.RecordPlacementError("epinephrine","Check the extended orange guard before handing over.");
            injector.Check();
            retainedTrainer=null;
        }
        public string DeviceState => injector.State.ToString();
        public float ActivationSeconds => injector.Held;

        void SeatTrainer()
        {
            if (!held || held.actionId != "epinephrine" || !held.Art) return;
            held.Art.SetCapRemoved(!injector.Covered);
            if (injector.Covered) held.Art.SetCapPull(injector.Stroke);
            held.Art.SetGuardExtended(injector.State == Phase.Guard || injector.State == Phase.Spent);
        }

        // The desktop ray indicates intent. Start the three-second hold only
        // when the orange end reaches the selected moving trouser seam.
        bool SeatDesktopTip(TreatmentTarget site, Vector3 inward, float dt)
        {
            var tool = held.transform;
            var end = held.Contact;
            if (trainerApproach != site)
            {
                trainerApproach = site;
                initialTip = end.position;
                initialTurn = tool.rotation;
                approachSeconds = 0f;
            }
            var outward = -inward;
            var point = site.transform.position;
            var turn = Quaternion.LookRotation(inward, Vector3.up);
            const float reach = .08f;
            approachSeconds = Mathf.Min(reach, approachSeconds + dt);
            float t = approachSeconds / reach;
            if (t < 1f)
            {
                // A cubic path bends around the leg and ends square to the seam.
                float u = t * t * (3f - 2f * t);
                float lift = Mathf.Max(0f, .18f - Vector3.Dot(initialTip - point, outward));
                float arc = 3f * t * (1f - t) * ((1f - t) * lift + t * .10f);
                point = Vector3.Lerp(initialTip, point, u) + outward * arc;
                turn = Quaternion.Slerp(initialTurn, turn, u);
            }
            // Re-read the marker after turning to account for the grip scale.
            tool.rotation = turn;
            tool.position += point - end.position;
            return t >= 1f;
        }

        void UseInjector(in ToolFrame frame, bool alternateDown)
        {
            float alignment = Centering(frame);
            if (!frame.assisted && frame.target)
            {
                float facing = Vector3.Dot(frame.axis, -Outward(frame.target));
                alignment = Mathf.Min(alignment, Mathf.Clamp01((facing - .85f) / .15f));
            }
            ShowAim(frame, "Alignment", alignment,
                injector.Covered ? injector.Stroke / InjectorPractice.CapTravel : injector.Held / InjectorPractice.Seconds, .5f);
            // Closing a menu while the trigger is still held cannot finish an
            // approach that was interrupted before the simulated click.
            if (!held.Desktop || !frame.pressed) cancelReach = false;
            if (cancelReach)
            {
                held.PresentAt(null, Vector3.forward, frame.dt, false);
                return;
            }
            if (injector.State == Phase.Spent)
            {
                if (retryDrill && frame.assisted && held.Desktop)
                    held.PresentAt(null, Vector3.forward, frame.dt, false);
                if (alternateDown && !room.Assessment && retryDrill)
                {
                    retryDrill = false;
                    injector = new InjectorPractice();
                    SeatTrainer();
                    Report("Practice trainer reset. Review the safety top before another practice attempt.");
                    Note("trainer_reset", "Restarted the simulated technique drill");
                }
                return;
            }

            if (injector.State == Phase.Guard)
            {
                // Inspect the orange end from the side, never by looking into the working end.
                bool visible = GuardInView();
                guardView = visible ? guardView + frame.dt : 0;
                if (frame.assisted ? alternateDown : guardView >= .45f)
                    HandleSignal(injector.Check(), frame);
                return;
            }

            if (injector.State == Phase.Covered && alternateDown)
            {
                Vector3 cap = held.Art && held.Art.CapGrip ? held.Art.CapGrip.position :
                    held.transform.position - held.transform.forward * .075f;
                float separation = frame.assisted ? 0 : Vector3.Distance(frame.pinch, cap);
                if (frame.assisted || frame.secondaryVisible)
                {
                    var begin = injector.TakeCap(separation, frame.assisted);
                    if (begin == Signal.GripCap) capOrigin = held.transform.InverseTransformPoint(frame.pinch);
                    HandleSignal(begin, frame);
                }
            }
            if (injector.State == Phase.Pulling)
            {
                Vector3 travel = held.transform.InverseTransformPoint(frame.pinch) - capOrigin;
                bool pinch = frame.secondary && frame.secondaryVisible;
                var result = injector.Pull(-travel.z, Mathf.Sqrt(travel.x * travel.x + travel.y * travel.y), pinch, frame.dt);
                skill.Advance(injector.Stroke / InjectorPractice.CapTravel);
                SeatTrainer();
                HandleSignal(result, frame);
                if (injector.Covered) return;
            }

            var site = frame.target;
            bool thigh = site && site.Accepts("epinephrine");
            bool close = site && site.patientId == room.encounter.SelectedPatient;
            float dot = frame.assisted ? 1f : thigh ? Vector3.Dot(frame.axis, -Outward(site)) : 0;
            bool clear = !frame.pressed;
            if (injectionSite && !frame.assisted && injector.State == Phase.Lift)
            {
                Vector3 withdraw = frame.tip - injectionSite.transform.position;
                float back = Vector3.Dot(withdraw, -lastInjectorAxis);
                float slide = (withdraw + lastInjectorAxis * back).magnitude;
                dot = Vector3.Dot(frame.axis, lastInjectorAxis);
                clear = back > .105f || withdraw.sqrMagnitude > .19f*.19f;
                if (clear && (slide > .088f || back < .074f)) dot = 0;
            }

            bool inTransit = false;
            if (frame.assisted && held.Desktop)
            {
                bool active = injector.State is Phase.Activated or Phase.Lift;
                if (active && site != injectionSite) close = false;
                bool approach = frame.pressed && close && injector.State != Phase.Pulling;
                var inward = approach ? -Outward(site) : Vector3.forward;
                if (approach && thigh && !injector.Covered && !injector.RequiresRelease && !latched)
                    inTransit = !SeatDesktopTip(site, inward, frame.dt);
                else
                {
                    trainerApproach = null;
                    held.PresentAt(approach ? site : null, inward, frame.dt, false);
                }
            }
            if (injector.State == Phase.Ready && close && thigh && frame.pressed && dot >= .85f &&
                !injector.RequiresRelease && room.encounter.Evaluate("epinephrine") != CareDecision.Recorded)
            {
                if (!latched)
                {
                    latched = true;
                    room.TryAction("epinephrine");
                    Report(room.feedback);
                }
                return;
            }
            if (!frame.pressed) latched = false;
            if (latched || inTransit) return;
            float before = injector.Held;
            var signal = injector.Sample(frame.pressed, close, thigh, dot, clear, frame.dt);
            progress = injector.Held / InjectorPractice.Seconds;
            if (injector.Held > before) skill.Hold("epinephrine", injector.Held - before, skill.InZone);
            if (!injector.Covered) skill.Advance(progress);
            if (signal != Signal.None) HandleSignal(signal, frame);
        }

        bool GuardInView()
        {
            Camera eye = Camera.main;
            if (!eye || !held) return false;
            var end = held.Contact.position;
            var toEye = eye.transform.position - end;
            if (toEye.sqrMagnitude < .035f || toEye.sqrMagnitude > 1.44f ||
                Mathf.Abs(Vector3.Dot(toEye.normalized, held.transform.forward)) > .74f) return false;
            Vector3 p = eye.WorldToViewportPoint(end);
            return p.z > 0 && p.x > .16f && p.x < .84f && p.y > .16f && p.y < .84f;
        }

        void HandleSignal(Signal signal, in ToolFrame frame)
        {
            switch (signal)
            {
                case Signal.GripCap:
                    Pulse(.19f, .035f, true);
                    break;
                case Signal.CapBlocked:
                    Report("Pull the blue safety top straight away from the barrel. Avoid sideways force.");
                    Pulse(.14f, .05f, true);
                    break;
                case Signal.CapOff:
                    Note("cap_off", "Safety top removed along the device axis");
                    Emit("trainer.cap");
                    Pulse(.31f, .045f, true);
                    Report("Keep fingers clear of both ends. Use the orange end on the middle of the outer thigh.");
                    break;
                case Signal.Capped:
                    Miss("The blue safety top is still attached. Pull it straight off when ready.");
                    break;
                case Signal.WrongSite:
                    Miss("Use the middle of the outer thigh. The device has not activated.");
                    break;
                case Signal.Angle:
                    Miss("Point the orange end squarely into the middle of the outer thigh.");
                    break;
                case Signal.Activated:
                    injectionSite = frame.target;
                    lastInjectorAxis = frame.axis;
                    room.encounter.Note("intervention-start",room.elapsed,
                        "Trainer activated at outer thigh",ActionKind.Milestone);
                    Note("trainer_click", "Trainer activated at outer thigh");
                    Emit("trainer.activate");
                    Pulse(.58f, .086f);
                    Report("Keep the trainer steady for three full seconds from the click.");
                    break;
                case Signal.Lift:
                    skill.FinishHold("epinephrine", true);
                    // The simulated dose has been delivered. The patient can start responding
                    // while the learner withdraws, checks the guard and arranges the handoff.
                    Commit("epinephrine");
                    Report("Lift straight away from the thigh. Inspect the orange guard from the side.");
                    if (!room.Assessment) Pulse(.21f);
                    break;
                case Signal.Incomplete:
                    skill.FinishHold("epinephrine", false);
                    retryDrill = true;
                    progress = 0;
                    SeatTrainer();
                    Miss("The three-second practice hold ended early. The device is spent. Restart the drill with R or the reset control.");
                    break;
                case Signal.CheckGuard:
                case Signal.Oblique:
                    if (signal == Signal.Oblique) Miss("Lift the device straight out after activation.");
                    guardView = 0;
                    Emit("trainer.guard");
                    SeatTrainer();
                    if (held.Desktop) held.PresentAt(null, Vector3.forward, .1f, true);
                    Note("trainer_lift", "Lifted trainer after three seconds");
                    Report("Inspect the orange guard from the side. Use R or the upper face button with assisted controls.");
                    break;
                case Signal.Released:
                    Note("guard_check", "Orange guard inspected from the side");
                    Report("Guard checked. " + room.CurrentTrainingInstruction);
                    progress = 0;
                    break;
            }
        }

        void PutDownInjector(bool interrupted)
        {
            if (interrupted) skill.CancelHold();
            if (interrupted && trainerApproach && injector.State == Phase.Ready) cancelReach = true;
            trainerApproach = null;
            if (injector.State == Phase.Guard && !interrupted)
            {
                Miss("Check the extended orange guard before putting away the trainer.");
                injector.Check();
            }
            else if (!interrupted && injector.State == Phase.Activated)
                HandleSignal(injector.Sample(false, false, false, 0, true, .01f), default);
            else if (!interrupted && injector.State == Phase.Lift)
            {
                Miss("Lift straight away and inspect the extended guard before releasing.");
                injector.Sample(false, false, false, 0, true, .01f);
                injector.Check();
            }
            else if (interrupted && injector.State == Phase.Lift)
            {
                // A fully delivered simulated dose cannot be reset by a device disconnect.
                injector.Sample(false, false, false, 1, true, .01f);
                Note("input_loss", "Trainer removed after controller interruption");
                guardView = 0;
            }
            else if (injector.Cancel() == Signal.Interrupted)
                Note("input_loss", "Trainer interaction paused after controller interruption");
            SeatTrainer();
            injectionSite = null;
        }
    }
}
