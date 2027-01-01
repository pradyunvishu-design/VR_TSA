using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    // The shared routine places the actors, seats, sandwiches and trays. Follow its
    // resolved grips after the cast has posed, even on frames where a tray changes hands.
    [DefaultExecutionOrder(480)]
    public sealed class DiningActivity : ScenarioLayer
    {
        sealed class Lunch
        {
            internal Transform tray, sleeve, fruit, nextOrder;
            internal Vector3 dock;
            internal bool collected;
        }

        readonly List<ScenarioProp> controls = new List<ScenarioProp>(3);
        internal ScenarioProp IntroControl { get; private set; }
        internal bool IntroDone { get; private set; }
        readonly List<Transfer> transfers = new List<Transfer>(8);
        readonly List<(Transform tray, Transform roll)> carried = new List<(Transform, Transform)>(2);
        readonly List<Lunch> orders = new List<Lunch>(2);
        ScenarioRoutine routine;
        DiningModels models;
        Lunch dropped;
        Transform seatLunch, clock, carriage, hotOrder, grillOrder, saladOrder;
        Transform westMenu, saladPan, takeawayStack;
        Renderer train;
        System.Random random;
        float nextGlance, nextClockCheck, rollStart, rollDistance;
        Vector3 impact;
        bool rolling, settled, trainAtPlatform, atMenu, atGrill, atPass, atAisle;

        protected override void OnSetup()
        {
            VenueMotion venue = null;
            foreach (var root in Room.gameObject.scene.GetRootGameObjects())
                if (root.name == "Location art") venue = root.GetComponentInChildren<VenueMotion>();
            if (!venue) return;
            models = DiningModels.Load(Contents);
            if (models == null) return;

            random = new System.Random(unchecked(Visit.seed * 31 + 107));
            rollDistance = .34f + .12f * (float)random.NextDouble();
            nextGlance = .7f + (float)random.NextDouble();
            models.Place("Hot queue", Vector3.zero);
            models.Place("Cold queue", Vector3.zero);
            models.Place("Grill queue", Vector3.zero);
            // Real menu, salad pan and takeaway cartons in RelayHall.fbx. Guests
            // approaching a stop don't necessarily face the food they ordered.
            westMenu = Focus("Hot menu", new Vector3(-1.331f, 1.539f, 8.661f));
            saladPan = Focus("Salad pan", new Vector3(4.229f, 1.314f, 7.821f));
            takeawayStack = Focus("Grill cartons", new Vector3(-7.943f, 1.368f, -25.328f));
            hotOrder = FoodPass(new Vector3(-6.39f, 1.185f, 7.415f), 0f);
            grillOrder = FoodPass(new Vector3(-5.96f, 1.064f, -24.665f), 180f);
            TrayReturn();
            routine = Room.GetComponent<ScenarioRoutine>();
            if (routine)
            {
                BindLunch("Lunch tray");
                BindLunch("Servery lunch tray");
                LoadTray(6);
                LoadTray(11);
            }

            // The other seats already have lunch, a conversation and an open menu.
            var waiting = Person(CastRoster.Nursery + 3);
            if (waiting && waiting.Seated)
            {
                var place = new Vector3(-3.704f, .76f, 3.05f);
                models.Place("Enamel tray", place, 90f, .69f);
                seatLunch = models.Place("Market roll", place + Vector3.up * .02f, 83f);
            }
            foreach (var part in venue.GetComponentsInChildren<MeshRenderer>())
            {
                // The clock includes two long suspension rods. Only its round
                // dial faces the waiting area at the south entrance.
                if (part.name == "Southbound station clock")
                {
                    var box = part.bounds;
                    clock = Focus(part.name, new Vector3(box.center.x, box.min.y + box.extents.x, box.min.z));
                    nextClockCheck = 2.8f + (Visit.seed & 7) * .47f;
                }
                if (part.name == "Ridge express")
                {
                    train = part;
                    carriage = Focus(part.name, part.bounds.center);
                    trainAtPlatform = AtPlatform();
                }
            }
        }

        Transform Focus(string label, Vector3 at)
        {
            var focus = new GameObject(label + " | view").transform;
            focus.SetParent(Contents, false);
            focus.position = at;
            return focus;
        }

        void Control(Transform item, Vector3 size, string prompt, System.Action use)
        {
            var shape = item.gameObject.AddComponent<BoxCollider>();
            shape.isTrigger = true;
            shape.size = size;
            shape.center = Vector3.up * (.5f * size.y);
            ScenarioProp prop = null;
            prop = Interactable(shape, prompt, () =>
            {
                prop.enabled = false;
                shape.enabled = false;
                use();
                IntroDone = true;
            }, 1.65f);
            controls.Add(prop);
            // Prefer the south food pass near arrival. A different serving
            // counter or the tray return demonstrates the same input.
            if (!IntroControl || item.position.z < IntroControl.transform.position.z) IntroControl = prop;
        }

        Transform FoodPass(Vector3 at, float yaw)
        {
            var rail = models.Place("Order rail", at, yaw);
            var front = at + rail.right * .15f + Vector3.up * .016f;
            bool garden = random.Next(2) == 0;
            var meal = models.Place(garden ? "Garden roll" : "Market roll", front, yaw + 4f);
            var waiting = models.Place(garden ? "Market roll" : "Garden roll", front - rail.right * .3f, yaw - 5f);
            var tray = models.Place("Enamel tray", at + rail.right * .531f, yaw, .77f);
            Control(meal, new Vector3(.222f, .105f, .128f), "Pick up roll", () =>
            {
                Cue("dining.paper", meal.position);
                Move(meal, tray.position + Vector3.up * .022f, .58f, .135f, 0f, "dining.plate");
                Move(waiting, front, .64f, 0f, .28f);
            });
            return meal;
        }

        void TrayReturn()
        {
            // West shelf is rotated -90°. Six trays already sit on the left at 32 mm pitch.
            var tray = models.Place("Enamel tray", new Vector3(-8.781f, 1.077f, -6.524f), -90f);
            Control(tray, new Vector3(.497f, .032f, .34f), "Return tray", () =>
            {
                Cue("dining.slide", tray.position);
                Move(tray, new Vector3(-9.132f, 1.263f, -7.141f), .92f, .083f, 0f, "dining.stack");
            });
        }

        void BindLunch(string name)
        {
            var tray = Room.transform.Find(name);
            if (!tray || !tray.Find("Sandwich")) return;
            // Prepare() can reroute either adult to the family counter. Bind to the
            // actual serving surface, never the lead's identity or eventual care mark.
            Vector3 dock, behind;
            if (tray.position.z < -11f)
            {
                dock = new Vector3(-7.94f, .943f, -16.21f);
                behind = new Vector3(-8.02f, .943f, -16.592f);
            }
            else if (tray.position.x < 0f)
            {
                dock = new Vector3(-6.33f, .953f, 5.16f);
                behind = new Vector3(-6.33f, .953f, 5.638f);
            }
            else
            {
                dock = new Vector3(6.72f, 1.185f, 7.407f);
                behind = new Vector3(6.29f, 1.185f, 7.407f);
            }
            var order = new Lunch
            {
                tray = tray, dock = dock,
                sleeve = models.Place("Sandwich sleeve", tray.position),
                fruit = models.Place("Clementine", FruitPosition(tray)),
                nextOrder = models.Place(random.Next(2) == 0 ? "Market roll" : "Garden roll", behind, random.Next(-9, 10))
            };
            if (dock.x > 0f) saladOrder = order.nextOrder;
            orders.Add(order);
        }

        // The 34 cm rectangular plate has a recessed bed 6 mm above its mesh centre.
        // Leave the sandwich and both supporting hands clear of the small fruit.
        static Vector3 FruitPosition(Transform tray) => tray.TransformPoint(.092f, .044f, -.059f);

        void LoadTray(int slot)
        {
            var person = Person(slot);
            if (!person) return;
            var tray = person.Anchor.Find("Cafeteria tray");
            if (tray) carried.Add((tray, models.Place(slot == 6 ? "Garden roll" : "Market roll", tray.position)));
        }

        protected override void OnTick(float delta)
        {
            if (models == null) return;
            for (int i = transfers.Count - 1; i >= 0; --i)
            {
                var motion = transfers[i];
                if (!motion.Apply(Age)) continue;
                transfers.RemoveAt(i);
                if (!Emergency && motion.sound != null) Cue(motion.sound, motion.item.position);
            }

            if (Emergency)
            {
                if (rolling && !settled) RollFruit();
                return;
            }

            foreach (var order in orders)
            {
                if (order.collected || !order.tray) continue;
                bool taken = order.tray == routine.ActiveProp ? routine.HasCollectedProp : routine.PeerHasCollectedProp;
                if (!taken) continue;
                order.collected = true;
                Cue("dining.lift", order.tray.position);
                Move(order.nextOrder, order.dock, .74f, 0f, .45f);
            }
            WatchLunch();
        }

        void LateUpdate()
        {
            if (models == null || !Running) return;
            foreach (var load in carried)
                if (load.tray) load.roll.SetPositionAndRotation(load.tray.TransformPoint(0f, .006f, 0f), load.tray.rotation);
            if (settled) return;
            foreach (var order in orders)
            {
                if (!order.tray || (order == dropped && rolling)) continue;
                order.sleeve.SetPositionAndRotation(order.tray.position, order.tray.rotation);
                order.fruit.position = FruitPosition(order.tray);
                // Wait for the real tray to hit the floor. No second incident timer.
                if (order != dropped || order.tray.position.y > .04f) continue;
                impact = order.fruit.position;
                rollStart = Age;
                rolling = true;
                Cue("dining.rim", impact);
            }
        }

        protected override void OnIncident()
        {
            foreach (var prop in controls)
            {
                prop.enabled = false;
                prop.GetComponent<Collider>().enabled = false;
            }
            if (!routine || !routine.HasCollectedProp) return;
            foreach (var order in orders)
                if (order.tray == routine.ActiveProp) dropped = order;
        }

        void RollFruit()
        {
            float elapsed = Age - rollStart;
            var offset = DiningMotion.Spill(elapsed, rollDistance, impact.y);
            dropped.fruit.SetPositionAndRotation(impact + offset,
                Quaternion.AngleAxis(-offset.x * Mathf.Rad2Deg / .041f, Vector3.forward));
            settled = elapsed >= DiningMotion.RollSeconds;
        }

        // Only idle visitors glance up. The cast system owns posing, conversation and care.
        static bool Free(PulseCastActor guest) =>
            guest && !guest.IsTalking && guest.Activity == VenueActivity.Idle;

        bool AtPlatform() => Mathf.Abs(train.bounds.center.z + 8.935f) < 1.6f;

        // Keep enough margin inside the head rig's 94 degree yaw cutoff
        // for differences in height, face offset and a moving queue.
        static bool InFront(PulseCastActor actor, Transform target)
        {
            if (!target || !actor.Head) return false;
            Vector3 delta = target.position - actor.Head.position;
            delta.y = 0f;
            return Vector3.Dot(actor.Facing, delta.normalized) > .36f;
        }

        // The shared walkers own turns, dwells and speech. Wait until the
        // guest can see the counter, then allow at most one glance per stop.
        void WatchOrder(int slot, Vector3 stop, Transform order, Transform alternative, ref bool waiting)
        {
            var actor = Person(slot);
            if (!actor) return;
            if ((actor.Anchor.position - stop).sqrMagnitude >= .24f * .24f) { waiting = false; return; }
            if (waiting) return;
            bool server = slot == 3;
            if (actor.IsTalking || (actor.Activity != VenueActivity.Idle &&
                !(server && actor.Activity == VenueActivity.Listening)))
            {
                waiting = true;
                return;
            }
            var target = InFront(actor, order) ? order : alternative;
            if (!InFront(actor, target)) return;
            waiting = true;
            // The server already has a scheduled listening gesture at each end.
            if (server) actor.LookAt(target, 1.12f);
            else actor.Act(VenueActivity.Listening, 1.24f, target);
        }

        void WatchLunch()
        {
            WatchOrder(4, new Vector3(-.85f, 0, 5.6f), hotOrder, westMenu, ref atMenu);
            WatchOrder(3, new Vector3(.85f, 0, 6.78f), saladOrder, saladPan, ref atPass);
            WatchOrder(3, new Vector3(.85f, 0, 4.08f), saladPan, null, ref atAisle);
            WatchOrder(10, new Vector3(-6.38f, 0, -23.05f), grillOrder, takeawayStack, ref atGrill);
            if (clock && Age >= nextClockCheck)
            {
                nextClockCheck = Age + 11.6f + ((Visit.seed >> 3) & 7) * .52f;
                var guest = Person(11);
                var friend = Person(9);
                if (Free(guest) && (!friend || !friend.IsTalking) && InFront(guest, clock)
                    && (!Eye || (Eye.transform.position - guest.Head.position).sqrMagnitude > 6f))
                    guest.LookAt(clock, 1.28f);
            }
            if (train)
            {
                carriage.position = train.bounds.center;
                bool present = AtPlatform();
                if (present != trainAtPlatform)
                {
                    trainAtPlatform = present;
                    var guest = Person(CastRoster.Nursery + 2);
                    if (Free(guest)) guest.LookAt(carriage, 1.6f);
                }
            }
            if (Age < nextGlance) return;
            nextGlance = Age + 2.6f + (float)random.NextDouble() * 2.8f;
            var host = Person(CastRoster.FamilyHost);
            var child = Person(CastRoster.FamilyGuest);
            var infant = Person(CastRoster.Nursery);
            if (Free(host) && child) host.LookAt(child.Head, 1.35f);
            if (Free(child) && host) child.LookAt(infant && random.Next(2) == 0 ? infant.Head : host.Head, 1.45f);

            var diner = Person(CastRoster.Nursery + 3);
            var customer = Person(4);
            if (Free(diner) && seatLunch)
            {
                // Keep both resting hands in the lap. A standing-work reach
                // from this seat crosses the table edge as the wrist rises.
                if (random.Next(2) == 0 && customer && customer.Member != diner.Member && InFront(diner, customer.Head))
                    diner.LookAt(customer.Head, 1.3f);
                else diner.LookAt(seatLunch, 1.1f);
            }
            var server = Person(3);
            if (Free(customer) && server && (customer.Anchor.position - server.Anchor.position).sqrMagnitude < 6f
                && InFront(customer, server.Head))
                customer.LookAt(server.Head, 1.25f);
        }

        void Move(Transform item, Vector3 to, float seconds, float lift, float delay, string sound = null)
        {
            transfers.Add(new Transfer(item, to, Age + delay, seconds, lift, sound));
        }

        readonly struct Transfer
        {
            internal readonly Transform item;
            internal readonly string sound;
            readonly Vector3 from, to;
            readonly float start, seconds, lift;

            internal Transfer(Transform item, Vector3 to, float start, float seconds, float lift, string sound)
            {
                this.item = item;
                this.sound = sound;
                this.start = start;
                this.seconds = seconds;
                this.lift = lift;
                from = item.position;
                this.to = to;
            }

            internal bool Apply(float age)
            {
                if (age < start) return false;
                float t = Mathf.Clamp01((age - start) / seconds);
                item.position = DiningMotion.Transfer(from, to, t, lift);
                return t >= 1f;
            }
        }
    }
}
