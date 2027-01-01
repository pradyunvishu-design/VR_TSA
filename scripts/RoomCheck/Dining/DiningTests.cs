using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using UnityEngine;

namespace First180.Practice
{
    static class DiningTests
    {
        static readonly MethodInfo Pose = typeof(DiningActivity).GetMethod("LateUpdate",
            BindingFlags.NonPublic | BindingFlags.Instance);

        static void Check(bool ok, string label)
        {
            if (!ok) throw new InvalidOperationException(label);
        }

        static Transform Child(Transform parent, string name, Vector3 position)
        {
            var child = new GameObject(name).transform;
            child.SetParent(parent, false);
            child.position = position;
            return child;
        }

        static void Visit(int seed, int hz, bool assessment, HashSet<int> marks)
        {
            var system = new GameObject("Scenario systems");
            var room = system.AddComponent<PracticeRoom>();
            var venue = new GameObject("Location art");
            system.roots = new[] { venue };
            venue.AddComponent<VenueMotion>();
            var train = new GameObject("Ridge express").AddComponent<MeshRenderer>();
            train.bounds = new Bounds(new Vector3(17.756f,1.25f,-8.935f), Vector3.one);
            venue.parts.Add(train);
            var clock = new GameObject("Southbound station clock").AddComponent<MeshRenderer>();
            clock.bounds = new Bounds(new Vector3(3.8f,3.219f,-2.23f), Vector3.one);
            venue.parts.Add(clock);
            var plan = room.Visit = EmergencyDirector.Rehearse(1, assessment, seed);
            marks.Add(plan.marks[0] * 2 + plan.variants[0]);
            room.CastStage = system.AddComponent<PulseCastStage>();
            var people = room.CastStage.people;
            if (seed % 3 != 0)
            {
                for (int i = 0; i < people.Length; i++)
                    people[i] = new GameObject("Guest").AddComponent<PulseCastActor>();
                people[15].Seated = true;
                people[15].Member = CastRoster.Seated(1, plan.castSeed, plan.cast, 4, plan.firstCounter)[2];
                people[15].Anchor.position = new Vector3(-4.41f,0,3.05f);
                people[15].Facing = Vector3.right;
                people[3].Anchor.position = new Vector3(.85f, 0, 6.78f);
                people[3].Facing = Vector3.right;
                people[4].Anchor.position = new Vector3(-.85f, 0, 5.6f);
                people[4].Member = plan.cast[4];
                people[10].Anchor.position = new Vector3(-6.38f, 0, -23.05f);
                people[10].Facing = -Vector3.right;
                Child(people[6].Anchor, "Cafeteria tray", Vector3.one);
            }
            var routine = system.AddComponent<ScenarioRoutine>();
            Transform Order(string name, int slot, Vector3 at)
            {
                if (plan.marks[slot] == 3) at = new Vector3(-7.8f, .969f, -16.21f);
                var tray = Child(system.transform, name, at);
                Child(tray, "Sandwich", at);
                return tray;
            }
            int first = plan.firstCounter ? 0 : 1;
            var west = Order("Lunch tray", first, new Vector3(-6.33f,.994f,5.06f));
            var east = Order("Servery lunch tray", 1 - first, new Vector3(6.72f,1.228f,7.34f));
            routine.ActiveProp = plan.firstCounter ? west : east;
            var layer = system.AddComponent<DiningActivity>();
            layer.Install(room);
            var parts = layer.Contents.children;
            var controls = parts.Select(t => t.GetComponent<BoxCollider>()).Where(c => c != null).ToArray();
            Check(controls.Length == 3 && controls.All(c => c.isTrigger), "prop ownership");
            var hot = controls[0];
            var grill = controls[1];
            var trayReturn = controls[2];
            var prop = hot.GetComponent<ScenarioProp>();
            Check(prop.Available(1.65f) && !prop.Available(1.651f) && !prop.Available(-1), "reach");
            Dispatch.Hand(hot, 1.7f, true);
            Dispatch.Hand(hot, 1, false);
            Dispatch.Desktop((hot,1), true, new Care {held=true});
            Check(room.audio.Count == 0, "no press, out of reach, held tool");
            void Step(float delta)
            {
                layer.Step(delta);
                Pose.Invoke(layer, null);
            }
            room.Paused = true;
            Dispatch.Hand(hot, 1, true);
            Step(1);
            room.Paused = false;
            PracticeSession.Get().loading = true;
            Dispatch.Desktop((grill,1), true, null);
            Step(2);
            PracticeSession.Get().loading = false;
            Check(room.audio.Count == 0 && layer.Age == 0, "blocked while paused/loading");

            Check(!layer.IntroDone && layer.IntroControl != null, "No credit while paused");
            var hotStart = hot.transform.position;
            Dispatch.Desktop((hot,1), true, null);
            Dispatch.Hand(hot, 1, true);
            PracticeInput.pressed = true;
            Dispatch.Desktop((grill,1), false, null);
            PracticeInput.pressed = false;
            if (seed % 2 == 0) Dispatch.Hand(trayReturn, 1, true);
            Check(layer.IntroDone, "Serving a roll completes the warm-up");
            Check(room.audio.Count(s => s == "dining.paper") == 2, "click/E and double select");
            Step(.16f);
            var mid = hot.transform.position;
            Check(mid.y > hotStart.y, "roll lifted");
            room.Paused = true;
            Step(3f);
            Check(hot.transform.position == mid, "mid-lift pause");
            room.Paused = false;
            train.bounds = new Bounds(new Vector3(17.756f,1.25f,-6f), Vector3.one);
            routine.PeerHasCollectedProp = true;
            Step(.01f);
            Check(room.audio.Count(s => s == "dining.lift") == 1, "independent peer pickup");
            routine.HasCollectedProp = true;
            for (int frame = 0; frame < hz * 2; frame++) Step(1f / hz);
            Check(room.audio.Count(s => s == "dining.lift") == 2, "one cue per real pickup");
            Check(room.audio.Count(s => s == "dining.plate") == 2, "two completed food transfers");
            Check(Math.Abs(hot.transform.position.x + 5.859f) < .001f, "hot plate contact");
            Check(Math.Abs(grill.transform.position.x + 6.491f) < .001f, "grill plate contact");
            Check(parts.Any(t => t.position == hotStart && t != hot.transform), "queue shifted");
            if (people[4])
            {
                Check(people[4].Activity == VenueActivity.Listening && people[10].Activity == VenueActivity.Listening,
                    "arrivals at both ends of hall");
                Check(people[4].subject.name == "Hot menu | view" && people[10].subject.name == "Grill cartons | view",
                    "both guests glance at a counter feature in front of them");
                Check(people[3].Activity == VenueActivity.Idle && people[3].subject.position.x > 4f,
                    "server looks east without a second gesture");
                Check(people[14].subject.position == train.bounds.center, "attention follows actual train movement");
                Check(people[7].subject == people[8].Head, "guardian looks at companion");
                Check(people[8].subject == people[7].Head || people[8].subject == people[12].Head, "family attention");
                Check(people[15].Activity == VenueActivity.Idle &&
                    ((people[15].subject == people[4].Head && people[15].Member != people[4].Member) ||
                    people[15].subject.position == new Vector3(-3.704f, .78f, 3.05f)),
                    "waiting guest keeps hands resting and looks at the queue or their lunch");
            }
            if (seed % 2 == 0)
                Check(trayReturn.transform.position == new Vector3(-9.132f,1.263f,-7.141f), "stack contact");
            else if (seed % 5 == 1) Dispatch.Hand(trayReturn, 1, true);

            room.EmergencyActive = true;
            layer.Incident();
            Check(controls.All(c => !c.enabled && !c.GetComponent<ScenarioProp>().Available(.5f)), "onset lock");
            int before = room.audio.Count;
            Dispatch.Hand(trayReturn, 1, true);
            Step(.6f);
            Check(room.audio.Count == before, "no onset before actual impact or late serving sound");
            var landing = room.PatientMark(plan.marks[0], plan.variants[0]) + new Vector3(.46f,.026f,.32f);
            routine.ActiveProp.position = landing;
            Step(.01f);
            Check(room.audio.Last() == "dining.rim", "neutral physical cue");
            Step(.09f);
            var orange = parts.Single(t => t.name == "Clementine" && t.position.y < .2f);
            var pausedAt = orange.position;
            PracticeSession.Get().loading = true;
            Step(3f);
            PracticeSession.Get().loading = false;
            Check(orange.position == pausedAt, "mid-roll loading");
            for (int frame = 0; frame < hz * 2; frame++) Step(1f / hz);
            Check(orange.position.x > landing.x + .43f && orange.position.x < landing.x + .553f &&
                Math.Abs(orange.position.y - .045f) < .0001, "fruit settles on floor");
            Check(room.audio.Count == before + 1, "one impact only");
            Check(room.audio.All(id => id == "dining.lift" || id == "dining.paper" || id == "dining.plate" ||
                id == "dining.slide" || id == "dining.stack" || id == "dining.rim"), "environmental cues only");
            if (people[6])
            {
                people[6].Anchor.Find("Cafeteria tray").position = new Vector3(8,1,1);
                Step(.1f);
                Check(parts.Any(p => p.position == new Vector3(8,1.006f,1)), "moving witness kept meal");
            }
            room.result = new object();
            float finished = layer.Age;
            Step(1f);
            Check(layer.Age == finished, "stop at result");
        }

