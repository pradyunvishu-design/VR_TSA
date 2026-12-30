// Geometry of ordinary routes only. The director chooses the actual cast,
// counters and destinations, including the public wing and both approaches.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Numerics;
using First180.Practice;

internal static partial class VisitStudy
{
    static void Require(bool pass, string message)
    {
        if (!pass) throw new InvalidOperationException(message);
    }

    static List<Vector3>[] Routes(int id, VisitPlan plan)
    {
        var paths = Enumerable.Range(0, CastRoster.WalkingCount).Select(_ => new List<Vector3>()).ToArray();
        var positions = new Vector3[3];
        for (int k = 0; k < 3; ++k) positions[k] = Marks[id][2 * plan.marks[k] + plan.variants[k]];
        int peer = CastRoster.OtherErrand(id);
        paths[3 - peer].Add(positions[3 - peer]);
        foreach (int slot in new[] { 0, peer })
        {
            var route = Journey(id, (slot == 0) == plan.firstCounter ? 0 : 1, positions, slot);
            paths[slot].Add(route.start);
            paths[slot].Add(route.pickup);
            paths[slot].AddRange(route.path);
        }
        WitnessRoutes(id, paths);
        Require(paths.All(p => p.Count > 0), "Missing witness routes");
        return paths;
    }

    static float Distance(List<Vector3> path, Vector3 seat)
    {
        seat.Y = 0;
        float d = Vector3.Distance(path[0], seat);
        for (int i = 1; i < path.Count; ++i)
        {
            Vector3 v = path[i] - path[i - 1];
            float t = v.LengthSquared() < 1e-7f ? 0 : Clamp01(Vector3.Dot(seat - path[i - 1], v) / v.LengthSquared());
            d = Math.Min(d, Vector3.Distance(seat, path[i - 1] + t * v));
        }
        return d;
    }

    static float Distance(List<Vector3> a, List<Vector3> b)
    {
        static float Side(Vector3 p, Vector3 q, Vector3 x) => Vector3.Cross(q - p, x - p).Y;
        for (int i = 1; i < a.Count; ++i)
        for (int j = 1; j < b.Count; ++j)
            if (Side(a[i-1], a[i], b[j-1]) * Side(a[i-1], a[i], b[j]) < 0 &&
                Side(b[j-1], b[j], a[i-1]) * Side(b[j-1], b[j], a[i]) < 0) return 0;
        return Math.Min(a.Min(v => Distance(b, v)), b.Min(v => Distance(a, v)));
    }

    static float Nearest(CastMember guest, Vector3 seat, VisitPlan plan, List<Vector3>[] paths)
    {
        float closest = float.PositiveInfinity;
        for (int j = 0; j < paths.Length; j++)
            if (plan.cast[j] == guest) closest = Math.Min(closest, Distance(paths[j], seat));
        return closest;
    }

    static void Audit(VisitPlan plan, StreamWriter file, bool original)
    {
        int id = plan.scenario;
        var seats = For(id);
        var before = plan.cast.ToArray();
        var guests = Choose(plan, seats.Length);
        var fallback = CastRoster.Seated(id, plan.castSeed, plan.cast, seats.Length);
        var paths = Routes(id, plan);
        Require(plan.cast.SequenceEqual(before), "Seating mutated a walking assignment");
        Require(guests.SequenceEqual(Choose(plan, seats.Length)), "Non-repeatable seating");
        Require(guests.Distinct().Count() == seats.Length, "Duplicate seat assignment");
        Require(guests.All(g => g.Adult && g != plan.cast[0] && g != plan.cast[11] &&
            g != plan.cast[CastRoster.FamilyHost]), "Ineligible seat assignment");

        if (CastRoster.PublicVenue(id))
        {
            Require(plan.cast[CastRoster.FamilyHost].Adult && plan.cast[CastRoster.FamilyGuest].Child,
                "Missing family pairing");
            if (id < 2) Require(plan.cast[CastRoster.Nursery].Infant, "Missing supervised infant");
        }
        else
        {
            Require(plan.cast.All(x => x.Adult), "Underage worker");
            for (int slot = 0; slot < plan.cast.Length; ++slot)
                Require(WardrobePlan.For(id, slot, plan.cast[slot], false) == Uniform.Work, "Missing workwear");
            foreach (var guest in guests)
                Require(WardrobePlan.For(id, CastRoster.Nursery + 1, guest, true) == Uniform.Work, "Seated workwear");
        }

        float walking = float.PositiveInfinity;
        for (int i = 0; i < paths.Length; ++i)
        for (int j = i + 1; j < paths.Length; ++j)
            if (plan.cast[i] == plan.cast[j])
                walking = Math.Min(walking, Distance(paths[i], paths[j]));

        var d = new float[seats.Length];
        for (int i = 0; i < seats.Length; i++)
        {
            d[i] = Nearest(guests[i], seats[i].seat, plan, paths);
            if (!original)
                Require(Nearest(fallback[i], seats[i].seat, plan, paths) >= 3, "Unsafe fallback assignment");
        }

        string Names(IEnumerable<CastMember> people) => string.Join(",", people.Select(x => x.name));
        string coordinates = string.Join(",", d.Select(x => x.ToString("F4")));
        string role = $"{plan.castSeed},{plan.crowdSeed},{plan.firstCounter},{plan.helperSlot}," +
            $"{string.Join(",", plan.marks)},{string.Join(",", plan.variants)},{plan.openingSeconds:R}";
        file.WriteLine($"{id} {plan.seed} {role} {Names(plan.cast)} {Names(guests)} {coordinates} {walking:F4}");
    }

