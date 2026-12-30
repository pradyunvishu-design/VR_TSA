using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace First180.Practice
{
    static partial class TrailChecks
    {
        static Material flakes;
        static int testArt;

        static void SupplySnow(GameObject art)
        {
            var finishes = art.transform.Find("Venue finishes");
            if (!finishes || testArt == 1) return;
            var model = new GameObject("North Ridge", finishes);
            var panel = new GameObject("Snow and boot tracks", model.transform).AddComponent<MeshRenderer>();
            panel.bounds = new Bounds(new Vector3(0, testArt == 2 ? .15f : .001f, -8.16f), new Vector3(19.92f,0,36.3f));
            if (testArt >= 4)
            {
                panel.bounds = default;
                panel.gameObject.AddComponent<MeshFilter>().sharedMesh = new Mesh { triangles = new int[3 * 3232] };
                var ridge = new GameObject("Snowline and glacier cirque", model.transform).AddComponent<MeshRenderer>();
                ridge.gameObject.AddComponent<MeshFilter>().sharedMesh = new Mesh { triangles = new int[3 * 9075] };
                ridge.bounds = new Bounds { min = new(-97.6166f, -13.3962f, -105.3022f),
                    max = new(97.3011f, testArt == 4 ? 23 : 22.6984f, 89.1504f) };
            }
            var outside = new GameObject("North Ridge winter refuge", art.transform);
            var wind = new GameObject("Drifting snow outside shelter", outside.transform).AddComponent<ParticleSystemRenderer>();
            wind.sharedMaterial = flakes = new Material(new Shader { isSupported = testArt != 3 });
        }

        static void CheckTracks(string tsv)
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            for (testArt = 1; testArt <= 4; ++testArt)
                Require(!Mount(41, true).Layer.Contents.Find("Fresh boot marks"), "Unsupported art");
            Require(Mount(41, true).Layer.Contents.Find("Fresh boot marks"), "Optimized batch");
            testArt = 0;
            Replay(tsv);
            Signals();
            Budget();
            Console.WriteLine("PASS missing and raised ground, optimized batches, shader fallback and ordinary callbacks");
        }

        static void Signals()
        {
            // The exact same contact must look the same for any slot, weather or patient draw.
            Vector3[] sample = null;
            var point = new Vector3(7.18f, 0, -1.3f);
            for (int run = 0; run < 2 * CastRoster.WalkingCount; ++run)
            {
                int slot = run / 2;
                var room = Mount(180 + run, run % 2 == 1);
                var layer = (TrailActivity)room.Layer;
                void Frame(float dt) { layer.Step(dt); layer.DrawTracks(); }
                var mark = layer.Contents.Find("Fresh boot marks");
                var draw = mark.GetComponent<MeshRenderer>();
                var mesh = mark.GetComponent<MeshFilter>().sharedMesh;
                Require(mark.position.magnitude < .00001f && draw.sharedMaterial == flakes && !draw.enabled &&
                    !mark.GetComponent<Collider>() && !draw.receiveShadows, "World placement, material or collision");
                var actor = room.CastStage.actors[slot] ??= new GameObject("Hiker").AddComponent<PulseCastActor>();
                actor.Slot = slot;
                actor.contact = 1;
                actor.at = point;
                actor.Seated = true;
                Frame(.1f);
                actor.Seated = false;
                actor.enabled = false;
                Frame(.1f);
                actor.enabled = true;
                Require(mesh.moves == 0, "Inactive or seated");
                Frame(.1f);
                Require(mesh.moves == 1 && !draw.enabled, "Distant fade");
                Camera.main.transform.position = point + new Vector3(-2.6f, run % 2 == 0 ? 1.18f : 1.65f, 0);
                Frame(.1f);
                Require(mesh.moves == 1 && draw.enabled && mesh.colors32[12].a > 70, "Near fade or duplicate");
                sample ??= mesh.vertices;
                for (int i = 0; i < RidgeTracks.Vertices; ++i)
                    Require((mesh.vertices[i] - sample[i]).sqrMagnitude == 0, "Role-specific shape");
                int updates = mesh.tints;
                room.Paused = true;
                actor.at.z -= .63f;
                ++actor.contact;
                Frame(12f);
                Require(mesh.moves == 1 && mesh.tints == updates && draw.enabled, "Pause");
                room.Paused = false;
                room.EmergencyActive = true;
                Frame(1f);
                Require(draw.enabled && mesh.moves == 1, "Incident marks or abrupt cutoff");
                Frame(10f);
                Require(!draw.enabled && mesh.moves == 1, "Did not fade");
                foreach (var color in mesh.colors32) Require(color.a == 0, "Residual tint");
            }
            Console.WriteLine("PASS identical ordinary contacts for 12 roles in both modes, near and far visibility, pause and onset");
        }

        static void Replay(string path)
        {
            var names = new HashSet<string>();
            int n = 0, first = 0, second = 0;
            float worst = 0;
            var tracks = new RidgeTracks();
            using var output = File.CreateText("vertices.tsv");
            foreach (string line in File.ReadLines(path))
            {
                string[] r = line.Split('\t');
                if (r[0] == "name") continue;
                names.Add(r[0]);
                float A(int i) => float.Parse(r[i]);
                Vector3 contact = new(A(6), A(7), A(8)), direction = new(A(9), A(10), A(11));
                float length = A(12);
                int serial = int.Parse(r[4]);
                bool left = r[5] == "1";
                Require(serial > 0 && Math.Abs(direction.magnitude - 1f) < .0001f, "Sole sample");
                // Isolate each rig and stance for accurate shape measurements.
                for (int side = -1; side <= 1; side += 2)
                {
                    bool pathSample = r[1] == "flat" && -contact.z <= (side < 0 ? 3.31f : 3.71f);
                    if (!pathSample && side == 1) continue;
                    Vector3 root = !pathSample ? new(0,0,-10) : side < 0 ? new(-.83f,0,2.5f) : new(7.18f,0,.66f);
                    Vector3 p = root + contact * side, d = direction * side;
                    tracks.Advance(11, 0);
                    Require(tracks.Plant(0, ++n, p, d, left, length), "Missing contact");
                    Require(!tracks.Plant(0, n, p + Vector3.forward, d, left, length), "Replayed serial");
                    float low = 0, high = 0;
                    for (int j = 0; j < RidgeTracks.Vertices; ++j)
                    {
                        var v = tracks.positions[((n - 1) % RidgeTracks.Capacity) * RidgeTracks.Vertices + j];
                        Vector3 offset = v - p;
                        Require(MathF.Abs(v.y - .004f) < .00001f && offset.magnitude <= length * .68f, "Stamp envelope");
                        if (pathSample) output.WriteLine($"{side}\t{p.x}\t{p.z}\t{v.x}\t{v.y}\t{v.z}");
                        if (j < 12 || j >= 30) continue; // Heel and toe, excluding feather and lugs.
                        float extent = offset.x * d.x + offset.z * d.z;
                        low = Math.Min(low, extent);
                        high = Math.Max(high, extent);
                    }
                    float error = Math.Abs((high + low) * .5f);
                    Require(error < .008f && Math.Abs(high - low - length) < .01f, "Sole registration");
                    worst = Math.Max(error, worst);
                    if (pathSample && side < 0) ++first;
                    if (pathSample && side > 0) ++second;
                }
            }
            Require(names.Count >= 9 && first >= 30 && second >= 30, "Insufficient rigs or contacts");
            Console.WriteLine($"PASS {names.Count} rigs, {n} projected soles, overlap with two walking legs {first}/{second}. " +
                $"Maximum longitudinal centre error {1000 * worst:F2} mm.");
        }

        static void Budget()
        {
            foreach (var p in new[] { new Vector3(-5,0,3), new Vector3(0,0,-24), new Vector3(9.6f,0,-3),
                new Vector3(0,0,-23.3f), new Vector3(1,.11f,2), new Vector3(float.NaN,0,3) })
                Require(!new RidgeTracks().Plant(0,1,p,Vector3.forward,false,.285f), "Unsafe ground");

            var test = new RidgeTracks();
            for (int i = 0; i <= RidgeTracks.Capacity; ++i)
            {
                var p = new Vector3((i % 10) * .5f, 0, -3 - (i / 10) * .5f);
                Require(test.Plant(0, i + 1, p, Vector3.forward, false, .244f) == (i < RidgeTracks.Capacity), "Pool full");
                Require(!test.Plant(1, i + 1, p, Vector3.forward, true, .244f), "Stacked impressions");
            }
            test.Tint(Vector3.zero);
            Require(test.positions.Length == 4416 && test.indices.Length == 8064, "Geometry budget");
            for (int i = 0; i < test.indices.Length; i += 3)
            {
                Vector3 a = test.positions[test.indices[i]], b = test.positions[test.indices[i + 1]],
                    c = test.positions[test.indices[i + 2]];
                Require(Vector3.Cross(b - a, c - a).y > 0f, "Tread triangle winding");
            }
            test.Advance(11, 0);
            test.Tint(Vector3.zero);
            Require(!test.Visible && test.Plant(0,200,Vector3.zero,Vector3.forward,false,.244f), "Pool recycle");

            float shortest = 99, longest = 0;
            foreach (int hz in new[] { 15, 60, 90, 120 })
            foreach (float weather in new[] { 0f, .5f, 1f })
            {
                var snow = new RidgeTracks();
                var wind = new RidgeWind(41, weather);
                snow.Plant(0,1,Vector3.zero,Vector3.forward,false,.244f);
                snow.Tint(Vector3.zero);
                int f = 0, alpha = 255;
                while (snow.Visible && ++f < 11 * hz)
                {
                    wind.Sample(f / (float)hz);
                    snow.Advance(1f / hz, wind.Speed);
                    snow.Tint(Vector3.zero);
                    Require(snow.colors[12].a <= alpha, "Non-monotone fade");
                    alpha = snow.colors[12].a;
                }
                float life = f / (float)hz;
                Require(!snow.Visible && alpha == 0 && life >= 3.75f && life <= 10.1f, "Wind lifetime");
                shortest = Math.Min(shortest, life);
                longest = Math.Max(longest, life);
            }
            Require(longest - shortest > .9f, "Wind had little effect");

            void Cycle()
            {
                for (int i = 0; i < 12000; ++i)
                {
                    test.Advance(1f / 90, 21);
                    if (i % 8 == 0)
                    {
                        int j = i / 8;
                        var p = new Vector3(j % 10 * .5f,0,-3 - j / 10 % 10 * .5f);
                        test.Plant(j % 12, 300 + i, p, Vector3.forward, j % 2 == 0, .26f);
                    }
                    test.Tint(Vector3.zero);
                }
            }
            Cycle();
            test = new RidgeTracks();
            long before = GC.GetAllocatedBytesForCurrentThread();
            Cycle();
            long bytes = GC.GetAllocatedBytesForCurrentThread() - before;
            Require(bytes == 0, "Allocated inside track updates");
            Console.WriteLine($"PASS {shortest:F2}–{longest:F2} s fades, fixed pool, no duplicate stacking, " +
                $"{bytes} managed bytes in 12,000 warm CPU field updates");
        }
    }
}
