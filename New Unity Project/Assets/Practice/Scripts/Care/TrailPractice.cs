using System;

namespace First180.Practice
{
    // A responsive hiker and an exposed route where the hand could freeze again.
    // Small motion thresholds filter input noise. They do not model tissue temperature.
    internal sealed class TrailPractice
    {
        internal enum Stage { Folded, Open, Insulated, Separated, Covered }
        internal enum Signal { None, Edge, Spread, Slipped, WrongSite, UnfoldFirst, Insulated, Separate, Cover }
        internal Stage Step { get; private set; }
        internal bool HasPads => Step >= Stage.Separated;
        internal bool HasDrape => Step >= Stage.Insulated;
        internal float Fraction { get; private set; }
        internal bool HoldingEdge { get; private set; }
        float origin, elapsed, wrong;
        bool armed = true;

        internal void Stop(bool requireRelease)
        {
            HoldingEdge = false;
            origin = elapsed = wrong = Fraction = 0f;
            armed = !requireRelease;
        }

        internal Signal Touch(bool drape, bool assist, bool pressing, bool freeHand,
            bool person, bool atSite, bool supporting, float span, float dt)
        {
            if (!float.IsFinite(dt) || dt <= 0 || Step == Stage.Covered || drape == HasDrape)
                return Signal.None;
            dt = Math.Min(.1f,dt);
            if (!pressing && !freeHand)
            {
                bool lost = HoldingEdge;
                Stop(false);
                return lost ? Signal.Slipped : Signal.None;
            }
            if (!armed) return Signal.None;
            if (Step==Stage.Folded)
            {
                if (!freeHand)
                {
                    if (HoldingEdge) return Cancel();
                    if (!pressing || !person) wrong=0;
                    else if ((wrong+=dt) >= .35f)
                    {
                        Stop(true);
                        return Signal.UnfoldFirst;
                    }
                    return Signal.None;
                }
                if (!HoldingEdge)
                {
                    if (!assist && (!float.IsFinite(span) || span < 0 || span > .185f)) return Signal.None;
                    HoldingEdge = true;
                    origin = assist ? 0 : span;
                    return Signal.Edge;
                }
                if (!assist && (!float.IsFinite(span) || span < 0 || span > .75f)) return Cancel();
                elapsed += dt;
                Fraction = assist ? Math.Min(1f,elapsed/.36f) : Math.Clamp((span - origin) / .145f,0f,1f);
                if (Fraction >= .999f && elapsed >= .07f) return Enter(Stage.Open,Signal.Spread);
                return Signal.None;
            }
            if (!pressing || !person)
            {
                wrong = elapsed = Fraction = 0;
                return Signal.None;
            }
            if (!atSite)
            {
                elapsed = Fraction = 0;
                if ((wrong += dt) < .32f) return Signal.None;
                Stop(true);
                return Signal.WrongSite;
            }
            wrong = 0;
            if (!assist && (!freeHand || !supporting))
            {
                elapsed = Fraction = 0;
                return Signal.None;
            }
            elapsed += dt;
            Fraction = Math.Min(1f,elapsed / (Step==Stage.Open ? .35f : .29f));
            if (Fraction < 1f) return Signal.None;
            return Step switch
            {
                Stage.Open => Enter(Stage.Insulated,Signal.Insulated),
                Stage.Insulated => Enter(Stage.Separated,Signal.Separate),
                _ => Enter(Stage.Covered,Signal.Cover)
            };
        }

        Signal Enter(Stage stage, Signal answer)
        {
            Step = stage;
            Stop(true);
            return answer;
        }

        Signal Cancel()
        {
            Stop(true);
            return Signal.Slipped;
        }
    }
}
