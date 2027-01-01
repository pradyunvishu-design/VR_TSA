using UnityEngine;

namespace First180.Practice
{
    public sealed partial class CafeActivity : ScenarioLayer
    {
        static readonly Vector3 FirstGroup = new Vector3(-6.291f, 1.411f, 5.809f);
        static readonly Vector3 SecondGroup = new Vector3(-5.909f, 1.411f, 5.809f);
        static readonly Quaternion ReaderAngle = Quaternion.Euler(57f, 0, 0);
        static readonly Vector3 KeyRest = new Vector3(-7.67f, 1.218f, 5.264f) +
            ReaderAngle * new Vector3(0, -.057f, -.038f);
        static readonly Vector3 Slot = new Vector3(-7.42f, 1.302f, 5.27f);

        ScenarioRoutine routine;
        PulseCastActor barista, customer;
        Transform machine, stream, crema, secondCrema, cup, pool, drops;
        Vector3 nozzle = FirstGroup;
        MeshRenderer cupSurface;
        Vector3 leadPickup, peerPickup;
        bool leadLifted, peerLifted, acknowledged;
        float pourAt = float.PositiveInfinity;
        float impactAt = float.PositiveInfinity;
        float spillYaw;
        bool pumpStarted, sawTicket, settled;
        int shots;
        readonly PulseCastActor[] observers = new PulseCastActor[6];
        readonly float[] noticeAt = new float[6];

        Transform key, paper;
        ScenarioProp order, tear;
        BoxCollider keyFace, slipFace;
        float printAt = float.PositiveInfinity, tearAt = float.PositiveInfinity;
        bool fed, filed;
        internal ScenarioProp IntroControl => fed ? tear : order;
        internal bool IntroDone => tearAt < float.PositiveInfinity;

        protected override void OnSetup()
        {
            var art = CafeServiceArt.Mount(Contents);
            if (art == null) return;

            var random = new System.Random(Visit.seed ^ 0x534243);
            // Slot 11 drinks on the shared witness schedule. Preserve the two
            // historical draws so the spill and delayed glances stay identical.
            random.NextDouble();
            random.NextDouble();
            spillYaw = (float)random.NextDouble() * 72f - 36f;
            for (int i = 0; i < observers.Length; i++)
            {
                // The two counter/window witnesses and the four seated guests.
                observers[i] = Person(i < 2 ? CastRoster.FirstWitness + i : CastRoster.Nursery + i - 1);
                noticeAt[i] = .35f + (float)random.NextDouble() * 1.7f;
            }

            InstallRegister(art);
            barista = Person(CastRoster.FirstWitness);
            machine = new GameObject("Espresso controls").transform;
            machine.SetParent(Contents, false);
            stream = art.Pivot("Extraction", nozzle);
            stream.gameObject.SetActive(false);
            crema = art.Pivot("Crema", nozzle + Vector3.down * .138f);
            secondCrema = Instantiate(crema, Contents, false);
            secondCrema.position = SecondGroup + Vector3.down * .138f;
            pool = art.Pivot("Coffee splash", Vector3.zero);
            drops = art.Pivot("Scattered drops", Vector3.zero);
            pool.gameObject.SetActive(false);
            drops.gameObject.SetActive(false);
            BindPickups(art);
            PrepareCustomers();
        }

        void BindPickups(CafeServiceArt art)
        {
            var ring = art.Pivot("Cup print", Vector3.zero);
            ring.gameObject.SetActive(false);
            routine = Room.GetComponent<ScenarioRoutine>();
            if (!routine || !routine.ActiveProp) return;
            cup = routine.ActiveProp;
            cupSurface = cup.GetComponentInChildren<MeshRenderer>();
            var bar = Room.transform.Find("Coffee for pickup");
            var table = Room.transform.Find("Window-table coffee");
            var peer = cup == bar ? table : bar;
            leadPickup = cup.position;
            peerPickup = peer ? peer.position : Vector3.zero;

            // Either errand can be redirected to the reading room. Use the actual starting surfaces.
            if (bar && bar.position.z > 0f)
                customer = Person(bar == cup ? 0 : CastRoster.OtherErrand(Visit.scenario));
            if (peer) PlaceRing(Instantiate(ring, Contents, false), peerPickup);
            PlaceRing(ring, leadPickup);
        }

