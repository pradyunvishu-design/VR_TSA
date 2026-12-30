using System;

namespace First180.Practice
{
    // One owner at a time. Neither hand input nor assisted use may race a witness carrying the case.
    internal sealed class KitMechanism
    {
        public enum Mode { Shut, Guided, Drag, Open, Transit }
        public const float Arc = 104f;
        public const float Seconds = .52f;
        public Mode State { get; private set; }
        public float Fraction { get; private set; }
        public int Hand { get; private set; } = -1;
        public bool Seated => State == Mode.Shut || State == Mode.Open;
        public bool CanTake => State == Mode.Open;
        public bool CanLift => State == Mode.Shut;
        public bool Opening => State == Mode.Guided && destination == 1;
        float destination, origin, start, lastAngle;

        public bool Toggle(bool equipmentOut)
        {
            if (!Seated || equipmentOut) return false;
            Glide(State == Mode.Shut);
            return true;
        }

        public bool Grab(int hand, float angle, bool equipmentOut)
        {
            if ((uint)hand > 1u || !float.IsFinite(angle) || !Seated || equipmentOut) return false;
            State = Mode.Drag;
            Hand = hand;
            origin = Fraction;
            start = lastAngle = angle;
            return true;
        }

        public bool Pull(int hand, float angle)
        {
            if (State != Mode.Drag || hand != Hand || !float.IsFinite(angle)) return false;
            // Unwrap the sample, then constrain the swing to the physical hinge.
            float delta = (angle - lastAngle) % 360f;
            if (delta < -180f) delta += 360f;
            if (delta > 180f) delta -= 360f;
            lastAngle += delta;
            Fraction = Math.Clamp(origin + (lastAngle - start) / Arc, 0, 1);
            return true;
        }

        public bool Release(int hand, bool interrupted = false)
        {
            if (State != Mode.Drag || hand != Hand) return false;
            Glide((interrupted ? origin : Fraction) >= .5f);
            return true;
        }

        void Glide(bool open)
        {
            Hand = -1;
            destination = open ? 1 : 0;
            State = Mode.Guided;
        }

        public bool Advance(float seconds)
        {
            if (State != Mode.Guided || !float.IsFinite(seconds) || seconds <= 0) return false;
            float step = seconds / Seconds;
            Fraction = destination == 1 ? Math.Min(1, Fraction + step) : Math.Max(0, Fraction - step);
            if (Fraction != destination) return false;
            State = destination == 1 ? Mode.Open : Mode.Shut;
            return true;
        }

        public bool Lift()
        {
            if (!CanLift) return false;
            State = Mode.Transit;
            return true;
        }

        public bool SetDown()
        {
            if (State != Mode.Transit) return false;
            State = Mode.Shut;
            return true;
        }
    }
}
