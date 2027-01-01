using UnityEngine;
using GestureResult = First180.Practice.AirwayPractice.Result;

namespace First180.Practice
{
    // A fitted cast model can refine the desktop glove without moving a
    // treatment target, the patient's rig, or either tracked controller.
    internal interface IDinerDisplay
    {
        DinerHandFit FitHand(bool abdominal, Vector3 up);
    }

    internal readonly struct DinerHandFit
    {
        internal readonly Vector3 Up;
        internal readonly Quaternion Tilt;
        internal readonly float Inset;

        internal DinerHandFit(Vector3 up, float inset, float pitch = 0f, float yaw = 0f)
        {
            Up = up;
            Tilt = Quaternion.Euler(pitch, yaw, 0f);
            Inset = inset;
        }
    }

    public partial class TreatmentManager
    {
        readonly AirwayPractice blows = new AirwayPractice();
        readonly AirwayPractice thrusts = new AirwayPractice();
        public int SimulatedBackBlows => blows.Count;
        public int SimulatedThrusts => thrusts.Count;
        public bool SupportEngaged { get; private set; }
        Vector3 supportPivot;
        float attemptAway;
        bool waitingForPosture, reachReminder;

        static bool IsAirway(string action) => action is "backblows" or "thrusts";

        void EndAirway(bool neutral = false)
        {
            blows.Cancel(neutral);
            thrusts.Cancel(neutral);
            attemptAway = 0;
            waitingForPosture=reachReminder=false;
            SupportEngaged = false;
            if (room) room.SupportDiner = false;
            current = null;
        }

        void AirwayPrep()
        {
            if (room.Assessment || !room.EmergencyActive || !room.encounter.Has("safety") ||
                room.encounter.SelectedPatient != 0 || room.encounter.definition.id != 1) return;
            if (room.encounter.Has("backblows") && (room.Visit.thrusts == 0 || room.encounter.Has("thrusts")))
                Report("Stop the maneuvers. Reassess breathing and responsiveness.");
            else if (held.actionId == "backblows")
                Report(Assisted ? "Stand to one side, slightly behind. Press R or the upper face button to support them. Aim between the shoulder blades." :
                    "Move to one side, a little behind. Support across the chest with your free palm and trigger. Use small rehearsal motions.");
            else
                Report(Assisted ? "From behind, aim just above the navel. Use R or the upper face button to brace. Press and release separately." :
                    "Stand behind. Form a fist above the navel, below the breastbone. Cover with the other hand, keeping controllers apart.");
        }

