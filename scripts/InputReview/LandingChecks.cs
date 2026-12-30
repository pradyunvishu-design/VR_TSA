using System;
using System.Globalization;
using System.Numerics;
using First180.Practice;

// Command-line test harness. Excluded from the Unity player by location.
static class LandingChecks
{
    static int checkedCount;

    static void Check(int id, string collider, Vector3 point, bool expected, string label)
    {
        bool actual = LandingPolicy.Allows(id, collider, point);
        if (actual != expected)
            throw new Exception($"{label}, room {id}, '{collider}' {point} returned {actual}, expected {expected}");
        checkedCount++;
    }

    static void Main()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            string[] p = line.Split('\t');
            Check(int.Parse(p[0]), p[1], new Vector3(float.Parse(p[2]), float.Parse(p[3]), float.Parse(p[4])),
                p[5] == "1", p[6]);
        }

        foreach (float bad in new[] { float.NaN, float.PositiveInfinity, float.NegativeInfinity })
        {
            foreach (int id in new[] { -1, 0, 1, 2, 3, 4 })
            {
                Check(id, "Walkable ramp", new Vector3(bad, 0, 0), false, "Invalid x");
                Check(id, "Walkable ramp", new Vector3(0, bad, 0), false, "Invalid y");
                Check(id, "Walkable ramp", new Vector3(0, 0, bad), false, "Invalid z");
            }
        }
        foreach (int id in new[] { int.MinValue, -2, 5, int.MaxValue })
            Check(id, "Walkable ramp", Vector3.Zero, false, "No such scene");
        foreach (string bad in new[] { null, "", " ", "floor", "Floor joint", "Floor (Clone)", "Utility deck",
                                      "Walkable deck light", "Ramp rail", "Terrain", "Hand", "Gallery Floor" })
            Check(0, bad, Vector3.Zero, false, "Unapproved surface");
        foreach (string surface in new[] { "Walkable ramp", "Walkable deck", "Walkable terrain" })
        {
            foreach (int id in new[] { -1, 0, 1, 2, 3, 4 })
            {
                foreach (float y in new[] { -.25f, .2f, .52f, 1.1f })
                    Check(id, surface, new Vector3(0, y, 0), true, "Varying elevation");
                Check(id, surface, new Vector3(15, 0, 15), false, "Outside footprint");
                if (id == -1) Check(id, surface, new Vector3(0, .3f, 3.75f), false, "Above tree");
            }
        }

        Console.WriteLine($"PASS {checkedCount} checks against the shipped landing policy source");
    }
}
