using System;

namespace First180.Practice
{
    // The short input gates filter a brush across a collider or a dropped sample. This
    // drill never sets a time when real pressure may stop.
    internal sealed class PressurePractice
    {
        internal enum State { Idle, Contact, Pressing, Supported }
        internal enum Signal { None, Started, Ready, Relieved, Lost, Wrong, Interrupted }

        internal State Phase { get; private set; }
        internal bool Maintained => Phase == State.Pressing || Phase == State.Supported;
        internal float Progress => Phase == State.Supported ? 1f :
            Math.Clamp((touching + taken*2f) / (ReadySeconds + TakeSeconds*2f),0f,1f);
        const float StartSeconds = .16f, ReadySeconds = .57f, TakeSeconds = .27f;
        float touching, taken, off, misplaced;
        bool announced, release;

        internal Signal Sample(bool trigger, bool overPerson, bool onPad, bool covered, float dt)
        {
            if (Phase == State.Supported || !float.IsFinite(dt) || dt <= 0) return Signal.None;
            dt = Math.Min(.1f,dt);
            if (release)
            {
                if (!trigger) release = false;
                return Signal.None;
            }
            if (!trigger || !onPad)
            {
                if (Phase == State.Pressing)
                {
                    off += dt;
                    taken = 0;
                    // Allow short gaps from noisy controller estimates and breathing motion.
                    if (off < .18f) return Signal.None;
                    return Cancel(false);
                }
                touching = 0;
                Phase = State.Idle;
                if (!trigger || !overPerson) { misplaced=0; return Signal.None; }
                if ((misplaced += dt) < .33f) return Signal.None;
                misplaced = 0;
                release = true;
                return Signal.Wrong;
            }
            misplaced = off = 0;
            touching = Math.Min(ReadySeconds,touching+dt);
            if (Phase == State.Idle) Phase = State.Contact;
            if (Phase == State.Contact && touching >= StartSeconds)
            {
                Phase = State.Pressing;
                return Signal.Started;
            }
            if (touching < ReadySeconds) return Signal.None;
            if (!announced)
            {
                announced = true;
                return Signal.Ready;
            }
            taken = covered ? taken + dt : 0;
            if (taken < TakeSeconds) return Signal.None;
            Phase = State.Supported;
            return Signal.Relieved;
        }

        internal Signal Cancel(bool technical)
        {
            if (Phase == State.Supported) return Signal.None;
            bool active = Phase == State.Pressing;
            touching = taken = off = misplaced = 0f;
            announced = false;
            release = technical;
            Phase = State.Idle;
            return !active ? Signal.None : technical ? Signal.Interrupted : Signal.Lost;
        }
    }

    internal readonly struct BandPosition
    {
        // The forearm layouts have a known wound centre. Preserve an exclusion at the elbow
        // and the width of the strap. If the trained location would cross the exclusion,
        // use the interval toward the shoulder, keeping clear of the joint.
        internal const float FromWound = .0635f; // 2.5 in
        internal const float JointRadius = .043f, HalfWidth = .019f;
        internal readonly bool aboveElbow;
        internal readonly float fromElbow;

        internal BandPosition(float woundFromElbow)
        {
            float point = woundFromElbow - FromWound;
            aboveElbow = !float.IsFinite(point) || point < JointRadius + HalfWidth;
            fromElbow = aboveElbow ? .083f : point;
        }
    }
}