        static void PlaceRing(Transform ring, Vector3 pickup)
        {
            if (pickup.z < -11f) pickup.y = .944f;
            else if (pickup.x > 0f) pickup.y = .761f;
            else
            {
                pickup.y = 1.151f;
                pickup.z += .025f; // inside the rounded front lip
            }
            ring.position = pickup;
            ring.gameObject.SetActive(true);
        }

        void InstallRegister(CafeServiceArt art)
        {
            key = art.Pivot("Order key", KeyRest);
            key.rotation = ReaderAngle;
            keyFace = key.gameObject.AddComponent<BoxCollider>();
            keyFace.size = new Vector3(.115f, .073f, .018f);
            keyFace.isTrigger = true;
            order = Interactable(keyFace, "Print coffee ticket", Print, 1.65f);

            paper = art.Pivot("Order ticket", Slot);
            slipFace = paper.gameObject.AddComponent<BoxCollider>();
            slipFace.center = Vector3.up * .059f;
            slipFace.size = new Vector3(.096f, .118f, .004f);
            slipFace.isTrigger = true;
            tear = Interactable(slipFace, "Tear off ticket", Take, 1.65f);
            slipFace.enabled = tear.enabled = false;
            paper.gameObject.SetActive(false);
        }

        void Print()
        {
            if (Emergency || !order.enabled) return;
            keyFace.enabled = order.enabled = false;
            printAt = Age;
            Cue("cafe_ticket_press", KeyRest);
        }

        void Take()
        {
            if (Emergency || !tear.enabled) return;
            slipFace.enabled = tear.enabled = false;
            tearAt = Age;
            Cue("cafe_ticket_tear", Slot);
        }

        void Register()
        {
            if (!fed && Age >= printAt)
            {
                float t = Age - printAt;
                float press = Mathf.SmoothStep(0, 1, t / .075f) - Mathf.SmoothStep(0, 1, (t - .09f) / .14f);
                key.position = KeyRest + ReaderAngle * Vector3.forward * (.006f * press);
                if (t < .12f) return;
                if (!paper.gameObject.activeSelf) paper.gameObject.SetActive(true);
                // Feed the strip out of the casing at full scale, with two short roller advances.
                float feed = .53f * Mathf.SmoothStep(0, 1, (t - .12f) / .25f) +
                             .47f * Mathf.SmoothStep(0, 1, (t - .42f) / .25f);
                paper.position = Slot + Vector3.down * (.118f * (1f - feed));
                if (t >= .67f)
                {
                    fed = true;
                    slipFace.enabled = tear.enabled = !Emergency;
                }
            }
            if (filed || Age < tearAt) return;
            float travel = Mathf.Clamp01((Age - tearAt) / .61f);
            float ease = Mathf.SmoothStep(0, 1, travel);
            var landing = new Vector3(-7.195f, 1.152f, 5.171f);
            paper.position = Vector3.Lerp(Slot, landing, ease) + Vector3.up * (.11f * Mathf.Sin(Mathf.PI * travel));
            paper.rotation = Quaternion.Euler(90f * ease, -14f * ease, 0f);
            filed = travel >= 1f;
        }

        protected override void OnTick(float delta)
        {
            if (!key) return;
            Register();
            if (Emergency)
            {
                AfterDrop();
                return;
            }
            if (routine)
            {
                Lift(routine.HasCollectedProp, leadPickup, ref leadLifted);
                Lift(routine.PeerHasCollectedProp, peerPickup, ref peerLifted);
            }
            bool busy = false, hold = false;
            WatchCounter(ref busy, ref hold);
            Service(busy, hold);
        }

        partial void PrepareCustomers();
        partial void WatchCounter(ref bool busy, ref bool hold);
        partial void ReleaseCustomers();

        void Lift(bool collected, Vector3 origin, ref bool heard)
        {
            if (!collected || heard || origin == Vector3.zero) return;
            heard = true;
            Cue("cafe_cup_lift", origin);
        }

        static bool Free(PulseCastActor actor) =>
            actor && !actor.IsTalking && actor.Activity == VenueActivity.Idle;

