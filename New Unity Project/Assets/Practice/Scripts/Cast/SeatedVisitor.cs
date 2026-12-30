using UnityEngine;

namespace First180.Practice
{
    // Each station owns its small activity and accessory. The crowd director can interrupt it
    // for a glance or conversation without standing the guest up or moving their chair.
    [DefaultExecutionOrder(455)]
    [DisallowMultipleComponent]
    public sealed class SeatedVisitor : MonoBehaviour
    {
        enum Occupation { Rest, Read, Coffee, Meal, Chat }
        [SerializeField] Occupation role;
        PulseCastActor actor;
        PracticeRoom room;
        Transform item;
        float until;
        System.Random random;
        Mesh pages;
        int seatIndex;
        CrowdBystander visitor;
        WitnessResponse response;
        bool checkedOnset;
        float lookDelay;

        internal void Configure(PulseCastActor owner, PracticeRoom scene, int seat, RoutineProps props)
        {
            actor = owner;
            room = scene;
            seatIndex = seat;
            visitor = actor.Anchor.GetComponent<CrowdBystander>();
            if (scene.Visit != null) response = new WitnessResponse(scene.Visit, actor.Slot, actor.Member);
            if (visitor) visitor.Response = response;
            random = new System.Random(unchecked(room.CastStage.RosterSeed * 5 + seat * 8191));
            role = (room.scenarioId, seat) switch
            {
                (-1, 0) or (0, 0) => Occupation.Read,
                (0, 1) => Occupation.Coffee,
                (1, 0) => Occupation.Meal,
                (1, 1) => Occupation.Chat,
                (1, 3) => Occupation.Read,
                _ => Occupation.Rest
            };
            if (!props) { role = Occupation.Rest; return; }
            if (role == Occupation.Rest && scene.scenarioId >= 0) actor.RestHands();
            switch (role)
            {
                case Occupation.Coffee:
                    actor.SettleOnCushion();
                    item = props.Create(0, owner.Anchor, "Porcelain cup", owner.RightHand.position);
                    break;
                case Occupation.Meal:
                    item = props.Create(2, owner.Anchor, "Lunch", owner.RightHand.position);
                    break;
                case Occupation.Read:
                    item = new GameObject(room.scenarioId < 0 ? "Field workbook" :
                        room.scenarioId == 0 ? "Open paperback" : "Lunch menu").transform;
                    item.SetParent(owner.Anchor, false);
                    pages = OpenBook.Create();
                    item.gameObject.AddComponent<MeshFilter>().sharedMesh = pages;
                    var renderer = item.gameObject.AddComponent<MeshRenderer>();
                    renderer.sharedMaterials = new[] { props.linen, props.enamel, props.charcoal };
                    renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    break;
            }
            until = (float)random.NextDouble() * 2f;
        }

        bool Observe(float dt)
        {
            if (!room.EmergencyActive || response == null) return false;
            Transform lead = room.patients[0].transform;
            Vector3 subject = lead.position + Vector3.up * 1.3f;
            var offset = subject - actor.Head.position;
            if (!response.Aware && (lookDelay -= dt) <= 0f)
            {
                bool visible = offset.sqrMagnitude < 81f && Vector3.Dot(actor.Facing, offset.normalized) > .17f &&
                    (!Physics.Linecast(actor.Head.position, subject, out var hit, Physics.DefaultRaycastLayers,
                         QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(lead));
                response.Notice(offset.magnitude, visible, !checkedOnset);
                checkedOnset = true;
                lookDelay = .7f;
            }
            if (response.Tick(dt, offset.sqrMagnitude < 24f) && response.Phase == WitnessPhase.Reacting)
            {
                until = 1.4f;
                actor.Act(item ? VenueActivity.Listening : VenueActivity.Startle, 1.25f, lead);
            }
            if (!response.Attending) return false;
            if (!actor.IsTalking && (lookDelay -= dt) <= 0f)
            {
                actor.LookAt(lead, 2.45f);
                lookDelay = 2.95f;
            }
            return true;
        }

        void Update()
        {
            if (!actor || !room || room.Paused || room.result != null) return;
            until -= Time.deltaTime;
            if (Observe(Time.deltaTime) || until > 0f || actor.IsTalking) return;
            float variation = (float)random.NextDouble();
            until = 4f + 7f * variation;
            if (role == Occupation.Read)
                actor.Act(VenueActivity.Reading, until - .85f);
            else if (role == Occupation.Coffee || role == Occupation.Meal)
                actor.Act(role == Occupation.Coffee ? VenueActivity.Drinking : VenueActivity.Eating, 2.15f + variation);
            else if (role == Occupation.Chat)
            {
                var guest = room.CastStage.BySlot(CastRoster.Nursery + 1);
                if (guest)
                {
                    actor.Act(VenueActivity.Talking, 1.36f + variation, guest.Head);
                    guest.LookAt(actor.Head, 1.15f + variation);
                }
            }
            else
            {
                var focus = room.CastStage.BySlot(seatIndex % 2 == 0 ? 3 : 4);
                if (focus) actor.LookAt(focus.Head, 1.6f + variation);
            }
        }

        void LateUpdate()
        {
            if (!actor || !room || room.Paused || room.result != null) return;
            if (room.scenarioId >= 0 && (item || role == Occupation.Chat))
            {
                VenueActivity task = role switch
                {
                    Occupation.Read => VenueActivity.Reading,
                    Occupation.Coffee => VenueActivity.Drinking,
                    Occupation.Meal => VenueActivity.Eating,
                    _ => VenueActivity.Talking
                };
                if (actor.FitSeatedItem(item, task)) return;
            }
            if (!item) return; // Legacy props and gallery guests keep their existing placement.
            var palm = actor.Bone("GripTarget_R");
            Vector3 front = actor.Facing;
            var hold = palm ? Vector3.Lerp(actor.RightHand.position, palm.position, .7f) : actor.RightHand.position;
            if (role == Occupation.Read)
            {
                var other = Vector3.Lerp(actor.LeftHand.position, actor.Bone("ColdHandTarget").position, .7f);
                var center = (hold + other) * .5f + Vector3.up * .015f;
                item.SetPositionAndRotation(center, Quaternion.LookRotation(front) * Quaternion.Euler(-34f, 0f, 0f));
                return;
            }
            bool drinking = role == Occupation.Coffee;
            float near = 1f - Mathf.InverseLerp(.16f, .38f, Vector3.Distance(hold, actor.Head.position));
            // The cup stays level as the arm rises and tips only at the face.
            var rotation = Quaternion.LookRotation(front) * Quaternion.Euler(drinking ? -near * 18f : 0f, 0f, 0f);
            item.SetPositionAndRotation(hold + Vector3.up * (drinking ? .022f : .008f), rotation);
        }

        void OnDestroy()
        {
            if (pages) Destroy(pages);
        }
    }
}