        static void Main()
        {
            var room = new GameObject("No venue art").AddComponent<PracticeRoom>();
            var layer = room.gameObject.AddComponent<DiningActivity>();
            layer.Install(room);
            layer.Step(.5f);
            layer.Incident();
            Check(layer.Contents.children.Count == 0 && room.audio.Count == 0, "fallback without art");
            for (int i = 0; i <= 100; i++)
            {
                var start = new Vector3(-8.781f,1.077f,-6.524f);
                var end = new Vector3(-9.132f,1.263f,-7.141f);
                var tray = DiningMotion.Transfer(start, end, i / 100f, .083f);
                if (Math.Abs(tray.z-end.z) < .497f) Check(tray.y >= end.y - .0001f, "clears six-tray stack");
                Check(tray.y + .03f < 1.705f, "fits under return canopy");
                var fruit = DiningMotion.Spill(i / 100f, .34f, .06974f);
                if (fruit.x > .038f && fruit.x < .078f)
                    Check(.06974f + fruit.y - .041f > .0515f, "clears rim");
            }
            var marks = new HashSet<int>();
            foreach (int hz in new[] { 15, 72, 90 })
                for (int seed = 0; seed < 64; seed++) Visit(seed, hz, seed % 4 < 2, marks);
            Check(marks.Count == 8, "all discovery marks drawn");
            Console.WriteLine("PASS 192 simulated visits, 8 drawn marks, 15/72/90 Hz, guided and assessment");
            Console.WriteLine("PASS injected click, E and trigger hits, pause/loading/result, queues, stack, impact and missing rigs");
        }
    }
}
