using System;
using System.IO;
using System.Numerics;
using First180.Practice;

// Portable comparison with the real VisualCheck.Aim function. The binary
// stream is generated in a temporary directory and discarded after the run.
static class AimCheck
{
    static Vector3 Point(BinaryReader stream) =>
        new Vector3(stream.ReadSingle(), stream.ReadSingle(), stream.ReadSingle());

    // Synthetic exact overlap. A stationary ray must never turn into two
    // deliberate checks just because the first one has been recorded.
    static bool Stationary()
    {
        Vector3 eye = Vector3.Zero, ray = Vector3.UnitZ;
        if (VisualCheck.Aim(eye, ray, ray) != VisualCheck.Aim(eye, ray, ray*1.2f)) return false;
        var stable = new VisualCheck();
        var filtered = new VisualCheck();
        bool normal = false, extra = false;
        for (int i = 0; i < 12; ++i)
        {
            CheckArea alternative = (filtered.Seen & CheckArea.Face) == 0 ? CheckArea.Face : CheckArea.Chest;
            normal |= stable.Observe(0, CheckArea.Face, i*.08f, .08f, true, true, false, true) == SurveyEvent.Assessed;
            extra |= filtered.Observe(0, alternative, i*.08f, .08f, true, true, false, true) == SurveyEvent.Assessed;
        }
        Console.WriteLine($"Exact tie, completed by stationary ray • nearest {normal}, outstanding-only {extra}");
        return !normal && stable.Seen == CheckArea.Face && extra;
    }

    static int Main(string[] args)
    {
        using var input = new BinaryReader(File.OpenRead(args[0]));
        int samples = 0, errors = 0;
        while (input.BaseStream.Position < input.BaseStream.Length)
        {
            Vector3 origin = Point(input), direction = Point(input), eye = Point(input);
            Vector3 head = Point(input), chest = Point(input), dressing = Point(input);
            bool enabled = input.ReadSingle() != 0;
            int expected = (int)input.ReadSingle();
            int result = -1;
            float best = float.PositiveInfinity;
            void Try(int id, Vector3 point)
            {
                float distance = VisualCheck.Aim(origin, direction, point);
                if (distance >= best || (eye-point).LengthSquared() > 3.2f*3.2f) return;
                best = distance;
                result = id;
            }
            Try(0, head);
            Try(1, chest);
            if (enabled) Try(2, dressing);
            samples++;
            if (result != expected && ++errors <= 4)
                Console.Error.WriteLine($"Mismatch {samples} from {origin}. Expected {expected}, found {result}.");
        }
        Console.WriteLine($"VisualCheck.Aim • {samples} probe rays • {errors} different selections");
        return samples > 0 && errors == 0 && Stationary() ? 0 : 1;
    }
}
