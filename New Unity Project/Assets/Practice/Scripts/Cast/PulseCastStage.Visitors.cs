using System;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastStage
    {
        static readonly Color[] Wardrobe =
        {
            new Color(.28f,.58f,.51f,.77f), new Color(.74f,.40f,.24f,.81f),
            new Color(.47f,.52f,.67f,.68f), new Color(.74f,.67f,.47f,.72f),
            new Color(.65f,.36f,.41f,.75f), new Color(.30f,.44f,.54f,.81f)
        };

        public PulseCastActor BySlot(int index)
        {
            foreach (var actor in faces)
                if (actor && actor.Slot == index) return actor;
            return null;
        }

        void ApplyClothingVariations()
        {
            var block = new MaterialPropertyBlock();
            var seen = new System.Collections.Generic.HashSet<string>();
            int next = (int)((uint)RosterSeed % (uint)Wardrobe.Length);
            foreach (var person in faces)
            {
                if (!person || seen.Add(person.Member.name)) continue;
                block.Clear();
                block.SetColor("_Jacket", Wardrobe[next++ % Wardrobe.Length]);
                person.CloseView.SetPropertyBlock(block);
                person.FarView.SetPropertyBlock(block);
            }
        }

        void SeatVisitors(CastMember[] plan)
        {
            var seats = VenueSeats.For(room.scenarioId);
            if (seats.Length == 0) return;
            Transform finishes = null;
            foreach (var root in room.gameObject.scene.GetRootGameObjects())
                if (root.name == "Location art") finishes = root.transform.Find("Venue finishes");
            // A failed venue import must never leave people sitting on missing seats.
            if (!finishes || !finishes.gameObject.activeInHierarchy) return;
            var group = new GameObject("Seated guests").transform;
            group.SetParent(room.transform, false);
            var guests = CastRoster.Seated(room.scenarioId, RosterSeed, plan, seats.Length,
                peerAtSecondCounter: room.Visit?.firstCounter ?? true);
            var art = Resources.Load<RoutineProps>("RoutineProps");
            for (int i = 0; i < seats.Length; i++)
            {
                var location = seats[i];
                var foot = location.seat;
                foot.y = 0f;
                var actor = PlaceResting(group, guests[i], CastRoster.Nursery + i + 1, location.activity,
                    foot, location.face);
                if (!actor) continue;
                actor.Sit(location.seat);
                var person = actor.Anchor.gameObject.AddComponent<CrowdBystander>();
                person.Configure("Seated comfortably. They look up and answer clearly.", actor.Member.height);
                person.SetCast(actor);
                actor.gameObject.AddComponent<SeatedVisitor>().Configure(actor, room, i, art);
            }

            var guardian = BySlot(CastRoster.FamilyHost);
            if (plan.Length <= CastRoster.Nursery || !guardian || !guardian.Member.Adult) return;
            var mattress = VenueSeats.PramMattress;
            if ((guardian.Anchor.position - mattress).sqrMagnitude > 2.25f * 2.25f) return;
            Vector3 north = Quaternion.AngleAxis(VenueSeats.PramYaw, Vector3.up) * Vector3.forward;
            // Reimported supine mesh bounds run from −.314 to +.340 m on its long axis.
            // Its lowest back point is about 19 mm above the authored origin.
            var origin = mattress - Vector3.up * .0185f - north * .013f;
            PlaceResting(group, plan[CastRoster.Nursery], CastRoster.Nursery, "Sleeping in the pram", origin, north);
        }

        PulseCastActor PlaceResting(Transform parent, CastMember member, int index, string role,
            Vector3 origin, Vector3 direction)
        {
            var model = Prefab(member.name);
            var mat = Surface(member.name);
            if (!model || !mat || direction.sqrMagnitude < .01f) return null;
            var anchor = new GameObject(role).transform;
            anchor.SetParent(parent, false);
            anchor.position = origin;
            try
            {
                var view = Instantiate(model, anchor, false);
                view.name = member.name + " | animated cast";
                var animator = view.GetComponentInChildren<Animator>(true);
                if (animator) animator.enabled = false;
                var actor = view.AddComponent<PulseCastActor>();
                string fault = actor.Bind(room, null, member, index, null, null, mat, RosterSeed);
                if (fault != null) throw new InvalidOperationException(fault);
                float turn = Vector3.SignedAngle(actor.Facing, direction, Vector3.up);
                anchor.rotation = Quaternion.AngleAxis(turn, Vector3.up) * anchor.rotation;
                faces.Add(actor);
                return actor;
            }
            catch (Exception fault)
            {
                anchor.gameObject.SetActive(false);
                Destroy(anchor.gameObject);
                Debug.LogWarning($"PULSE skipped {member.name} in {role}. {fault.Message}", room);
                return null;
            }
        }
    }
}
