using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace First180.Practice
{
    static class Checks
    {
        static int assertions;
        static void Check(bool condition, string message)
        {
            assertions++;
            if (!condition) throw new Exception(message);
        }

        static void Run(int seed, int fps, bool certification)
        {
            var room = new GameObject("Cafe").AddComponent<PracticeRoom>();
            room.Visit = EmergencyDirector.Rehearse(0, certification, seed);
            var visit = room.Visit;
            var events = new List<(string id, Vector3 at)>();
            room.LocalCue += (id, at) => events.Add((id, at));
            var routine = room.gameObject.AddComponent<ScenarioRoutine>();
            var bar = new GameObject("Coffee for pickup").transform;
            var table = new GameObject("Window-table coffee").transform;
            bar.SetParent(room.transform, false);
            table.SetParent(room.transform, false);
            bar.position = new Vector3(-4.12f,1.22f,5.10f);
            table.position = new Vector3(7.85f,.83f,3.99f);
            var lead = routine.ActiveProp = visit.firstCounter ? bar : table;
            var peer = visit.firstCounter ? table : bar;
            if (visit.InConcourse) lead.position = new Vector3(-7.80f,1.01f,-16.21f);
            if (visit.marks[2] == 3) peer.position = new Vector3(-7.80f,1.01f,-16.21f);
            var mug = lead.gameObject.AddComponent<MeshRenderer>();
            mug.bounds = (lead.position,lead.position);
            foreach (int slot in new[] { 0, 2, 3, 11, 13 })
                room.CastStage.actors[slot] = new GameObject("guest").AddComponent<PulseCastActor>();
            var staff = room.CastStage.BySlot(3);
            var customer = room.CastStage.BySlot(visit.firstCounter ? 0 : 2);
            customer.transform.position = new Vector3(-6.45f,0,4.28f);
            staff.transform.position = new Vector3(-7.35f,0,6.71f);
            room.StartVisit();
            var layer = room.Layer;
            Check(layer is CafeActivity && layer.Training == !certification, "installation and mode");
            Transform Part(string name) => layer.Contents.Find(name);
            var key = Part("Order key").GetComponent<BoxCollider>();
            var ticket = Part("Order ticket").GetComponent<BoxCollider>();
            var pool = Part("Coffee splash");
            var pour = Part("Extraction");
            void Advance(float seconds)
            {
                int frames = (int)Math.Ceiling(seconds * fps);
                for (int i = 0; i < frames; i++) layer.Step(seconds/frames);
            }
            Check(!pool.gameObject.activeSelf && !ticket.enabled && key.isTrigger && ticket.isTrigger, "neutral setup");
            Dispatch.Hand(key,1f,false);
            Dispatch.Hand(key,1.7f,true);
            Dispatch.Desktop(key,1f,false,true,true);
            Dispatch.Desktop(key,1.7f,true,false);
            Check(events.Count == 0,"no edge, overreach or held tool");
            var start = key.transform.position;
            if (seed % 3 == 0) Dispatch.Hand(key,.8f,true);
            else Dispatch.Desktop(key,.85f,seed%3 == 1,seed%3 == 2);
            Dispatch.Hand(key,.8f,true);
            Check(events.Count == 1 && events[0].id == "cafe_ticket_press" && !key.enabled,"single press");
            Advance(.08f);
            Check((key.transform.position-start).sqrMagnitude > .005f*.005f,"key travel");
            Check((customer.Activity == VenueActivity.Listening) == (bar.position.z > 0),"acknowledge only real counter");
            Advance(.23f);
            var half = ticket.transform.position;
            Check(half.y > 1.184f && half.y < 1.302f && !ticket.enabled,"feed in progress");
            room.Paused = true;
            Advance(2);
            room.Paused = false;
            PracticeSession.Get().loading = true;
            Advance(2);
            PracticeSession.Get().loading = false;
            Check(half == ticket.transform.position && layer.Age < .32f,"pause and loading");
            Advance(.4f);
            var intro = (CafeActivity)layer;
            Check(intro.IntroControl == ticket.GetComponent<ScenarioProp>() && !intro.IntroDone, "Ticket available, not yet taken");
            Check(ticket.enabled && key.transform.position == start,"ready and key returned");
            room.Paused = true;
            Dispatch.Hand(ticket,.8f,true);
            room.Paused = false;
            Check(ticket.enabled,"cannot tear while paused");
            if (seed % 2 == 0) Dispatch.Desktop(ticket,.8f,true,false);
            else Dispatch.Hand(ticket,.6f,true);
            Advance(.7f);
            Check(events.Count == 2 && events[1].id == "cafe_ticket_tear" && !ticket.enabled,"tear");
            Check(intro.IntroDone,"Only taking the ticket completes the warm-up");
            Check(Math.Abs(ticket.transform.position.y - 1.152f) < .0001f, "paper resting on stone");
            staff.transform.position = new Vector3(-6.55f,0,6.71f);
            staff.IsTalking = true;
            Advance(.5f);
            Check(staff.Activity == VenueActivity.Idle && !pour.gameObject.activeSelf, "respect speech");
            staff.IsTalking = false;
            Advance(.6f);
            Check(staff.Activity == VenueActivity.Working && pour.gameObject.activeSelf,"staff pass");
            routine.PeerHasCollectedProp = true;
            Advance(.3f);
            routine.HasCollectedProp = true;
            Advance(4f);
            var lifts = events.Where(e => e.id == "cafe_cup_lift").ToList();
            Check(lifts.Count == 2 && lifts[0].at == peer.position && lifts[1].at == lead.position, "both pickups");
            Check(!pour.gameObject.activeSelf && Math.Abs(Part("Crema").position.y-1.321f)<.0001f, "shot filled");
            staff.Activity = VenueActivity.Idle;
            staff.Facing = new Vector3(-1,0,0);
            staff.transform.position = new Vector3(-7.05f,0,6.71f);
            Advance(.15f);
            Check(staff.Activity == VenueActivity.Listening && staff.focus == ticket.transform,"worker notices ticket");
            staff.Activity = VenueActivity.Idle;
            staff.Facing = new Vector3(1,0,0);
            staff.transform.position = new Vector3(-6.2f,0,6.71f);
            Advance(.70f);
            Check(pour.gameObject.activeSelf && events.Last().at.x == -5.909f,"player ticket runs second group");
            if (seed%2 == 0)
            {
                Advance(4f);
                Check(Math.Abs(Part("Crema(Clone)").position.y-1.321f)<.0001f,"second cup filled");
            }
            Check(!pool.gameObject.activeSelf, "no pre-onset spill");
            room.EmergencyActive = true;
            layer.Incident();
            Advance(.6f);
            Check(!pool.gameObject.activeSelf && !pour.gameObject.activeSelf, "stop pump and wait for actual drop");
            lead.position = new Vector3(-4.24f,.069f,.52f);
            mug.bounds = (new Vector3(-4.24f,0,.52f),lead.position);
            Advance(.25f);
            Check(pool.gameObject.activeSelf && pool.localScale.x > .18f && pool.localScale.x < .7f, "spreading");
            Advance(3f);
            Check(pool.position == new Vector3(-4.24f,.003f,.52f) && pool.localScale.x==1f,"landed footprint");
            Check(events.Count == 7 && events.Last().id == "cafe_coffee_splash", "one splash");
            Check(room.CastStage.BySlot(13).focus == pool, "delayed local glance");
            room.result = new object();
            float age = layer.Age;
            Advance(1f);
            Check(age == layer.Age,"stop on results");
        }

        static void SkipOrder()
        {
            var room = new GameObject("Cafe").AddComponent<PracticeRoom>();
            room.Visit = EmergencyDirector.Rehearse(0,true,72);
            var staff = new GameObject("staff").AddComponent<PulseCastActor>();
            room.CastStage.actors[3] = staff;
            int cues = 0;
            room.LocalCue += (id, _) =>
            {
                Check(id == "cafe_espresso_pull", "only a house shot when the order is skipped");
                cues++;
            };
            room.StartVisit();
            staff.transform.position = new Vector3(-6.5f,0,6.71f);
            room.Layer.Step(.03f);
            room.Layer.Step(.65f);
            room.Layer.Step(4f);
            staff.Activity = VenueActivity.Idle;
            staff.transform.position = new Vector3(-6.15f,0,6.71f);
            room.Layer.Step(.03f);
            room.Layer.Step(.65f);
            room.EmergencyActive = true;
            room.Layer.Incident();
            room.Layer.Care("safety", true);
            room.Layer.Step(1f);
            Check(cues==1 && !room.Layer.Contents.Find("Order ticket").gameObject.activeSelf,
                "no ticket or second shot without opt-in");
        }

        static void Interrupt(float elapsed)
        {
            var room = new GameObject("Cafe").AddComponent<PracticeRoom>();
            room.Visit = EmergencyDirector.Rehearse(0,true,42);
            room.StartVisit();
            var layer = room.Layer;
            var key = layer.Contents.Find("Order key").GetComponent<BoxCollider>();
            var ticket = layer.Contents.Find("Order ticket").GetComponent<BoxCollider>();
            int cues = 0;
            room.LocalCue += (_,_) => cues++;
            if (elapsed > 0f) Dispatch.Hand(key,.5f,true);
            layer.Step(elapsed);
            room.EmergencyActive = true;
            layer.Incident();
            layer.Step(1f);
            Dispatch.Hand(ticket,.5f,true);
            Dispatch.Desktop(key,.5f,true,false);
            Check(!ticket.enabled && !key.enabled && cues == (elapsed>0 ? 1 : 0), "interrupted order");
            Check(!layer.Contents.Find("Coffee splash").gameObject.activeSelf, "missing cast and routine");
        }

        public static void Main()
        {
            var draws = new Random(18047);
            var seeds = Enumerable.Range(0,64).Select(_ => draws.Next()).ToArray();
            foreach (int seed in seeds)
                foreach (int fps in new[] { 15, 72, 120 })
                    foreach (bool certification in new[] { true, false })
                        Run(seed, fps, certification);
            var visits = seeds.Select(seed => EmergencyDirector.Rehearse(0,true,seed)).ToArray();
            var leads = visits.Select(visit => visit.cast[0]);
            Console.WriteLine("Leads: " + string.Join(", ", leads.Select(person => person.name).Distinct()));
            Check(visits.Select(v => (v.marks[0],v.variants[0])).Distinct().Count()==8, "all eight marks");
            Check(visits.Select(v => (v.firstCounter,Array.IndexOf(v.marks,3))).Distinct().Count()==6,
                "both assignment orders and all south variants");
            Check(leads.Distinct().Count()==7 && leads.All(person => person.Adult), "seven eligible adult leads");
            SkipOrder();
            foreach (float t in new[] { 0f, .02f, .33f, .70f }) Interrupt(t);
            CafeServiceArt.available = false;
            var empty = new GameObject("Fallback").AddComponent<PracticeRoom>();
            empty.StartVisit();
            empty.Layer.Step(.1f);
            empty.Layer.Incident();
            Check(empty.Layer.Age == .1f, "missing art fallback");
            Console.WriteLine($"PASS {assertions} assertions • 384 simulated café runs + interruptions and fallback");
            Console.WriteLine("Production layer + prop dispatch branches. Simulated transforms, hits, cast, service model and clock.");
        }
    }
}
