using System;

namespace First180.Practice
{
    internal static class ActivityCadence
    {
        // Both adults draw from the same interval. Only identity and visit change the performance.
        internal static float TasteDuration(int seed, string name)
        {
            int offset = string.IsNullOrEmpty(name) ? 0 : name[0] * 7 + name.Length * 13;
            return 2.04f + (uint)unchecked(seed + offset) % 61u * .01f;
        }

        // These thresholds correspond to the held item reaching the mouth on its authored arc.
        internal static float MinimumActivity(int venue, float delay) =>
            venue == 0 ? Math.Max(.74f,delay) : venue == 1 ? Math.Max(.98f,delay) : delay;
    }
}
