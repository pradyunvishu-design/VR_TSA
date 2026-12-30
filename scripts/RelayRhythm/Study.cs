using System;
using First180.Practice;
using Vector3 = UnityEngine.Vector3;
using Pt = System.Numerics.Vector3;

// DiscoveryStudy supplies the actual two routes. The two menu walkers below
// sample the unobstructed lane and turn, independent of player avoidance.
internal static partial class VisitStudy
{
    static int receipts, readClock, watchedFood, watchedQueue;
    static float earliest = float.MaxValue;

    static void Require(bool ok, string reason)
    {
        receipts++;
        if (!ok) throw new InvalidOperationException(reason);
    }

    static void Profile(VisitPlan plan, int run)
    {
        var marks = new Pt[3];
        for (int i = 0; i < marks.Length; i++) marks[i] = Marks[1][2 * plan.marks[i] + plan.variants[i]];
        var first = Journey(1, 0, marks, plan.firstCounter ? 0 : 1);
        var second = Journey(1, 1, marks, plan.firstCounter ? 1 : 0);
        SpaceCrossingPaths(first, second);
        float ready = Math.Max(first.startDelay + first.Duration, second.startDelay + second.Duration);
        float lowerBound = Math.Max(plan.openingSeconds, ready + ActivityCadence.MinimumActivity(1, plan.reactionSeconds));
        earliest = Math.Min(earliest, lowerBound);
        Require(lowerBound > 10, "window is longer than the available ordinary visit");

        var root = new GameObject("Hall");
        var hall = root.AddComponent<PracticeRoom>();
        hall.Visit = plan;
        var venue = new GameObject("Location art");
        root.roots = new[] { venue };
        venue.AddComponent<VenueMotion>();
        var dial = new GameObject("Southbound station clock").AddComponent<MeshRenderer>();
        dial.bounds = new UnityEngine.Bounds(new(3.8f, 3.7125f, -2.2685f), new(1.13f, 2.117f, .321f));
        venue.parts.Add(dial);
        var routine = root.AddComponent<ScenarioRoutine>();
        var tray = new GameObject("Servery lunch tray").transform;
        tray.SetParent(root.transform, false);
        new GameObject("Sandwich").transform.SetParent(tray, false);
        tray.position = second.pickup.Z < 0 ? new(-7.8f, .969f, -16.21f) : new(6.72f, 1.228f, 7.34f);
        routine.PeerHasCollectedProp = true;

        var actors = (hall.CastStage = root.AddComponent<PulseCastStage>()).people;
        PulseCastActor Add(int slot, float x, float z, Vector3 facing)
        {
            var a = actors[slot] = new GameObject("Actor").AddComponent<PulseCastActor>();
            a.Anchor.position = new Vector3(x, 0, z);
            a.Head.position = new Vector3(x, slot == 15 ? 1.15f : plan.cast[slot].height - .14f, z);
            a.Facing = facing.normalized;
            return a;
        }
        var server = Add(3, .85f, 6.78f, -Vector3.forward);
        var guest = Add(4, -.85f, 5.6f, -Vector3.forward);
        var friend = Add(9, 6.45f, -18.7f, -Vector3.forward);
        var grill = Add(10, -6.38f, -23.05f, -Vector3.right);
        var trayGuest = Add(11, 6.67f, -22.62f, new(-3.62f, 0, 1.82f));
        var seated = Add(15, -4.41f, 3.05f, Vector3.right);
        guest.Member = plan.cast[4];
        seated.Member = CastRoster.Seated(1, plan.castSeed, plan.cast, 4, plan.firstCounter)[2];
        seated.Seated = true;
        int test = run % 5;
        Camera.main = new GameObject("Viewer").AddComponent<Camera>();
        Camera.main.transform.position = test == 3 ? trayGuest.Head.position + Vector3.forward : Vector3.zero;
        friend.IsTalking = test == 1;
        trayGuest.IsTalking = test == 2;
        seated.IsTalking = server.IsTalking = grill.IsTalking = test == 4;
        var layer = root.AddComponent<DiningActivity>();
        layer.Install(hall);

        var random = new Random(plan.seed ^ 787);
        int hz = (run / 5 % 3) switch { 0 => 15, 1 => 72, _ => 90 };
        float dt = 1f / hz;
        float pause = 1.67f + .78f * (float)random.NextDouble();
        float customerPause = 1.27f + .78f * (float)random.NextDouble();
        void Move(PulseCastActor actor, float time, float speed, float start, float end, float delay, bool employee)
        {
            float duration = (start - end) / speed;
            float homeward = time - duration - delay;
            float z = Math.Max(end, start - time * speed) + Math.Clamp(homeward * speed, 0, start - end);
            var delta = new Vector3(0, 0, z - actor.Anchor.position.z);
            actor.Anchor.position += delta;
            actor.Head.position += delta;
            bool waiting = time >= duration && homeward < 0 || homeward >= duration;
            float heading = homeward < 0 ? 180 : 0;
            if (employee)
            {
                actor.Activity = waiting ? Dwell(1) : VenueActivity.Idle;
                if (waiting) heading = homeward < 0 ? Math.Max(90, 180 - 220 * (time - duration))
                                                   : Math.Min(90, 220 * (homeward - duration));
            }
            float radians = heading * MathF.PI / 180;
            actor.Facing = new Vector3(MathF.Sin(radians), 0, MathF.Cos(radians));
        }
        for (int tick = 0; tick < 10 * hz; tick++)
        {
            Move(server, tick * dt, .91f, 6.78f, 4.08f, pause, true);
            Move(guest, tick * dt, .79f, 5.60f, 2.75f, customerPause, false);
            layer.Step(dt);
            if (tick == 0) Require(server.scans == 0 && guest.scans == 0, "backwards glance");
        }
        Require(server.acts == 0 && server.scans == (test == 4 ? 0 : 2), "server double-act or missed dwell");
        Require(guest.acts == 1 && guest.subject.name == "Hot menu | view", "west menu");
        Require(grill.acts == (test == 4 ? 0 : 1), "cartons, once per arrival");
        Require(seated.acts == 0, "standing work pose at a table");
        Require(test == 4 ? seated.scans == 0 : seated.scans is >= 2 and <= 4, "seated timing");
        if (seated.scans != 0)
        {
            Require(seated.subject != guest.Head || guest.Member != seated.Member, "same performer exchange");
            if (seated.subject == guest.Head) watchedQueue++;
            else if (seated.subject.name == "Market roll") watchedFood++;
            else throw new InvalidOperationException("wrong dining focus");
        }
        bool check = test == 0 || test == 4;
        Require(trayGuest.scans == (check ? 1 : 0), "clock attention during conversation or player contact");
        if (check)
        {
            readClock++;
            Require((trayGuest.subject.position - new Vector3(3.8f, 3.219f, -2.429f)).sqrMagnitude < 1e-6f,
                "dial aim");
        }

        int previous = seated.scans + trayGuest.scans + server.scans;
        hall.EmergencyActive = true;
        layer.Incident();
        layer.Step(18f);
        Require(previous == seated.scans + trayGuest.scans + server.scans, "ordinary action after onset");
    }

    static void Main()
    {
        for (int id = 0; id < 5; id++)
        {
            var old = id == 4 ? VenueActivity.Listening : VenueActivity.Working;
            Require(Dwell(id) == (id == 1 ? VenueActivity.Listening : old), "unexpected dwell change");
        }
        for (int scored = 0; scored < 2; scored++)
        {
            var director = new EmergencyDirector(180 + 37 + scored);
            for (int n = 0; n < 4096; n++) Profile(director.Next(1, scored == 1, Bounds[1]), n);
        }
        Require(watchedFood > 0 && watchedQueue > 0, "missing table target");
        Console.WriteLine($"PASS {receipts} checks, 8192 visits, 15/72/90 Hz. Minimum route bound {earliest:F2} s.");
        Console.WriteLine($"PASS {readClock} clock looks. Last seated look to queue {watchedQueue}, lunch {watchedFood}.");
    }
}
