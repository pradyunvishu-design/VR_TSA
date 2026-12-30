using UnityEngine;

namespace First180.Practice
{
    // A stocked, movable case supplements both existing fixed stations. Its contents never vary
    // with the diagnosis. A prescribed device belongs to its patient, not to the general case.
    public sealed class ResponseKit : MonoBehaviour
    {
        static readonly (string id, string label)[] Stock =
        {
            ("safety", "Protective gloves"), ("pressure", "Pressure dressing"),
            ("tourniquet", "Tourniquet trainer"), ("call", "Simulation phone"),
            ("protect", "Dry gauze"), ("monitor", "Observation card")
        };
        readonly KitMechanism motion = new KitMechanism();
        readonly TreatmentTool[] items = new TreatmentTool[6];
        PracticeRoom room;
        FieldInstrument art;
        CaseAccessTray tray;
        BoxCollider handle;
        ScenarioProp control;
        float clock;
        bool shown;
        Vector3 berth;
        Quaternion berthRotation;
        public Transform Handle => art ? art.LidGrip : null;
        public bool Open => motion.CanTake;
        public bool InTransit => motion.State == KitMechanism.Mode.Transit;
        public bool Assigned { get; private set; }
        public bool Delivered { get; private set; }
        public bool CanSend => !Assigned && !Delivered && motion.CanLift;
        public bool Available => room && !room.Suspended && !InTransit;
        public int Hand => motion.Hand;
        public float Opening => motion.Fraction;
        public TreatmentTool Item(int index) => index >= 0 && index < items.Length ? items[index] : null;

        bool EquipmentOut
        {
            get
            {
                foreach (var item in items) if (item && !item.Fitted && item.Held) return true;
                return false;
            }
        }

        public static ResponseKit Install(PracticeRoom room, Transform parent, Vector3 local, float yaw)
        {
            if (!room || !parent) return null;
            var mount = new GameObject("Portable response case").transform;
            mount.SetParent(parent, false);
            mount.SetLocalPositionAndRotation(local, Quaternion.Euler(0f, yaw, 0f));
            var art = FieldInstrument.Create("kit", mount);
            if (!art || !art.LidGrip || !art.LidPivot || !art.Slot(5))
            {
                Destroy(mount.gameObject);
                return null;
            }
            var kit = mount.gameObject.AddComponent<ResponseKit>();
            kit.room = room;
            kit.art = art;
            kit.berth = mount.position;
            kit.berthRotation = mount.rotation;
            for (int i = 0; i < Stock.Length; ++i)
            {
                var slot = art.Slot(i);
                var piece = new GameObject(Stock[i].label);
                piece.transform.SetParent(slot, false);
                var box = piece.AddComponent<BoxCollider>();
                box.center = Vector3.down * .047f;
                box.size = new Vector3(.168f, .078f, .17f);
                box.isTrigger = true;
                var item = piece.AddComponent<TreatmentTool>();
                item.actionId = Stock[i].id;
                item.holdSeconds = Stock[i].id == "pressure" ? 4 : 2;
                item.Prepare();
                if (!item.Art)
                {
                    // Never expose an invisible pickup. The original cart stays available.
                    mount.gameObject.SetActive(false);
                    Destroy(mount.gameObject);
                    return null;
                }
                item.SetAccessible(false);
                piece.SetActive(false);
                kit.items[i] = item;
            }
            kit.tray = CaseAccessTray.TryFit(room, parent, art);
            // A shallow grip over the lid also accepts a trigger or desktop selection.
            kit.handle = art.LidGrip.gameObject.AddComponent<BoxCollider>();
            kit.handle.isTrigger = true;
            kit.handle.center = new Vector3(0, -.025f, .075f);
            kit.handle.size = new Vector3(.43f, .099f, .208f);
            kit.control = art.LidGrip.gameObject.AddComponent<ScenarioProp>();
            kit.control.Bind("Open response case", kit.Toggle, 1.95f,
                () => kit && kit.Available && kit.motion.Seated && !kit.EquipmentOut, () => kit.clock);
            return kit;
        }

        public void Toggle()
        {
            if (!Available || !motion.Toggle(EquipmentOut)) return;
            StartLift();
        }

        void StartLift()
        {
            handle.enabled = false;
            SetContents();
            room.EmitLocalCue("kit.latch", art.LidGrip.position);
        }

        float Angle(Vector3 point)
        {
            Vector3 delta = transform.InverseTransformDirection(point - art.LidPivot.position);
            return Mathf.Atan2(delta.y, -delta.z) * Mathf.Rad2Deg;
        }

        public bool Manipulate(int hand, Vector3 point, bool grip, bool pressed)
        {
            if (!Available) return false;
            if (motion.Hand != hand)
            {
                if (!grip || !pressed || (point - art.LidGrip.position).sqrMagnitude > .14f * .14f ||
                    !motion.Grab(hand, Angle(point), EquipmentOut)) return false;
                StartLift();
            }
            if (!grip) motion.Release(hand);
            else if ((point - art.LidGrip.position).sqrMagnitude > .26f * .26f) motion.Release(hand, true);
            else if (motion.Pull(hand, Angle(point))) PositionLid();
            return true;
        }

