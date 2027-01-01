using System;
using System.Collections.Generic;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    static class TrailChecks
    {
        static void Require(bool ok, string description)
        {
            if (!ok) throw new Exception(description);
        }

        static void Invoke(Component target, string method) =>
            target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

        static Transform Place(string label, Transform parent, Vector3 at, Vector3 scale)
        {
            var node = new GameObject(label, parent).transform;
            node.localPosition = at;
            node.localScale = scale;
            return node;
        }

        static void Weather()
        {
            var visits = new EmergencyDirector(1804);
            var leads = new HashSet<string>();
            var marks = new HashSet<(int, int)>();
            for (int visit = 0; visit < 256; ++visit)
            {
                var plan = visits.Next(4, visit % 2 == 0, IncidentBounds.Standard);
                leads.Add(plan.cast[0].name);
                marks.Add((plan.marks[0], plan.variants[0]));
                var low = new RidgeWind(plan.seed, plan.weather);
                var high = new RidgeWind(plan.seed, plan.weather);
                int fastGusts = 0, slowGusts = 0;
                for (int i = 1; i <= 90*36; i++)
                {
                    float time = i / 90f;
                    if (high.Sample(time)) fastGusts++;
                    Require(high.Speed > 0 && high.Speed <= 60 && high.Marker >= high.Speed - .0001f,
                        "Dial crossed its limits");
                    if (i % 3 != 0) continue;
                    if (low.Sample(time)) slowGusts++;
                    Require(high.Speed == low.Speed && high.CupAngle == low.CupAngle &&
                        Math.Abs(high.Peak - low.Peak) < .03f, "Frame-rate dependent instrument");
                    if (i == 90)
                    {
                        high.Reset(time);
                        low.Reset(time);
                        Require(high.Peak == high.Speed, "Peak wasn't reset to live speed");
                    }
                }
                Require(fastGusts == slowGusts && fastGusts >= 3 && fastGusts <= 5, "Gust count");
            }
            Require(leads.Count == 7 && marks.Count == 8, "Seed coverage");
            Console.WriteLine("PASS 256 plans • all seven leads, eight marks • 30/90 Hz dial, rotor, gusts and peak");
        }

        static PracticeRoom Mount(int seed, bool certification, bool missingPack = false)
        {
            var art = GameObject.Art = new GameObject("Location art");
            if (!missingPack) new GameObject("Venue finishes", art.transform).AddComponent<VenueWeather>();
            var trail = new GameObject("South concourse", art.transform);
            Place("Junction post", trail.transform, new(0,.77f,-18), new(.16f,1.54f,.16f));
            Place("Lookout rail post", trail.transform, new(3.15f,.64f,-26.12f), new(.16f,1.28f,.16f));
            Place("Waypost", trail.transform, new(-9.7f,.59f,-14.67f), new(.125f,1.18f,.125f));
            var pack = Resources.Pack = new GameObject("RidgeInstruments");
            foreach (string child in new[] { "Enamel case", "Loop Cups", "Loop Live", "Loop Peak",
                "Loop Plunger", "Loop Ribbon", "Dropped mitten", "Survey Origin" })
                new GameObject(child, pack.transform);
            new GameObject("Survey Sky", pack.transform).transform.position = Vector3.up;
            new GameObject("Survey North", pack.transform).transform.position = Vector3.forward;
            new GameObject("Survey East", pack.transform).transform.position = Vector3.right;
            if (missingPack) Resources.Pack = null;
            var system = new GameObject("Room");
            var room = GameObject.Room = system.AddComponent<PracticeRoom>();
            var register = new GameObject("Refuge trail register", system.transform);
            register.transform.position = new Vector3(-6.89f, 0, -.2f);
            Place("Register post", register.transform, new(0,.5f,.03f), new(.12f,1,.12f));
            Camera.main = new GameObject("Eye").AddComponent<Camera>();
            Camera.main.transform.position = new Vector3(.2f, 1.65f, -19.45f);
            room.Visit = EmergencyDirector.Rehearse(4, certification, seed);
            room.patients = new[] { new GameObject("Hiker").AddComponent<PracticePatient>() };
            room.patients[0].transform.position = new Vector3(3, 0, -21);
            room.CastStage = system.AddComponent<PulseCastStage>();
            var lead = room.CastStage.actors[0] = new GameObject("Lead").AddComponent<PulseCastActor>();
            lead.LeftHand = new GameObject("Hand").transform;
            lead.LeftHand.position = new Vector3(3.24f, 1.33f, -21.26f);
            room.CastStage.actors[11] = new GameObject("Reader").AddComponent<PulseCastActor>();
            system.AddComponent<TreatmentManager>();
            room.Setup();
            return room;
        }

        static void ControlsAndOnset(bool assessment)
        {
            var room = Mount(assessment ? 6 : 135, assessment);
            Require(room.Layer is TrailActivity && room.Layer.Training != assessment, "Layer hook");
            var layer = room.Layer;
            var root = layer.Contents;
            var button = root.Find("Loop Plunger pivot");
            var prop = button.GetComponent<ScenarioProp>();
            var shape = button.GetComponent<BoxCollider>();
            var mitten = root.Find("Dropped mitten pivot");
            Require(!mitten.gameObject.activeSelf && shape.isTrigger, "Premature cue or blocking collider");
            Require((button.position - new Vector3(.181f,1.046f,-18.222f)).magnitude < .0001f, "Gauge placement");
            Require(!prop.Use(-.001f) && !prop.Use(1.851f) && prop.Available(1.85f), "Prop reach");
            int clicks = 0, gusts = 0, drops = 0;
            room.LocalCue += (id, pos) =>
            {
                switch (id)
                {
                    case "trail.peak_reset": clicks++; break;
                    case "trail.cup_rattle": gusts++; break;
                    case "trail.mitten_snow": drops++; break;
                    default: throw new Exception("Unregistered cue in test " + id);
                }
            };

            var player = new GameObject("Player");
            player.AddComponent<CharacterController>();
            var desktop = player.AddComponent<PracticePlayer>();
            desktop.view = Camera.main;
            var xr = player.AddComponent<VRInteractionManager>();
            xr.head = Camera.main;
            xr.leftHand = new GameObject("L").transform;
            xr.rightHand = new GameObject("R").transform;
            Invoke(xr, "Start");
            Physics.injected = new RaycastHit { collider = shape, distance = 1.32f };
            XRSettings.isDeviceActive = false;
            PracticeInput.click = true;
            room.overPanel = true;
            Invoke(desktop, "Update");
            Require(!((TrailActivity)layer).IntroDone, "No warm-up credit through panel");
            Require(clicks == 0, "Mouse hit through panel");
            room.overPanel = false;
            Invoke(desktop, "Update");
            Require(((TrailActivity)layer).IntroDone, "Resetting the peak completes the warm-up");
            Require(clicks == 1 && desktop.targetLabel.Contains("Reset peak wind"), "Mouse route");
            PracticeInput.click = false;
            PracticeInput.press = true;
            Invoke(desktop, "Update");
            Require(clicks == 1, "Duplicate selection");
            var snow = GameObject.Art.transform.Find("Venue finishes").GetComponent<VenueWeather>();
            var weather = new RidgeWind(room.Visit.seed, room.Visit.weather);
            Require(snow.samples == 1 && snow.speed == weather.Speed, "First weather sample");
            layer.Step(.105f);
            weather.Sample(.105f);
            Require(snow.samples == 2 && snow.speed == weather.Speed, "Drift follows the dial");
            Require(Math.Abs(button.localPosition.z + .203f) < .00001f, "Plunger depression");
            room.Paused = true;
            layer.Step(50f);
            Require(layer.Age == .105f && !prop.Use(.5f), "Paused");
            room.Paused = false;
            PracticeSession.Get().loading = true;
            layer.Step(50f);
            Require(layer.Age == .105f && !prop.Use(.5f), "Loading");
            PracticeSession.Get().loading = false;
            Require(snow.samples == 2 && snow.speed == weather.Speed, "No gust updates during pause or loading");
            layer.Step(.15f);
            Invoke(desktop, "Update");
            Require(clicks == 2 && button.localPosition.z == -.222f, "Keyboard route or spring return");
            PracticeInput.press = false;
            layer.Step(.3f);

            XRSettings.isDeviceActive = true;
            InputDevice.left = InputDevice.right = false;
            Invoke(xr, "Update");
            InputDevice.left = InputDevice.right = true;
            Invoke(xr, "Update");
            Require(clicks == 3, "Simultaneous XR rays");
            layer.Step(.3f);
            Invoke(xr, "Update");
            Require(clicks == 3, "Held trigger retriggered");
            InputDevice.left = InputDevice.right = false;
            Invoke(xr, "Update");
            InputDevice.right = true;
            Invoke(xr, "Update");
            Require(clicks == 4, "Right controller");
            InputDevice.right = false;
            Invoke(xr, "Update");
            layer.Step(.23f);
            InputDevice.left = true;
            Invoke(xr, "Update");
            Require(clicks == 5, "Left controller");
            InputDevice.left = false;
            Invoke(xr, "Update");
            Camera.main.transform.position = new Vector3(0, 1.6f, -17);
            layer.Step(.3f);
            Require(!shape.enabled && !prop.Use(1f), "Back of sign");
            Camera.main.transform.position = new Vector3(0, 1.6f, -19.5f);
            layer.Step(3f);
            Require(gusts == 1 && room.CastStage.actors[11].focus == root.Find("Loop Cups pivot"), "Map reader");
            Require(!mitten.gameObject.activeSelf && shape.enabled && !room.EmergencyActive, "Lead leaked or onset changed");
            room.EmergencyActive = true;
            layer.Incident();
            Require(!prop.Use(.5f) && !shape.enabled, "Prop during emergency");
            layer.Step(.54f);
            Require(!mitten.gameObject.activeSelf, "Map overlap");
            layer.Care("shelter", false);
            layer.Step(.19f);
            Require(mitten.gameObject.activeSelf && mitten.position.y > 1, "Left-hand release");
            layer.Step(1f);
            var at = mitten.position;
            Require(drops == 1 && (at - new Vector3(3.4f,.022f,-21.39f)).magnitude < .001f, "Landing");
            layer.Care("shelter", true);
            layer.Lead.position = new Vector3(-5,.2f,3);
            layer.Step(20f);
            Require(gusts == 1 && drops == 1 && (at - mitten.position).magnitude == 0, "Handoff state");
            var age = layer.Age;
            room.result = new object();
            layer.Step(2f);
            Require(layer.Age == age, "Result freeze");
            Console.WriteLine($"PASS {(assessment ? "Certification" : "Training")} • click/E, XR left+right, pause/loading, onset and shelter");
        }

        public static void Main()
        {
            Weather();
            ControlsAndOnset(false);
            ControlsAndOnset(true);
            var remote = Mount(34, false);
            var reader = remote.CastStage.actors[11];
            reader.Activity = VenueActivity.Reading;
            Camera.main.transform.position = new Vector3(-5, 1.7f, 3);
            remote.LocalCue += (id, pos) => throw new Exception("Rattle inside the refuge");
            remote.Layer.Step(4.5f);
            Require(!reader.focus, "Existing gesture interrupted");
            var fallback = Mount(35, false);
            fallback.CastStage = null;
            fallback.EmergencyActive = true;
            fallback.Layer.Incident();
            fallback.Layer.Step(1.8f);
            Require(fallback.Layer.Contents.Find("Dropped mitten pivot").gameObject.activeSelf, "Missing hand fallback");
            var fast = Mount(36, true);
            fast.EmergencyActive = true;
            fast.Layer.Incident();
            fast.Layer.Care("shelter", true);
            fast.Layer.Lead.position = new Vector3(-5,.2f,3);
            fast.Layer.Step(.75f);
            Require(fast.Layer.Contents.Find("Dropped mitten pivot").position.z < -21f, "Early handoff");
            var missing = Mount(37, true, true);
            missing.Layer.Step(6f);
            missing.Layer.Incident();
            missing.Layer.Care("shelter", true);
            Require(!missing.Layer.Contents.Find("Loop Plunger pivot"), "Broken asset fallback");
            Console.WriteLine("PASS refuge quiet, busy reader, absent rig, early handoff and absent art • headless doubles, injected hits");
        }
    }
}
