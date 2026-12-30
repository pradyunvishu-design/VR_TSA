using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using First180.Practice;
using UnityEngine;
using V = System.Numerics.Vector3;

internal static partial class VisitStudy
{
    static void Require(bool ok, string message)
    {
        if (!ok) throw new InvalidOperationException(message);
    }

    // The last .42 s of each dwell is enough for a 90° pivot at 220°/s.
    // Sweep both sides and include up to 12 mm early arrival tolerance.
    static int ReserveAll(WalkSurface map)
    {
        var cart = new Transform();
        int n = 0;
        void ParkAt(float x, float yaw)
        {
            var worker = new Vector3(x, 0, 2.40f);
            cart.rotation = Quaternion.AngleAxis(yaw, Vector3.up);
            foreach (float reach in new[] { .34f, .40f, .46f })
            foreach (float side in new[] { -.02f, 0f, .02f })
            {
                cart.position = worker + cart.rotation * Vector3.forward * reach + cart.right * side;
                Require(Park(map, worker, cart), "late brake");
                n++;
            }
        }
        for (int side = -1; side <= 1; side += 2)
        {
            for (int i = 0; i <= 277; ++i)
                ParkAt(.88f + .01f * i, 90 * side);
            float endpoint = side == 1 ? 3.65f : .88f;
            foreach (float stop in new[] { 0f, .012f })
            for (int angle = 0; angle <= 180; ++angle)
                ParkAt(endpoint - side * (stop + .91f * Math.Max(0, angle - 90) / 220f), side * 90 - angle);
        }
        return n;
    }

    static void Reach()
    {
        using var file = JsonDocument.Parse(File.ReadAllText("floor.json"));
        var scene = file.RootElement;
        var steps = new List<GroundPoint>();
        var walk = new List<Vector3>();
        GroundPoint Read(JsonElement pair) => new(pair[0].GetSingle(), pair[1].GetSingle());
        var door = Read(scene.GetProperty("spawn"));
        var marks = scene.GetProperty("marks");
        int poses = 0;
        WalkSurface Fixed(bool parked)
        {
            var floor = new WalkSurface();
            foreach (var item in scene.GetProperty("items").EnumerateArray())
            {
                var r = item.GetProperty("rect");
                floor.AddObstacle(r[0].GetSingle(), r[1].GetSingle(), r[2].GetSingle(),
                    r[3].GetSingle(), r[4].GetSingle(), r[5].GetSingle());
            }
            if (parked) poses = ReserveAll(floor);
            return floor;
        }
        // Occupy the entire surveyed cart sweep at once. Mutually exclusive
        // patient variants also coexist here, except the lead's paired mark.
        var staticOnly = Fixed(false);
        var parked = Fixed(true);
        // Check the painted approach through every chevron. A stopped trolley may
        // occupy the final crossing itself, so check the route beyond it separately.
        Require(parked.Line(new GroundPoint(1.647f, -23.45f), new GroundPoint(1.647f, .90f)),
            "green walkway blocked before crossing");
        int before = 0, after = 0, helpers = 0, kits = 0;
        for (int id = 0; id < marks.GetArrayLength(); id++)
        {
            var lead = Read(marks[id]);
            var room = Fixed(true);
            var previous = Fixed(false);
            for (int j = 0; j < marks.GetArrayLength(); j++)
            {
                if (j == (id ^ 1)) continue;
                var person = Read(marks[j]);
                foreach (var r in scene.GetProperty("person").EnumerateArray())
                {
                    foreach (var map in new[] { room, previous })
                        map.AddObstacle(person.x + r[0].GetSingle(), person.z + r[1].GetSingle(),
                            r[2].GetSingle(), r[3].GetSingle());
                }
            }
            Require(room.Route(door, new GroundPoint(1.647f, 5.3f), steps), $"no crossing {id}");
            Require(parked.Clear(lead), $"blocked patient {id}");
            var navigation = new Approach(room);
            var entrance = new Vector3(door.x, 0, door.z);
            int reached = 0;
            foreach (var offset in scene.GetProperty("approaches").GetProperty("frontal").EnumerateArray())
            {
                var d = Read(offset);
                var at = new GroundPoint(lead.x + d.x, lead.z + d.z);
                bool wasOpen = staticOnly.Line(lead, at) && previous.Route(door, at, steps);
                bool isOpen = parked.Line(lead, at) && room.Route(door, at, steps);
                Require(wasOpen == isOpen, $"changed approach {id}");
                if (wasOpen) before++;
                if (!isOpen) continue;
                after++;
                reached++;
            }
            Require(reached > 0, $"no treatment approach {id}");
            foreach (var shelf in scene.GetProperty("aprons").EnumerateArray())
            {
                Require(room.Route(door, Read(shelf), steps), $"no supply route {id}");
                kits++;
            }
            foreach (int slot in new[] { 4, 5, 9, 10 })
            {
                var lane = scene.GetProperty("lanes")[slot - 3];
                var a = Read(lane[0]);
                var b = Read(lane[1]);
                for (int point = 0; point <= 4; ++point)
                {
                    float mix = point * .25f;
                    var start = new GroundPoint(a.x + mix * (b.x - a.x), a.z + mix * (b.z - a.z));
                    Require(room.Route(start, door, steps), $"no responder route {id} {slot} {point}");
                    var from = new Vector3(start.x, 0, start.z);
                    Require(navigation.TryApproach(from, entrance, from - entrance, 1.16f, walk),
                        $"no handoff at door {id} {slot} {point}");
                    helpers++;
                }
            }
        }
        Require(before == after, "frontal clearance changed");
        Console.WriteLine($"PASS {poses} combined trolley marks, {before} before / {after} after frontal routes, " +
            $"{helpers} helper routes to door, {kits} kit aprons, {marks.GetArrayLength()} crossings.");
    }