        public void Interrupt(int hand) => motion.Release(hand, true);

        void PositionLid()
        {
            art.SetOpen(motion.Fraction);
            tray?.Follow(motion.Fraction, Delivered);
        }

        void SetContents()
        {
            bool visible = motion.Fraction > .015f;
            foreach (var item in items)
            {
                if (!item || item.Fitted) continue;
                if (shown != visible && !item.Held) item.gameObject.SetActive(visible);
                item.SetAccessible(motion.CanTake);
            }
            shown = visible;
        }

        void Update()
        {
            if (!room) return;
            if (room.Suspended)
            {
                if (motion.Hand >= 0) motion.Release(motion.Hand, true);
                return;
            }
            clock += Time.deltaTime;
            if (motion.Seated || InTransit) return;
            bool settled = motion.Advance(Time.deltaTime);
            PositionLid();
            if (settled || shown != (motion.Fraction > .015f)) SetContents();
            if (!settled) return;
            control.Prompt = Open ? "Close response case" : "Open response case";
            handle.enabled = true;
            room.EmitLocalCue(Open ? "kit.open" : "kit.close", art.LidGrip.position);
        }

        public bool Request(CrowdBystander helper)
        {
            if (!Available || !CanSend || !room.EmergencyActive || !room.Routine || !helper) return false;
            Assigned = room.Routine.RequestKit(helper, transform, Claim, Drop);
            return Assigned;
        }

        bool Claim()
        {
            // The player may have opened it while the helper was walking.
            if (!Assigned || !Available || !motion.Lift()) return false;
            handle.enabled = false;
            room.EmitLocalCue("kit.lift", transform.position);
            return true;
        }

        bool Drop(Vector3 at, DeliveryPoint plan, bool arrived)
        {
            Assigned = false;
            if (!motion.SetDown()) return false;
            handle.enabled = true;
            Vector3 forward = new Vector3(plan.Spot.x, at.y, plan.Spot.z) - at;
            forward.y = 0;
            // Local -Z is the handle. On delivery the handle faces the care area.
            var facing = forward.sqrMagnitude < .001f ? berthRotation : Quaternion.LookRotation(-forward);
            if (arrived && TryLanding(at, facing, plan, out var ground))
            {
                Delivered = true;
                transform.SetPositionAndRotation(ground, facing);
                room.EmitLocalCue("kit.arrive", ground);
            }
            else
            {
                // A cancelled route or obstructed floor always restores the original station.
                transform.SetPositionAndRotation(berth, berthRotation);
                if (arrived) room.EmitLocalCue("kit.return", berth);
            }
            return Delivered;
        }

        bool TryLanding(Vector3 here, Quaternion facing, DeliveryPoint plan, out Vector3 ground)
        {
            const int mask = Physics.DefaultRaycastLayers;
            var half = new Vector3(.35f, .29f, .34f);
            for (int i = 0; i <= 16; ++i)
            {
                float angle = i * 2.399963f;
                float radius = i == 0 ? 0 : i <= 8 ? .42f : .78f;
                Vector3 offset = new Vector3(Mathf.Cos(angle), 0, Mathf.Sin(angle)) * radius;
                Vector3 probe = here + offset;
                if (!plan.KeepsSpace(new GroundPoint(probe.x,probe.z))) continue;
                if (!Physics.Raycast(probe + Vector3.up * .55f, Vector3.down, out var hit, 1f, mask,
                        QueryTriggerInteraction.Ignore) || hit.normal.y < .96f || Mathf.Abs(hit.point.y) > .28f) continue;
                Vector3 centre = hit.point + Vector3.up * .31f + facing * Vector3.forward * .09f;
                if (Physics.CheckBox(centre, half, facing, mask, QueryTriggerInteraction.Ignore)) continue;
                if (!Supported(hit.point, facing, mask) || !RoomForCase(hit.point)) continue;
                ground = hit.point + Vector3.up * .003f;
                return true;
            }
            ground = default;
            return false;
        }

        static bool Supported(Vector3 floor, Quaternion yaw, int mask)
        {
            for (int i = 0; i < 4; ++i)
            {
                var corner = yaw * new Vector3((i & 1) == 0 ? -.306f : .306f, .085f, i < 2 ? -.184f : .184f);
                if (!Physics.Raycast(floor + corner, Vector3.down, out var edge, .12f, mask, QueryTriggerInteraction.Ignore) ||
                    Mathf.Abs(edge.point.y - floor.y) > .025f) return false;
            }
            return true;
        }

        bool RoomForCase(Vector3 floor)
        {
            bool Clear(Vector3 feet) => Vector3.ProjectOnPlane(feet - floor, Vector3.up).sqrMagnitude > .74f * .74f;
            var eye = Camera.main;
            if (eye && !Clear(eye.transform.position)) return false;
            foreach (var patient in room.patients) if (patient && !Clear(patient.transform.position)) return false;
            for (int i = 0; i < room.Routine.WitnessCount; i++)
            {
                Transform person = room.Routine.GetWitnessTransform(i);
                if (person && !Clear(person.position)) return false;
            }
            return true;
        }
    }
}
