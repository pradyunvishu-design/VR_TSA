using System;
using System.IO;
using System.Collections.Generic;
using System.Text.Json;
using First180.Practice;

static partial class PulseTests
{
    static void Navigation(string path)
    {
        var steps = new List<GroundPoint>();
        var left = new GroundPoint(-3f, 0);
        var right = new GroundPoint(3f, 0);
        var map = new WalkSurface();
        Check(map.Route(left, right, steps) && steps.Count == 1, "Unobstructed walk");
        map.AddObstacle(0, 0, .035f, 2);
        Check(map.Route(left, right, steps) && steps.Count > 1, "Path bends around slender rail");
        var current = left;
        foreach (var turn in steps)
        {
            Check(map.Line(current, turn), "No shortcut through solid rail");
            current = turn;
        }
        Check(current.SquaredDistance(right) < .000001f, "Route ends at requested point");
        map.AddObstacle(0, 0, .025f, 26);
        Check(!map.Route(left, right, steps) && steps.Count == 0, "No walking through a sealed wall");
        Check(!map.Route(left, new GroundPoint(88, 0), steps), "No wandering beyond venue");
        Check(!map.Clear(new GroundPoint(float.NaN, float.PositiveInfinity)), "Non-finite point rejected");

        var angled = new WalkSurface();
        angled.AddObstacle(-2f, -1f, 2f, .1f, .707107f, .707107f);
        Check(!angled.Clear(new GroundPoint(-1.1f, -.1f)), "Solid along rotated bench");
        Check(angled.Clear(new GroundPoint(-1.1f, -1.9f)), "Empty corner of rotated bench bounds");

        using var layouts = JsonDocument.Parse(File.ReadAllText(path));
        int venues = 0, marks = 0, approaches = 0, minimum = 12;
        var results = new List<object>();
        foreach (var scene in layouts.RootElement.EnumerateArray())
        {
            var surface = new WalkSurface();
            var name = scene.GetProperty("name").GetString();
            foreach (var item in scene.GetProperty("items").EnumerateArray())
            {
                var r = item.GetProperty("rect");
                surface.AddObstacle(r[0].GetSingle(), r[1].GetSingle(), r[2].GetSingle(),
                    r[3].GetSingle(), r[4].GetSingle(), r[5].GetSingle());
            }
            var spawn = scene.GetProperty("spawn");
            var origin = new GroundPoint(spawn[0].GetSingle(), spawn[1].GetSingle());
            Check(surface.Clear(origin), name + " arrival is free");
            ++venues;
            int slot = CastRoster.FirstWitness;
            foreach (var lane in scene.GetProperty("lanes").EnumerateArray())
            {
                var a = new GroundPoint(lane[0][0].GetSingle(), lane[0][1].GetSingle());
                var b = new GroundPoint(lane[1][0].GetSingle(), lane[1][1].GetSingle());
                Check(surface.Line(a,b), name + " standing and walking lane clear for " + slot);
                if (slot == 4 || slot == 10)
                    Check(surface.Route(a, origin, steps) && surface.Route(b, origin, steps),
                        name + " helper " + slot + " can reach the entry from either end of the aisle");
                slot++;
            }
            foreach (var m in scene.GetProperty("marks").EnumerateArray())
            {
                ++marks;
                var incident = new GroundPoint(m[0].GetSingle(), m[1].GetSingle());
                Check(surface.Clear(incident), name + " emergency position is clear at " + incident.x + ", " + incident.z);
                if (name=="Workshop_LostLimb")
                {
                    for (int start=0;start<16;++start)
                    {
                        int skip = 3;
                        double angle=start*Math.PI/8;
                        Check(RecoveryBerth.TryFit(surface,incident,(float)Math.Cos(angle),(float)Math.Sin(angle),
                            offer=>skip--<=0,out var berth),"Alternative safe recovery berth with three blocked approaches");
                        Check(surface.Route(origin,berth.front,steps) && surface.Line(incident,berth.front),
                            "Reach recovery station from entry and patient");
                        var after=new WalkSurface();
                        foreach(var item in scene.GetProperty("items").EnumerateArray())
                        {
                            var r=item.GetProperty("rect");
                            after.AddObstacle(r[0].GetSingle(),r[1].GetSingle(),r[2].GetSingle(),r[3].GetSingle(),
                                r[4].GetSingle(),r[5].GetSingle());
                        }
                        berth.Reserve(after);
                        Check(!after.Clear(berth.centre) && after.Clear(berth.front) &&
                            after.Line(incident,berth.front) && after.Route(origin,berth.front,steps),
                            "Worktop blocks neither approach");
                    }
                    Check(!RecoveryBerth.TryFit(surface,incident,0,1,_=>false,out _),"No stand in blocked space");
                }
                int access = 0;
                var routes = new List<object>();
                for (int side = 0; side < 12; ++side)
                {
                    double angle = side * Math.PI / 6.0;
                    var spot = new GroundPoint(incident.x + (float)Math.Cos(angle) * 1.12f,
                        incident.z + (float)Math.Sin(angle) * 1.12f);
                    bool ok = surface.Line(incident, spot) && surface.Route(origin, spot, steps);
                    var route = new List<float[]> { new[] { origin.x, origin.z } };
                    routes.Add(new { ok, angle = side * 30, spot = new[] { spot.x, spot.z }, route });
                    if (!ok) continue;
                    GroundPoint from = origin;
                    foreach (var step in steps)
                    {
                        Check(surface.Line(from, step), name + " segment avoids static furniture");
                        route.Add(new[] { step.x, step.z });
                        from = step;
                    }
                    Check(from.SquaredDistance(spot) < .000001f, name + " reaches treatment radius");
                    access++; approaches++;
                }
                results.Add(new { name, access, routes });
                minimum = Math.Min(access, minimum);
                Check(access >= 3, name + " at least three reachable approach angles at " + incident.x + ", " + incident.z);
            }
        }
        File.WriteAllText(Path.ChangeExtension(path, "routes.json"), JsonSerializer.Serialize(results));
        Check(venues == 5 && marks == 40, "Surveyed every scenario and mark");
        Console.WriteLine($"PASS {venues} serialized room projections • 45 lanes • 20 helper-to-door paths • {marks} discovery marks • {approaches}/480 approaches • at least {minimum} per mark");
    }
}
