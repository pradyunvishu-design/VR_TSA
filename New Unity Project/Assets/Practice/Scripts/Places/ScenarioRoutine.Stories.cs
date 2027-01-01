using UnityEngine;

namespace First180.Practice
{
    public sealed partial class ScenarioRoutine
    {
        // Keep the case leads, service operator, cart and helpers' navigation intact.
        // Only the four established public walking lanes get a different starting beat.
        static readonly int[] ReplayWalkers = { 2, 3, 6, 7 };
        static readonly string[] PassSounds =
        {
            "cafe_ticket_tear", "dining.stack", "parcel.paper_lift", "workshop.bracket_lift", "timber_flex"
        };
        (float speed, float dwell)[] ordinaryPace;

        internal void StageReplayLanes(int liveSide)
        {
            if (navigation == null || WitnessCount < 9 || ordinaryPace != null) return;
            ordinaryPace = new (float, float)[ReplayWalkers.Length];
            // Café arrivals converge, dining runners head back out, the dispatch
            // shift crosses in opposite directions and the hikers wait for a lull.
            int id = room.scenarioId;
            float pace = id switch { 0 => 1.21f, 1 => 1.16f, 2 => 1.1f, 3 => .95f, _ => .86f };
            int outbound = id switch { 0 => 0b0010, 1 => 0b1101, 2 => 0b1001, 3 => 0b0110, _ => 0b0101 };
            if (liveSide != 0) outbound ^= 0b1100;
            for (int i = 0; i < ReplayWalkers.Length; i++)
            {
                Witness w = witnesses[ReplayWalkers[i]];
                ordinaryPace[i] = (w.speed, w.dwell);
                if (w.stationed || w.trolley || w.face && w.face.Seated) continue;
                bool towardsFirst = (outbound & (1 << i)) != 0;
                float offset = .12f + ((room.Visit.crowdSeed >> (i * 4)) & 15) * .017f;
                Vector3 start = Vector3.Lerp(w.first, w.second, towardsFirst ? 1 - offset : offset);
                Vector3 end = towardsFirst ? w.first : w.second;
                if (navigation.Standing(start) && navigation.Straight(start, end) && ClearOfPeople(w, start, .86f))
                {
                    w.walker.Actor.position = start;
                    w.turn = towardsFirst;
                    w.walker.Face(end - start, 1f);
                }
                w.speed = Mathf.Min(w.speed * pace, w.carried ? 1.12f : 1.36f);
                w.dwell *= id < 2 ? .58f : id == 4 ? 1.22f : .81f;
                w.remaining = id == 4 ? .8f + .38f * i : ((i + liveSide) % 3) * .42f;
            }
        }

        internal void EndReplayLanes()
        {
            if (ordinaryPace == null) return;
            for (int i = 0; i < ReplayWalkers.Length; i++)
            {
                Witness w = witnesses[ReplayWalkers[i]];
                (w.speed, w.dwell) = ordinaryPace[i];
            }
            ordinaryPace = null;
        }

        internal void PassReplayGroup(int section)
        {
            if (ordinaryPace == null || forCare || !viewer || room.EmergencyActive) return;
            int id = room.scenarioId;
            // The guest at the overlook checks their map, the café guest sips,
            // and the remaining staff inspect the object they already hold.
            if (section == 0)
            {
                var guest = witnesses[8];
                if (Available(guest) && guest.carried)
                {
                    var action = id == 0 ? VenueActivity.Drinking : id == 4 ? VenueActivity.Reading : VenueActivity.Listening;
                    guest.face.Act(action, 2.3f, id == 0 ? null : guest.carried);
                    guest.nextAction = sceneTime + 3f;
                }
                // Nearby companions check in with one another, independent of diagnosis.
                var host = witnesses[4];
                var other = witnesses[5];
                if (Available(host) && Available(other))
                {
                    host.face.Act(VenueActivity.Listening, 2.1f, other.face.Head);
                    other.face.Act(VenueActivity.Talking, 1.9f, host.face.Head);
                    host.nextAction = other.nextAction = sceneTime + 2.25f;
                }
                return;
            }

            var runner = witnesses[3];
            if (!Available(runner) || !runner.carried) return;
            var source = runner.carried.position;
            if ((source - viewer.position).sqrMagnitude > 100f) return;
            runner.face.LookAt(runner.carried, 1.2f);
            runner.nextAction = sceneTime + 1.45f;
            room.EmitLocalCue(PassSounds[id], source);

            bool Available(Witness w) => w.face && !w.face.Seated && !w.face.IsTalking &&
                !w.noticed && w.stage == ContactState.Normal && w.response.Duty == WitnessDuty.None;
        }
    }
}
