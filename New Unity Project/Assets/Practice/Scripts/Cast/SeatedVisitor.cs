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

        internal void Configure(PulseCastActor owner, PracticeRoom scene, int seat, RoutineProps props)
        {
            actor = owner;
            room = scene;
            seatIndex = seat;
            random = new System.Random(unchecked(room.CastStage.RosterSeed * 5 + seat * 8191));
            role = (room.scenarioId, seat) switch
            {
                (0, 0) => Occupation.Read,
                (0, 1) => Occupation.Coffee,
                (1, 0) => Occupation.Meal,
                (1, 1) => Occupation.Chat,
                (1, 3) => Occupation.Read,
                _ => Occupation.Rest
            };
            if (!props) { role = Occupation.Rest; return; }
            switch (role)
            {
                case Occupation.Coffee:
                    item = props.Create(0, owner.Anchor, "Porcelain cup", owner.RightHand.position);
                    break;
                case Occupation.Meal:
                    item = props.Create(2, owner.Anchor, "Lunch", owner.RightHand.position);
                    break;
                case Occupation.Read:
                    item = new GameObject(room.scenarioId == 0 ? "Open paperback" : "Lunch menu").transform;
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

        void Update()
        {
            if (!actor || !room || room.Paused || room.result != null) return;
            until -= Time.deltaTime;
            if (until > 0f || actor.IsTalking) return;
            if (room.EmergencyActive && (room.patients[0].transform.position - actor.Anchor.position).sqrMagnitude < 81f)
            {
                until = 3.2f;
                return;
            }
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
            if (!item || !actor || room.Paused || room.result != null) return;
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
