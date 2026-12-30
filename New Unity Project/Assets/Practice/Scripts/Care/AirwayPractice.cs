using System;

namespace First180.Practice
{
    // A responsive-adult rehearsal. These tolerances describe deliberately SMALL controller
    // movements in open space. Neither controller speed nor physical force earns credit.
    internal sealed class AirwayPractice
    {
        internal enum Result { Waiting, Prime, Contact, Site, Stance, Support, Travel }
        internal int Count { get; private set; }
        internal bool Armed { get; private set; }
        internal float Fraction { get; private set; }
        internal bool Released => !rearm;
        bool rearm;
        float pressedFor, blockedFor, cooldown;
        Result mistake;
        float startIn, startUp;

        internal void Cancel(bool requireRelease)
        {
            Fraction = pressedFor = blockedFor = 0;
            Armed = false;
            mistake = Result.Waiting;
            rearm = requireRelease;
        }

        internal Result Step(bool abdominal, bool assist, bool trigger, bool close, bool site, bool stance,
            bool supported, float inward, float upward, float sideways, float dt)
        {
            if (!float.IsFinite(dt) || dt <= 0) return Result.Waiting;
            dt = Math.Min(.1f,dt);
            cooldown = Math.Max(0, cooldown - dt);
            if (!trigger)
            {
                Cancel(false);
                return Result.Waiting;
            }
            if (rearm || cooldown > 0) return Result.Waiting;
            if (!float.IsFinite(inward) || !float.IsFinite(upward) || !float.IsFinite(sideways) || !close)
            {
                Cancel(false);
                return Result.Waiting;
            }

            var problem = !site ? Result.Site : !stance ? Result.Stance : !supported ? Result.Support : Result.Waiting;
            if (problem != Result.Waiting)
            {
                if (mistake != problem) blockedFor = 0;
                blockedFor += dt;
                mistake = problem;
                Armed = false;
                pressedFor = Fraction = 0;
                // No penalty for moving through a site while finding the right start position.
                if (blockedFor < .32f) return Result.Waiting;
                Cancel(true);
                return problem;
            }
            blockedFor = 0;
            mistake = Result.Waiting;
            if (!Armed)
            {
                if (!assist && (Math.Abs(sideways) > .13f || inward < -.235f || inward > .026f))
                    return Result.Waiting;
                Armed = true;
                startIn = inward;
                startUp = upward;
                return Result.Prime;
            }
            pressedFor += dt;
            if (assist)
            {
                // Assisted input still requires a separate, aimed press and release per motion.
                Fraction = Math.Min(1, pressedFor / .19f);
            }
            else
            {
                float advance = inward - startIn;
                float rise = upward - startUp;
                if (Math.Abs(sideways) > .145f || advance < -.08f || rise < -.105f ||
                    rise > .215f || advance > .26f)
                {
                    Cancel(true);
                    return Result.Travel;
                }
                if (abdominal)
                {
                    // Draw the thumb side inward and upward, away from the rib cage.
                    Fraction = Math.Clamp(Math.Min(advance/.031f,rise/.036f),0,1);
                    if (inward < -.091f || upward < -.09f || upward > .122f) Fraction = Math.Min(.9f,Fraction);
                }
                else
                {
                    Fraction = Math.Clamp(advance/.046f,0,1);
                    if (inward < -.068f || Math.Abs(upward) > .115f) Fraction = Math.Min(.9f,Fraction);
                }
            }
            if (Fraction < .9999f || pressedFor < .052f)
            {
                if (pressedFor > 1.5f)
                {
                    Cancel(true);
                    return Result.Travel;
                }
                return Result.Waiting;
            }
            Cancel(true);
            cooldown = .16f;
            Count++;
            return Result.Contact;
        }
    }
}
