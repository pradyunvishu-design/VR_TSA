using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using First180.Practice;

partial class Probe
{
    static GroundPoint ReadPoint(JsonElement pair) => new GroundPoint(pair[0].GetSingle(),pair[1].GetSingle());

    static void Routes(string path)
    {
        using var input = JsonDocument.Parse(File.ReadAllText(path));
        var steps = new List<GroundPoint>();
        int total = 0, active = 0, stations = 0;
        foreach (var room in input.RootElement.EnumerateArray())
        {
            var start = ReadPoint(room.GetProperty("spawn"));
            var surface = new WalkSurface();
            void AddStatic(WalkSurface map)
            {
                foreach (var item in room.GetProperty("items").EnumerateArray())
                {
                    var r=item.GetProperty("rect");
                    map.AddObstacle(r[0].GetSingle(),r[1].GetSingle(),r[2].GetSingle(),
                        r[3].GetSingle(),r[4].GetSingle(),r[5].GetSingle());
                }
            }
            AddStatic(surface);
            var marks = room.GetProperty("marks");
            for (int j=0;j<marks.GetArrayLength();j++)
            {
                var map = new WalkSurface();
                AddStatic(map);
                for (int person=0;person<marks.GetArrayLength();person++)
                {
                    // Cover both variants of each other slot simultaneously.
                    // The alternate marker in the lead's own slot can never be occupied.
                    if (person==(j^1)) continue;
                    GroundPoint anchor = ReadPoint(marks[person]);
                    foreach (var bounds in room.GetProperty("person").EnumerateArray())
                        map.AddObstacle(anchor.x+bounds[0].GetSingle(),anchor.z+bounds[1].GetSingle(),
                            bounds[2].GetSingle(),bounds[3].GetSingle());
                }
                var lead = ReadPoint(marks[j]);
                foreach (var part in room.GetProperty("approaches").EnumerateObject())
                {
                    int clear = 0;
                    foreach (var delta in part.Value.EnumerateArray())
                    {
                        var off = ReadPoint(delta);
                        var point = new GroundPoint(lead.x+off.x,lead.z+off.z);
                        total++;
                        if (!surface.Line(lead,point) || !map.Route(start,point,steps)) continue;
                        active++;
                        clear++;
                    }
                    Require(clear>0,$"No {part.Name} approach in {room.GetProperty("name")} mark {j}");
                    if (clear<part.Value.GetArrayLength())
                        Console.WriteLine($"{room.GetProperty("name")} mark {j+1} {part.Name} {clear}/{part.Value.GetArrayLength()}");
                }
                foreach (var location in room.GetProperty("aprons").EnumerateArray())
                {
                    var apron = ReadPoint(location);
                    Require(map.Route(start,apron,steps),$"No kit route {room.GetProperty("name")} mark {j}");
                    ++stations;
                }
            }
        }
        Console.WriteLine($"WalkSurface routes: {active}/{total} approaches, {stations} cart aprons");
    }
}
