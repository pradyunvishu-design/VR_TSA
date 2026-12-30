using System;

namespace First180.Practice
{
    // Commercial windlass trainer for the two responsive worker cases. Progress is
    // driven by manipulation. Distances and angle budgets only calibrate input.
    internal sealed class BandPractice
    {
        internal enum Step { SelectSite, Pull, Turn, Clip, Time, Complete }
        internal enum Signal { None, Misplaced, Buckled, Grasp, Lost, Taut, Moving, Enough, Clipped, Timed, EarlyClip }
        internal Step Phase { get; private set; }
        internal bool Attached => Phase >= Step.Pull;
        internal bool Tight => Phase >= Step.Clip;
        internal bool Locked => Phase >= Step.Time;
        internal bool Touching { get; private set; }
        internal float Rotation { get; private set; }
        internal float Tension { get; private set; }
        internal float LockedAt { get; private set; } = -1f;
        internal float Stroke { get; private set; }
        float goal, held, wrong, sign;
        bool release;

        internal void Stop(bool retry)
        {
            Touching = false;
            held = wrong = 0;
            if (Phase == Step.Pull) Stroke = 0;
            release = retry;
        }

        internal Signal Input(bool assist, bool trigger, bool second, bool person, bool site, bool tab,
            bool bar, bool clip, float stroke, float rollDelta, float dt, float now, int load)
        {
            if (Phase == Step.Complete || !float.IsFinite(dt) || !float.IsFinite(now) || dt <= 0)
                return Signal.None;
            dt = Math.Min(.1f,dt);
            if (!trigger && !second)
            {
                bool slip = Phase == Step.Pull && Touching;
                Stop(false);
                return slip ? Signal.Lost : Signal.None;
            }
            if (release) return Signal.None;
            switch (Phase)
            {
                case Step.SelectSite:
                    if (!trigger || !person) { held = wrong = 0; break; }
                    if (!site)
                    {
                        held = 0;
                        if ((wrong += dt) < .26f) return Signal.None;
                        Stop(true);
                        return Signal.Misplaced;
                    }
                    wrong = 0;
                    if ((held += dt) < .22f) return Signal.None;
                    goal = 105f + Math.Clamp(load,0,2)*33f;
                    return Enter(Step.Pull,Signal.Buckled);

                case Step.Pull:
                    if (!second)
                    {
                        bool cancel = Touching;
                        Stop(false);
                        if (cancel) return Signal.Lost;
                        break;
                    }
                    if (!Touching)
                    {
                        if (!tab) return Signal.None;
                        Touching = true;
                        return Signal.Grasp;
                    }
                    if (assist && !tab || !float.IsFinite(stroke) || stroke < 0 || stroke > .29f)
                    {
                        Stop(true);
                        return Signal.Lost;
                    }
                    held += dt;
                    Stroke = assist ? Math.Min(1f,held/.37f) : Math.Clamp(stroke/.072f,0f,1f);
                    if (Stroke >= .999f && held >= .065f)
                        return Enter(Step.Turn,Signal.Taut);
                    break;

                case Step.Turn:
                    if (second && clip)
                    {
                        Stop(true);
                        return Signal.EarlyClip;
                    }
                    if (!trigger || !bar)
                    {
                        Touching = false;
                        return Signal.None;
                    }
                    if (!Touching)
                    {
                        Touching = true;
                        return Signal.Grasp;
                    }
                    if (!float.IsFinite(rollDelta)) return Signal.None;
                    float delta = assist ? dt * 97f : Math.Abs(rollDelta) > 49f ? 0f : rollDelta;
                    // Ignore small drift and tracking jumps. A new grip can continue an existing turn.
                    if (Math.Abs(delta) < .075f) return Signal.None;
                    if (sign == 0) sign = Math.Sign(delta);
                    float before = Rotation;
                    Rotation = Math.Clamp(Rotation + sign*delta,0f,goal);
                    if (Rotation <= .001f) sign = 0;
                    Tension = Rotation / goal;
                    if (Tension >= 1f) return Enter(Step.Clip,Signal.Enough);
                    if (before != Rotation) return Signal.Moving;
                    break;

                case Step.Clip:
                    if (second && clip && (held += dt) >= .14f)
                    {
                        LockedAt = Math.Max(0,now);
                        return Enter(Step.Time,Signal.Clipped);
                    }
                    if (!second || !clip) held=0;
                    break;

                case Step.Time:
                    if (trigger && bar && (held+=dt) >= .16f) return Enter(Step.Complete,Signal.Timed);
                    if (!trigger || !bar) held=0;
                    break;
            }
            return Signal.None;
        }

        Signal Enter(Step state, Signal result)
        {
            Phase = state;
            Stop(true);
            return result;
        }
    }
}
