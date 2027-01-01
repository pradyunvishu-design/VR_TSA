using System;

namespace First180.Practice
{
    // The only measured quantity is elapsed time between intentional input events.
    // No patient, encounter, clinical result or progress data enters this model.
    internal sealed class CadenceRound
    {
        internal const double Duration = 30, ClickRate = 110, Low = 100, High = 120;
        const double DuplicateWindow = .18;
        const int Window = 4;
        internal readonly double[] Intervals = new double[170];
        internal readonly double[] EndingAt = new double[170];
        readonly double[] latest = new double[Window];
        int recent;
        double previous = -1, elapsed, total;
        internal int Count { get; private set; }
        internal int Matched { get; private set; }
        internal int Streak { get; private set; }
        internal int Longest { get; private set; }
        internal bool Complete => elapsed >= Duration;
        internal double Elapsed => elapsed;
        internal int Percent => Count == 0 ? 0 : (int)Math.Round(100d * Matched / Count);
        internal double Rate => recent == 0 || elapsed - previous > 1.8 ? 0 :
            60 * Math.Min(Window, recent) / Math.Max(total, elapsed - previous);
        internal double SinceTap => previous < 0 ? double.PositiveInfinity : elapsed - previous;
        internal static bool OnPace(double bpm) => bpm >= Low - .0001 && bpm <= High + .0001;

        internal void Reset()
        {
            elapsed = 0;
            Count = Matched = Longest = 0;
            Interrupt();
        }

        // Do not turn lost tracking, a paused screen or refocus into a false interval.
        internal void Interrupt()
        {
            previous = -1;
            total = 0;
            recent = Streak = 0;
        }

        internal bool Advance(double now, bool strike)
        {
            if (!double.IsFinite(now) || now < elapsed || Complete) return false;
            elapsed = Math.Min(Duration, now);
            if (!strike || now > Duration) return false;
            double gap = elapsed - previous;
            if (previous >= 0)
            {
                if (gap < DuplicateWindow || Count == Intervals.Length) return false;
                if (recent >= Window) total -= latest[recent % Window];
                latest[recent++ % Window] = gap;
                total += gap;
                EndingAt[Count] = elapsed;
                Intervals[Count++] = gap;
                if (OnPace(60 / gap))
                {
                    Matched++;
                    Longest = Math.Max(Longest, ++Streak);
                }
                else Streak = 0;
            }
            previous = elapsed;
            return true;
        }
    }

    // A single controller moving down and back up in free space. These are input
    // hysteresis thresholds only. Do not interpret them as chest travel.
    internal struct AirStroke
    {
        float anchor, low;
        bool primed, returning;

        internal bool Sample(float height, bool held)
        {
            if (!held || !float.IsFinite(height)) { this = default; return false; }
            if (!primed || Math.Abs(height - anchor) > .42f)
            {
                primed = true;
                returning = false;
                anchor = height;
                return false;
            }
            if (!returning)
            {
                anchor = Math.Max(height, anchor);
                if (anchor - height >= .045f)
                {
                    low = height;
                    returning = true;
                }
                return false;
            }
            low = Math.Min(height, low);
            if (height - low < .038f) return false;
            anchor = height;
            returning = false;
            return true;
        }
    }
}
