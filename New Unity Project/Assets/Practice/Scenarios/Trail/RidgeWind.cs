using System;

namespace First180.Practice
{
    // Simulated weather for a 0–60 km/h mechanical dial. Read only the shared play clock.
    internal sealed class RidgeWind
    {
        readonly double breeze, gust, frequency, startPhase, ripplePhase, sweepOrigin;
        readonly float firstGust, period;
        float resetAt = -1f, previousPeak;
        int gusts;

        public float Speed { get; private set; }
        public float Peak { get; private set; }
        public float CupAngle { get; private set; }
        public float Plunger { get; private set; }
        public float Marker { get; private set; }

        public RidgeWind(int seed, float weather)
        {
            var local = new Random(seed ^ 0x4e5257);
            breeze = 11 + 10 * weather;
            gust = 16 + 14 * weather;
            firstGust = 2.1f + (float)local.NextDouble() * 2f;
            period = 8.2f + (float)local.NextDouble() * 4f;
            frequency = 2 * Math.PI / period;
            startPhase = -frequency * firstGust;
            ripplePhase = local.NextDouble() * 2 * Math.PI;
            sweepOrigin = gust * Integral(startPhase) / frequency - 1.5 * Math.Cos(ripplePhase) / 2.7;
            // Start with a remembered gust from before the player reached the post.
            Peak = (float)(breeze + gust + 1.5);
            Sample(0f);
        }

        public void Reset(float age)
        {
            previousPeak = Marker;
            resetAt = age;
            Peak = Speed;
        }

        public bool Sample(float age)
        {
            double phase = frequency * age + startPhase;
            double ripple = 2.7 * age + ripplePhase;
            double wave = .5 + .5 * Math.Cos(phase);
            Speed = (float)(breeze + gust * wave * wave + 1.5 * Math.Sin(ripple));

            // Integrate the same speed curve analytically. Frame skips cannot change the rotor's phase.
            double sweep = breeze * age + gust * Integral(phase) / frequency
                - 1.5 * Math.Cos(ripple) / 2.7 - sweepOrigin;
            CupAngle = (float)(sweep * 16 % 360);
            Peak = Math.Max(Peak, Speed);
            float stroke = Math.Min(1f, (age - resetAt) / .21f);
            Plunger = 4f * stroke * (1f - stroke);
            Marker = Peak + Math.Max(0f, previousPeak - Peak) * (1f - stroke) * (1f - stroke);

            // One sound and glance on the rising edge, even if a frame crosses the crest.
            int count = 1 + (int)Math.Floor((age - firstGust + .65f) / period);
            if (count <= gusts) return false;
            gusts = count;
            return true;
        }

        static double Integral(double x) => .375 * x + .5 * Math.Sin(x) + .0625 * Math.Sin(2 * x);
    }
}
