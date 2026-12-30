using System;

namespace First180.Practice
{
    // Needle-free trainer. Thresholds describe virtual control tolerance, never anatomy, dose or force.
    // The activation interval is the published three-second instruction for this specific training device.
    internal sealed class InjectorPractice
    {
        internal const float Seconds = 3f;
        internal const float CapTravel = .056f;
        internal const float StartReach = .073f;
        internal enum Phase { Covered, Pulling, Ready, Activated, Lift, Guard, Spent }
        internal enum Signal
        {
            None, GripCap, ResetPull, CapBlocked, CapOff, Capped, WrongSite, Angle,
            Activated, Lift, Incomplete, CheckGuard, Released, Oblique, Interrupted
        }

        internal Phase State { get; private set; }
        internal float Stroke { get; private set; }
        internal float Held { get; private set; }
        internal bool Used => State >= Phase.Activated;
        internal bool Covered => State <= Phase.Pulling;
        internal bool Automatic { get; private set; }
        internal bool RequiresRelease { get; private set; }
        float assistTime, mistakeTime;
        Signal issue;
        bool offAxis;

        internal Signal TakeCap(float distance, bool assist)
        {
            if (State != Phase.Covered || !float.IsFinite(distance) || distance < 0 || distance > StartReach)
                return Signal.None;
            State = Phase.Pulling;
            Automatic = assist;
            assistTime = Stroke = 0;
            return Signal.GripCap;
        }

        internal Signal Pull(float axial, float lateral, bool pinching, float dt)
        {
            if (State != Phase.Pulling) return Signal.None;
            if (Automatic)
            {
                assistTime += Step(dt);
                float t = Math.Clamp(assistTime / .32f, 0, 1);
                axial = t*t*(3-2*t)*CapTravel;
                lateral = 0;
                pinching = true;
            }
            if (!pinching || !float.IsFinite(axial) || !float.IsFinite(lateral))
                return ResetCap(false);
            if (lateral < 0 || lateral > .03f || axial < -.022f || axial > .21f)
                return ResetCap(true);
            Stroke = Math.Clamp(axial, 0, CapTravel);
            if (Stroke < CapTravel - .0001f) return Signal.None;
            State = Phase.Ready;
            RequiresRelease = true;
            mistakeTime = 0;
            return Signal.CapOff;
        }

        Signal ResetCap(bool lateral)
        {
            Stroke = 0;
            Automatic = false;
            State = Phase.Covered;
            return lateral ? Signal.CapBlocked : Signal.ResetPull;
        }

        static float Step(float dt) => float.IsFinite(dt) ? Math.Clamp(dt, 0, .1f) : 0;

        // close means deliberate contact with any assessment site on the chosen person.
        // clear means the trainer has left the activation point. Dot is tip direction into the thigh.
        internal Signal Sample(bool trigger, bool close, bool thigh, float dot, bool clear, float dt)
        {
            float delta = Step(dt);
            if (State == Phase.Guard || State == Phase.Spent) return Signal.None;
            if (!trigger) RequiresRelease = false;
            if (State == Phase.Pulling || RequiresRelease || delta <= 0) return Signal.None;
            bool aimed = float.IsFinite(dot) && dot >= .85f;
            if (State == Phase.Activated)
            {
                if (!trigger || !close || !thigh || !aimed)
                {
                    State = Phase.Spent;
                    return Signal.Incomplete;
                }
                Held += delta;
                if (Held + .00001f < Seconds) return Signal.None;
                Held = Seconds;
                State = Phase.Lift;
                return Signal.Lift;
            }
            if (State == Phase.Lift)
            {
                if (!aimed) offAxis = true;
                if (!clear) return Signal.None;
                State = Phase.Guard;
                return offAxis ? Signal.Oblique : Signal.CheckGuard;
            }
            if (!trigger || !close)
            {
                mistakeTime = 0;
                issue = Signal.None;
                return Signal.None;
            }
            Signal problem = Covered ? Signal.Capped : !thigh ? Signal.WrongSite : !aimed ? Signal.Angle : Signal.None;
            if (problem != Signal.None)
            {
                if (issue != problem) mistakeTime = 0;
                issue = problem;
                mistakeTime += delta;
                if (mistakeTime + .00001f < .22f) return Signal.None;
                RequiresRelease = true;
                mistakeTime = 0;
                return problem;
            }
            Held = mistakeTime = 0;
            State = Phase.Activated;
            return Signal.Activated;
        }

        internal Signal Check()
        {
            if (State != Phase.Guard) return Signal.None;
            State = Phase.Spent;
            return Signal.Released;
        }

        // Disconnects, controller loss and a deliberate early release are different events.
        // A technical interruption resets the simulated device without a treatment or penalty.
        internal Signal Cancel()
        {
            if (State == Phase.Pulling) return ResetCap(false);
            if (State != Phase.Activated && State != Phase.Lift) return Signal.None;
            Held = 0;
            offAxis = false;
            State = Phase.Ready;
            RequiresRelease = true;
            return Signal.Interrupted;
        }
    }
}