        void UseAirway(in ToolFrame frame, bool auxiliaryDown)
        {
            string action = held.actionId;
            bool abdominal = action == "thrusts";
            var drill = abdominal ? thrusts : blows;
            // No count or countdown. Each release re-arms an individual arc.
            ShowAim(frame, room.Assessment ? "Movement" : held.actionId=="backblows" ? "Back blow" : "Thrust", Centering(frame),
                !drill.Released && frame.pressed ? skill.Progress : drill.Fraction, .45f);
            var run = room.encounter;
            int chosen = run.SelectedPatient;
            var site = SiteFor(chosen,action);
            if (!site || chosen >= room.patients.Length) return;
            Transform patient = room.patients[chosen].transform;
            var actor = room.CastStage ? room.CastStage.ActorFor(patient) : null;
            Vector3 forward = actor ? actor.Facing : -patient.forward;
            Vector3 right = Vector3.Cross(Vector3.up,forward).normalized;
            Vector3 here = site.transform.position;
            Vector3 inward = abdominal ? -forward : actor ? actor.DinerFront : forward;
            Vector3 up = abdominal ? Vector3.up : Vector3.Cross(inward,right).normalized;
            var eye = Camera.main;
            bool stance = false;
            if (eye)
            {
                var offset = Vector3.ProjectOnPlane(eye.transform.position - patient.position, Vector3.up);
                float behind = Vector3.Dot(offset.normalized,-forward);
                float reach = frame.assisted ? 2.5f : 1.65f;
                // Ignore eye height. Seated and standing responders approach the
                // same side, with more reach when pointing than in direct contact.
                stance = offset.sqrMagnitude > .12f*.12f && offset.sqrMagnitude < reach * reach &&
                    (abdominal ? behind > .4f : behind > -.12f && behind < .96f);
            }

            if (!frame.assisted && !frame.secondaryVisible)
            {
                EndAirway(true);
                progress = 0;
                status = "Second controller lost. Reconnect or choose one-hand controls.";
                return;
            }

            var decision = run.Evaluate(action);
            // A completed set leaves the decision gate below before presentation.
            // Return the desktop hand even if the user keeps the gesture selected.
            if (frame.assisted && held.Desktop && (!frame.pressed || latched || decision != CareDecision.Recorded))
                held.PresentAt(null, inward, frame.dt, false);
            if (decision != CareDecision.Recorded)
            {
                // No simulated body movement on a wrong patient, premature choice or
                // after relief. Only a deliberate attempt reaches the unsafe-action log.
                EndAirwayAttempt(drill);
                if (!frame.pressed || !frame.target)
                {
                    attemptAway = 0;
                    latched = false;
                }
                else if (!latched && (attemptAway += frame.dt) >= .22f)
                {
                    Commit(action);
                    latched = true;
                }
                return;
            }
            if (latched)
            {
                if (frame.pressed) return;
                latched = false;
            }

            if (frame.assisted)
            {
                var from=frame.pointer.direction.sqrMagnitude>.5f ? frame.pointer.origin :
                    eye ? eye.transform.position : patient.position;
                // Starting a brace also checks that the hand can aim at the site.
                // The diner then moves independently, so allow small adjustments.
                bool outOfRange=(from-here).sqrMagnitude>2.6f*2.6f;
                if (stance && outOfRange && (auxiliaryDown || SupportEngaged))
                {
                    if (!reachReminder && !room.Assessment)
                        Report("The contact point is out of range. Move a little closer and aim again.");
                    reachReminder=true;
                    drill.Cancel(frame.pressed);
                    progress=0;
                    return;
                }
                reachReminder=false;
                if (!stance)
                {
                    SupportEngaged=false;
                    if (auxiliaryDown && !room.Assessment)
                        Report(abdominal ? "Move behind the person before bracing." :
                            "Move to the side, a little behind the person, before giving support.");
                }
                else if (auxiliaryDown)
                {
                    SupportEngaged = !SupportEngaged;
                    if (SupportEngaged)
                    {
                        Emit("care.support");
                        Report(abdominal ? "Brace the fist. Rehearse one inward and upward motion at a time above the navel." :
                            "They are supported. Rehearse one motion at a time between the shoulder blades.");
                    }
                    else drill.Cancel(true);
                }
            }
            else
            {
                Vector3 brace = abdominal ? here : actor ? actor.DinerBrace :
                    here + forward * .27f - Vector3.up * .095f;
                bool before = SupportEngaged;
                float pad = abdominal ? .24f : .265f;
                SupportEngaged = stance && frame.secondaryVisible && frame.secondary &&
                    (Vector3.Distance(frame.support,brace) <= pad ||
                        before && !abdominal && Vector3.Distance(frame.support,supportPivot) <= .30f);
                if (SupportEngaged && !before)
                {
                    supportPivot = frame.support;
                    Pulse(.17f,.045f,true);
                    Emit("care.support");
                    Report(abdominal ? "Brace the fist. Use a small inward and upward motion, then release." :
                        "Keep supporting them. Guide the heel of your hand toward the upper back with a small controlled motion.");
                }
            }
            room.SupportDiner = SupportEngaged && !abdominal;
            bool stable = !actor || (abdominal ? actor.DinerBend < .10f : actor.DinerBend > .90f);
            if (!stable && SupportEngaged)
            {
                if (frame.pressed && !waitingForPosture && !room.Assessment)
                    Report("Keep supporting them. Release the control, wait for them to settle, then aim again.");
                waitingForPosture=frame.pressed;
                progress=0;
                drill.Cancel(frame.pressed);
                return;
            }
            waitingForPosture=false;

            var offsetTip = frame.tip - here;
            float depth = Vector3.Dot(offsetTip,inward);
            float height = Vector3.Dot(offsetTip,up);
            float across = Vector3.Dot(offsetTip,right);
            bool corridor = !frame.assisted && depth < .15f && depth > -.24f &&
                Mathf.Abs(height)<.144f && Mathf.Abs(across)<.149f && Visible(frame.tip,site);
            bool proper = frame.target == site || corridor;
            bool near = proper || frame.target && frame.target.patientId == chosen;
            if (frame.assisted && held.Desktop && frame.pressed)
            {
                var fit = SupportEngaged && stable && frame.target == site && chosen == 0 &&
                    actor && actor is IDinerDisplay model ? model.FitHand(abdominal, up) : default;
                held.PresentAt(frame.target, inward, frame.dt, false, fit);
            }
            var signal = drill.Step(abdominal,frame.assisted,frame.pressed,near,proper,stance,
                SupportEngaged,depth,height,across,frame.dt);
            progress = drill.Fraction;
            if (signal == GestureResult.Contact)
            {
                skill.Advance(1f);
                skill.Motion(action, skill.InZone);
            }
            else if (signal is GestureResult.Stance or GestureResult.Site or GestureResult.Support)
                skill.Motion(action, false);
            else if (drill.Released || !frame.pressed)
                skill.Advance(drill.Fraction);
            switch (signal)
            {
                case GestureResult.Prime:
                    Pulse(.12f,.025f);
                    break;
                case GestureResult.Stance:
                    Miss(abdominal ? "Move behind the person before a thrust." :
                        "Stand to one side and slightly behind them so you can support them.");
                    break;
                case GestureResult.Site:
                    Miss(abdominal ? "Place the thumb side of the fist just above the navel, well below the breastbone." :
                        "Use the heel of the hand between the shoulder blades.");
                    break;
                case GestureResult.Support:
                    Miss(abdominal ? "Support the fist with the other hand before the motion." :
                        "Support the chest and lean them forward before the motion.");
                    break;
                case GestureResult.Travel:
                    // No score penalty for tracking jitter or a small, incomplete motion.
                    Report(abdominal ? "Release, reset and use a small inward and upward practice motion." :
                        "Release, reset and gently guide the palm toward the upper back.");
                    break;
                case GestureResult.Contact:
                    Stroke(abdominal,drill);
                    break;
            }
        }