    static void Main()
    {
        Reach();
        Visits();
    }

    // Test one unobstructed lane with an independent sequence of ordinary
    // dwell lengths. Turning can change the facing but never the route clock.
    sealed class Lane
    {
        public float x = .88f, yaw = 90, pause;
        public int sign = 1, legs;
        readonly Random random;
        public Lane(int seed) => random = new Random(seed ^ 2266);

        public void Tick(float dt, bool cue)
        {
            void Face(float target)
            {
                float turn = (target - yaw + 540) % 360 - 180;
                yaw = (yaw + Math.Clamp(turn, -220 * dt, 220 * dt) + 540) % 360 - 180;
            }
            if (pause > 0)
            {
                pause -= dt;
                if (TurnCart(cue, pause)) Face(sign < 0 ? 0 : -180);
                return;
            }
            Face(90 * sign);
            float goal = sign > 0 ? 3.65f : .88f;
            x += sign * Math.Min(.91f * dt, Math.Abs(goal - x));
            if (Math.Abs(x - goal) >= .012f) return;
            ++legs;
            sign *= -1;
            pause = 1.65f + .02f + (float)random.NextDouble() * .78f;
        }
    }

    static void Visits()
    {
        int moving = 0, resumed = 0, reversing = 0, southern = 0;
        float latest = 0, furthest = 0;
        for (int scored = 0; scored < 2; ++scored)
        {
            var director = new EmergencyDirector(180 + 74 + scored);
            for (int n = 0; n < 4096; ++n)
            {
                var plan = director.Next(2, scored == 1, Bounds[2]);
                var marks = new V[3];
                for (int i = 0; i < marks.Length; i++) marks[i] = Marks[2][plan.marks[i] * 2 + plan.variants[i]];
                var first = Journey(2, 0, marks, plan.firstCounter ? 0 : 1);
                var second = Journey(2, 1, marks, plan.firstCounter ? 1 : 0);
                SpaceCrossingPaths(first, second);
                float travel = Math.Max(first.startDelay + first.Duration, second.startDelay + second.Duration);
                // Use the lower timing bound. Real visits can extend the ordinary
                // scene indefinitely by moving away or talking to a bystander.
                float onset = Math.Max(plan.openingSeconds, travel + ActivityCadence.MinimumActivity(2, plan.reactionSeconds));
                int hz = (n % 3) switch { 0 => 15, 1 => 72, _ => 90 };
                float dt = 1f / hz;
                var old = new Lane(plan.seed);
                var current = new Lane(plan.seed);
                var response = new WitnessResponse(plan, 3);
                Require(!Braked(response, false, true), "early stop");
                for (int t = 0; t < hz * onset; ++t)
                {
                    old.Tick(dt, false);
                    current.Tick(dt, true);
                    Require(old.x == current.x && old.sign == current.sign && old.legs == current.legs
                        && old.pause == current.pause, "lane length or duration changed");
                    if (current.x > 2.265f) Require(Math.Abs(current.yaw) <= 90.01f, "patient-side turn");
                    else Require(Math.Abs(current.yaw) >= 89.99f, "cone-side turn");
                }

                float Distance(Lane lane) => V.Distance(marks[0], new V(lane.x, 0, 2.40f));
                float stopX = current.x, stopYaw = current.yaw;
                if (Math.Abs(Math.Abs(stopYaw) - 90) > .1f) reversing++;
                bool sight = n % 2 == 0 && Distance(current) < 9;
                response.Notice(Distance(current), sight, true, true);
                Require(response.Phase == WitnessPhase.Orienting && !response.Attending &&
                    Braked(response, true, true), "late stop during orientation");
                bool heard = response.HeardIncident;
                var prior = new WitnessResponse(plan, 3);
                prior.Notice(Distance(old), sight, true, true);
                float rolled = 0;
                bool watched = false, restart = false;
                for (int tick = 1; tick <= 30 * hz; ++tick)
                {
                    prior.Tick(dt, Distance(old) < 4.8f);
                    response.Tick(dt, Distance(current) < 4.8f);
                    if (prior.Attending)
                    {
                        if (!watched) latest = Math.Max(latest, tick * dt);
                        watched = true;
                    }
                    else
                    {
                        float x = old.x;
                        old.Tick(dt, false);
                        if (!watched) rolled += Math.Abs(old.x - x);
                        else if (old.x != x) restart = true;
                    }
                    if (!Braked(response, true, true)) current.Tick(dt, true);
                    Require(current.x == stopX && current.yaw == stopYaw, "cart drift");
                    Require(Braked(response, true, false) == response.Attending, "other witness frozen");
                }
                if (rolled > 0) moving++;
                if (restart) resumed++;
                if (marks[0].Z < -10)
                {
                    ++southern;
                    Require(restart, "former southern restart control not exercised");
                }
                furthest = Math.Max(furthest, rolled);
                Require(response.SawOnset == sight && response.HeardIncident == heard, "changed account");
                Require(response.Start(WitnessDuty.Answer) && Braked(response, true, true), "lost testimony");
                response.FinishDuty();
                Require(Braked(response, true, true) && response.Duty == WitnessDuty.None, "restart after answer");
            }
        }
        Require(reversing > 0 && southern > 0 && resumed > southern, "missing trial group");
        Console.WriteLine($"PASS 8192 director visits at 15/72/90 Hz. {reversing} mid-turn, {southern} southern. " +
            $"Old rolling {moving} (peak {furthest:F2} m, delay {latest:F2} s), resumed {resumed}. New movement 0.");
    }
}