        void Service(bool busy, bool hold)
        {
            if (!barista) return;
            // A glance and nod on approach leave both arms to the shared pickup animation.
            if (!busy && !acknowledged && customer && customer.Anchor.position.z > 4f &&
                customer.Anchor.position.x < -5.1f && Free(customer) && Free(barista))
            {
                acknowledged = true;
                customer.Act(VenueActivity.Listening, .72f, barista.Head);
                barista.LookAt(customer.Head, .55f);
            }

            // On the return trip the worker can see a new ticket at the till.
            float x = barista.Anchor.position.x;
            if (!busy && fed && !sawTicket && x < -6.88f && barista.Facing.x < 0 && Free(barista))
            {
                sawTicket = true;
                barista.Act(VenueActivity.Listening, .65f, paper);
            }
            if (shots == 2 || (shots == 1 && !fed)) return;
            // Yield before starting, but let a running pump finish its shot.
            if ((hold || busy || barista.IsTalking) && !pumpStarted)
            {
                pourAt = float.PositiveInfinity;
                return;
            }
            if (float.IsPositiveInfinity(pourAt))
            {
                // Reach on the outward pass, when the machine is on the worker's right.
                float along = x - nozzle.x;
                if (along < -.42f || along > .2f || barista.Facing.x <= 0 || !Free(barista)) return;
                machine.position = new Vector3(nozzle.x, 1.57f, 5.946f);
                barista.Act(VenueActivity.Working, .74f, machine);
                pourAt = Age + .32f;
            }
            if (Age < pourAt) return;
            if (!pumpStarted)
            {
                pumpStarted = true;
                Cue("cafe_espresso_pull", nozzle);
                stream.gameObject.SetActive(true);
            }
            float t = Age - pourAt;
            float fill = Mathf.SmoothStep(0, 1, t / 3.7f);
            float depth = Mathf.Lerp(.138f, .09f, fill);
            crema.position = nozzle + Vector3.down * depth;
            float width = Mathf.Lerp(.98f, 1.24f, fill);
            crema.localScale = new Vector3(width, 1, width);
            float flow = Mathf.Clamp01(t / .16f);
            float tail = Mathf.Clamp01((t - 3.55f) / .15f);
            stream.position = nozzle + Vector3.down * (tail * depth);
            stream.localScale = new Vector3(1, Mathf.Max(.0001f, (flow - tail) * depth), 1);
            if (t >= 3.7f)
            {
                stream.gameObject.SetActive(false);
                shots++;
                pourAt = float.PositiveInfinity;
                pumpStarted = false;
                nozzle = SecondGroup;
                crema = secondCrema;
            }
        }

        protected override void OnIncident()
        {
            if (!key) return;
            ReleaseCustomers();
            keyFace.enabled = order.enabled = false;
            slipFace.enabled = tear.enabled = false;
            stream.gameObject.SetActive(false);
        }

        void AfterDrop()
        {
            // The shared routine alone releases and positions the mugs. Wait for floor contact,
            // even if a rehearsal skipped pickup or the frame straddled the interruption.
            if (!cupSurface || !routine || !routine.HasCollectedProp || settled) return;
            if (float.IsPositiveInfinity(impactAt))
            {
                if (cupSurface.bounds.min.y > .006f) return;
                impactAt = Age;
                var ground = cup.position;
                ground.y = .003f;
                var direction = Quaternion.Euler(0, spillYaw, 0);
                pool.SetPositionAndRotation(ground, direction);
                drops.SetPositionAndRotation(ground, direction);
                pool.gameObject.SetActive(true);
                drops.gameObject.SetActive(true);
                Cue("cafe_coffee_splash", ground);
            }
            float t = Age - impactAt;
            float radius = Mathf.SmoothStep(.18f, 1, t / .83f);
            pool.localScale = new Vector3(radius, 1, radius);
            float scatter = Mathf.SmoothStep(.15f, 1, t / .28f);
            drops.localScale = new Vector3(scatter, 1, scatter);
            drops.position = pool.position + Vector3.up * (.036f * Mathf.Sin(Mathf.PI * Mathf.Clamp01(t / .28f)));

            for (int i = 0; i < observers.Length; i++)
            {
                if (t < noticeAt[i]) continue;
                noticeAt[i] = float.PositiveInfinity;
                var observer = observers[i];
                if (Free(observer) && (observer.Anchor.position - pool.position).sqrMagnitude < 49f)
                    observer.LookAt(pool, 2.15f);
            }
            settled = t >= 2.1f;
        }
    }
}