        void EndAirwayAttempt(AirwayPractice drill)
        {
            drill.Cancel(false);
            SupportEngaged = false;
            room.SupportDiner = false;
            progress = 0;
        }

        void Stroke(bool abdominal, AirwayPractice drill)
        {
            Pulse(.32f,.052f);
            room.DinerContact = abdominal ? -1f : 1f;
            int required = abdominal ? room.Visit.thrusts : room.Visit.backBlows;
            string motion = abdominal ? "Abdominal thrust" : "Back blow";
            Emit(abdominal ? "care.thrust" : "care.back");
            if (!abdominal && drill.Count == 1)
                room.encounter.Note("intervention-start",room.elapsed,"First supported back contact",ActionKind.Milestone);
            Note((abdominal ? "thrust:" : "back:") + drill.Count, motion + " " + drill.Count);
            if (drill.Count >= required)
            {
                latched = true;
                EndAirwayAttempt(drill);
                Commit(held.actionId);
                // Proxy count stays private. The diner's actual relief animation and sound are the cue.
                if (abdominal || room.Visit.thrusts == 0) Emit("patient.relief");
            }
            else if (!room.Assessment)
                Report(motion + " " + drill.Count + ". Release. Still blocked. Repeat only while the signs persist.");
            else status = "Interaction recorded.";
        }
    }
}