    // Combine every observed seated role with every attainable destination pattern
    // at that counter. This catches hazards hidden by correlations in the draws.
    static void Sweep(int id)
    {
        var director = new EmergencyDirector(13090 + id);
        var seats = For(id);
        var seen = new HashSet<string>();
        var used = new HashSet<(bool second, int seat, int role)>();
        var blocked = new HashSet<(bool second, int seat, int role)>();
        for (int trial = 0; trial < 20000 && (trial < 2500 || seen.Count < 288); trial++)
        {
            var plan = director.Next(id, trial % 2 == 0, Bounds[id]);
            var guests = Choose(plan, seats.Length);
            var fallback = CastRoster.Seated(id, plan.castSeed, plan.cast, seats.Length);
            for (int i = 0; i < seats.Length; ++i)
            {
                used.Add((plan.firstCounter, i, Array.IndexOf(plan.cast, guests[i])));
                used.Add((plan.firstCounter, i, Array.IndexOf(plan.cast, fallback[i])));
            }
            string key = $"{plan.firstCounter}-{string.Join(",", plan.marks)}-{string.Join(",", plan.variants)}";
            if (!seen.Add(key)) continue;
            var paths = Routes(id, plan);
            for (int k = 0; k < paths.Length; k++)
            {
                for (int i = 0; i < seats.Length; ++i)
                    if (Distance(paths[k], seats[i].seat) < 3)
                        blocked.Add((plan.firstCounter, i, Array.IndexOf(plan.cast, plan.cast[k])));
                for (int j = k + 1; j < paths.Length; j++)
                    if (plan.cast[k] == plan.cast[j])
                        Require(Distance(paths[k], paths[j]) >= 3, "Matching routes meet in destination sweep");
            }
        }
        // 3 choices for the south visitor × 6 ordered remaining marks ×
        // 8 binary variants × 2 possible counters.
        Require(seen.Count == 288, "Missing destination patterns");
        Require(!used.Overlaps(blocked), "A seated role is too close to a possible route");
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        bool original = args[1] == "original";
        using var file = new StreamWriter(Path.Combine(args[0], args[1] + ".tsv"));
        for (int id = 0; id < 5; id++)
        {
            var director = new EmergencyDirector(2301 + id);
            Audit(EmergencyDirector.Rehearse(id, true, 180), file, original);
            for (int i = 0; i < 2000; i++)
                Audit(director.Next(id, (i & 1) != 0, Bounds[id]), file, original);
            if (!original) Sweep(id);
        }
        var sample = EmergencyDirector.Rehearse(0, true, 180);
        for (int i = 0; i < 500; i++) Choose(sample, 4);
        long start = GC.GetAllocatedBytesForCurrentThread();
        for (int i = 0; i < 512; i++) Choose(sample, 4);
        long bytes = GC.GetAllocatedBytesForCurrentThread() - start;
        Console.WriteLine($"{args[1]} seating averaged {bytes / 512.0:F1} bytes in the managed fixture.");
    }
}
