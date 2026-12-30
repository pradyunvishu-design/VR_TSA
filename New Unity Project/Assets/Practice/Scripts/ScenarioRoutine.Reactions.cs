using System;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class ScenarioRoutine
    {
        VenueNavigation navigation;
        internal WalkSurface Walkable => navigation?.Surface;
        PulseCastActor patientFace, peerFace;
        Transform focalPoint;
        WitnessResponse secondResponse;
        float sceneTime, nextGlance, partnerPause;
        bool firstSip, secondSip;
        public event Action<CrowdBystander> WitnessReacted;
        public event Action<CrowdBystander, WitnessDuty, bool> DutyFinished;
        public WitnessResponse PeerResponse => secondResponse;
        public bool IsDelivering => runner != null;

        internal void ConnectCast()
        {
            if (navigation != null || lead == null || peer == null) return;
            Physics.SyncTransforms();
            navigation = new VenueNavigation(room);
            if (room.scenarioId == 3) BindWorkshop();
            int partner = CastRoster.OtherErrand(room.scenarioId);
            if (room.CastStage)
            {
                patientFace = room.CastStage.BySlot(0);
                peerFace = room.CastStage.BySlot(partner);
            }
            focalPoint = patientFace ? patientFace.Head : Lead;
            lead.walker.FitBody(room.Visit.cast[0].height);
            peer.walker.FitBody(room.Visit.cast[partner].height);
            secondResponse = new WitnessResponse(room.Visit, partner);
            for (int i = 0; i < witnesses.Length; ++i)
            {
                var person = witnesses[i];
                int slot = person.slot = CastRoster.FirstWitness + i;
                person.role = person.walker.Actor.GetComponent<CrowdBystander>();
                person.face = room.CastStage ? room.CastStage.BySlot(slot) : null;
                person.walker.FitBody(room.Visit.cast[slot].height);
                person.response = new WitnessResponse(room.Visit, slot);
                person.role.Response = person.response;
                person.decisionDelay = Between(.12f, .47f);
                person.nextAction = Between(.25f, 2.7f);
                person.lastStep = person.walker.Distance;
                person.stationed = (person.first - person.second).sqrMagnitude < .04f;
                if (person.chatting) person.gesturePhase = slot == CastRoster.FamilyHost ? 0f : Mathf.PI;
            }
        }

        void NoticeIncident()
        {
            if (navigation == null) ConnectCast();
            LookForIncident(peer.walker, secondResponse, true, false);
            foreach (var person in witnesses)
            {
                // The local emergency stop is perceptible to the machine operator even when
                // their view is blocked. They cannot then claim to have seen an injury.
                bool machinery = (room.scenarioId == 2 || room.scenarioId == 3) && person.slot == 3;
                LookForIncident(person.walker, person.response, true, machinery);
                if (person.trolley)
                {
                    // Apply the brake before this frame's remaining grip and pose passes.
                    person.noticed = true;
                    ReserveTrolley(navigation.Surface, person.walker.Position, person.trolley);
                }
            }
        }

        static void ReserveTrolley(WalkSurface floor, Vector3 worker, Transform trolley)
        {
            // Helpers can plan around the stopped dispatcher, including when carrying
            // the kit. The 50 x 60 cm platform extends forward from the handle.
            var platform = trolley.TransformPoint(new Vector3(0f, 0f, .25f));
            var across = trolley.right;
            floor.AddObstacle(worker.x, worker.z, .56f, .56f);
            floor.AddObstacle(platform.x, platform.z, .35f, .40f, across.x, across.z);
        }

        void LookForIncident(RoutineWalker walker, WitnessResponse reaction, bool onset, bool machinery)
        {
            if (reaction.Aware) return;
            Vector3 to = Lead.position - walker.Position;
            float distance = to.magnitude;
            bool visible = distance < 9f && Vector3.Dot(walker.Facing, to) > .17f * distance;
            if (visible)
            {
                var eye = walker.Position + Vector3.up * (walker.Height * .9f);
                var target = Lead.position + Vector3.up * (lead.walker.Height * .75f);
                visible = !Physics.Linecast(eye, target, out var hit, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(Lead);
            }
            reaction.Notice(distance, visible, onset, machinery);
        }

        void ErrandGestures()
        {
            // A patron samples what they picked up at a pause, never while walking with a tray.
            if (room.scenarioId != 0 && room.scenarioId != 1) return;
            if (!firstSip && lead.Ready && patientFace)
            {
                patientFace.Act(room.scenarioId == 0 ? VenueActivity.Drinking : VenueActivity.Eating,
                    ActivityCadence.TasteDuration(room.Visit.crowdSeed, patientFace.Member.name));
                firstSip = true;
            }
            if (!secondSip && peer.Ready && peerFace)
            {
                peerFace.Act(room.scenarioId == 0 ? VenueActivity.Drinking : VenueActivity.Eating,
                    ActivityCadence.TasteDuration(room.Visit.crowdSeed, peerFace.Member.name));
                secondSip = true;
            }
        }

        void ObservePeer(float dt)
        {
            if (secondResponse == null) return;
            float distance = (peer.walker.Position - lead.walker.Position).sqrMagnitude;
            if (!secondResponse.Aware && (partnerPause -= dt) <= 0f)
            {
                LookForIncident(peer.walker, secondResponse, false, false);
                partnerPause = .47f;
            }
            bool changed = secondResponse.Tick(dt, distance < 25f);
            if (!secondResponse.Attending) return;
            if (peerFace && changed) peerFace.Act(VenueActivity.Listening, 2.7f, focalPoint);
            // Clinical targets stay aligned to their authored markers. Rotate the head,
            // not the entire rig and its inspection anchors.
            if (peerFace && (nextGlance -= dt) <= 0f)
            {
                peerFace.LookAt(focalPoint, 1.65f);
                nextGlance = 2.45f;
            }
        }

        void Observe(Witness w, float dt)
        {
            var response = w.response;
            if (response == null) return;
            if (forCare && !response.Aware && (w.decisionDelay -= dt) <= 0f)
            {
                LookForIncident(w.walker, response, false, false);
                w.decisionDelay = .38f + .019f * w.slot;
            }
            bool near = (w.walker.Position - Lead.position).sqrMagnitude < 4.8f * 4.8f;
            var oldDuty = response.Duty;
            bool changed = response.Tick(dt, near);
            // Movement and both grip passes use this flag. Keep the cart parked
            // while the operator orients and after their reaction subsides.
            w.noticed = response.Attending || (forCare && w.trolley);
            if (oldDuty != WitnessDuty.None && response.Duty == WitnessDuty.None)
                DutyFinished?.Invoke(w.role, oldDuty, true);
            if (changed && response.Phase == WitnessPhase.Reacting)
            {
                w.nextAction = sceneTime + 1.2f;
                if (w.face)
                {
                    VenueActivity reaction = response.Response switch
                    {
                        WitnessReaction.Startle when !w.carried => VenueActivity.Startle,
                        WitnessReaction.MakeRoom when !w.carried => VenueActivity.MakeSpace,
                        WitnessReaction.AskAround when !w.carried => VenueActivity.Talking,
                        _ => VenueActivity.Listening
                    };
                    w.face.Act(reaction, 1.15f, response.Localized ? focalPoint : null);
                }
                if (response.Localized && !w.trolley && !w.stationed && (near || response.Response == WitnessReaction.MakeRoom))
                    YieldRoom(w, Lead.position, .7f);
                WitnessReacted?.Invoke(w.role);
            }
            if (!w.face || w.stage != ContactState.Normal || w.face.IsTalking ||
                sceneTime < w.nextAction || response.Duty != WitnessDuty.None) return;
            if (response.Attending)
            {
                Transform look = response.Localized && !w.atPost ? focalPoint : viewer;
                if (response.Response == WitnessReaction.StayWithFamily &&
                    (w.slot == CastRoster.FamilyHost || w.slot == CastRoster.FamilyGuest))
                {
                    var family = witnesses[(w.slot == CastRoster.FamilyHost ?
                        CastRoster.FamilyGuest : CastRoster.FamilyHost) - CastRoster.FirstWitness];
                    if (family.face && crowd.Next(2) == 0) look = family.face.Head;
                }
                else if (viewer && (viewer.position - w.walker.Position).sqrMagnitude < 12f && crowd.Next(3) == 0)
                    look = viewer;
                w.face.LookAt(look, Between(1.15f, 2.9f));
                w.nextAction = sceneTime + Between(2.1f, 4f);
                return;
            }
            if (w.chatting)
            {
                var friend = witnesses[(w.slot == CastRoster.FamilyGuest ?
                    CastRoster.FamilyHost : CastRoster.FamilyGuest) - CastRoster.FirstWitness];
                bool talk = (w.slot == CastRoster.FamilyHost) == (Mathf.Sin(sceneTime * .92f) > 0f);
                w.face.Act(talk ? VenueActivity.Talking : VenueActivity.Listening, Between(1.3f, 2.5f),
                    friend.face ? friend.face.Head : friend.walker.Actor);
                w.nextAction = sceneTime + Between(2.85f, 4.25f);
            }
            else if (w.slot == 3 && w.remaining > .4f && !w.trolley)
            {
                // Only the café has a worktop in reach. Workshop inspection uses
                // the stationary part of the walk to check the equipment by sight.
                if (room.scenarioId != 3)
                    w.face.Act(room.scenarioId == 1 || room.scenarioId == 4 ? VenueActivity.Listening : VenueActivity.Working,
                        w.remaining);
                w.nextAction = sceneTime + w.remaining + .5f;
            }
            else if (w.carried && w.stationed && room.scenarioId == 0)
            {
                w.face.Act(VenueActivity.Drinking, 2.35f);
                w.nextAction = sceneTime + Between(8.1f, 14.8f);
            }
            else
            {
                if (viewer && (viewer.position - w.walker.Position).sqrMagnitude < 6f)
                    w.face.LookAt(viewer, .9f);
                else if (w.slot == 11 && room.scenarioId == 4)
                    w.face.Act(VenueActivity.Reading, 3.6f);
                w.nextAction = sceneTime + (w.slot == 3 ? .56f : Between(2.9f, 5.4f));
            }
        }

        Witness Person(CrowdBystander target)
        {
            if (target && witnesses != null)
                foreach (var witness in witnesses)
                    if (witness.role == target) return witness;
            return null;
        }

        public bool CanAssist(CrowdBystander target, WitnessDuty duty)
        {
            if (!target || !forCare) return false;
            if (duty == WitnessDuty.Answer && target.Cast && target.Cast.Seated)
                return target.Response != null && target.Response.CanStart(duty);
            var w = Person(target);
            if (w == null || w.response == null || w.stage != ContactState.Normal ||
                !w.response.CanStart(duty)) return false;
            if (duty == WitnessDuty.Answer) return true;
            if (w.trolley || w.carried) return false;
            if (duty == WitnessDuty.CollectKit) return runner == null && !w.stationed;
            if (duty == WitnessDuty.MeetResponders || duty == WitnessDuty.ClearSpace) return !w.stationed;
            return true;
        }

        public bool AssignDuty(CrowdBystander target, WitnessDuty duty)
        {
            if (!CanAssist(target, duty) || duty == WitnessDuty.CollectKit ||
                duty == WitnessDuty.MeetResponders) return false;
            if (target.Cast && target.Cast.Seated && duty == WitnessDuty.Answer)
            {
                if (!target.Response.Start(duty)) return false;
                target.Cast.Act(VenueActivity.Talking, 1.6f, viewer);
                return true;
            }
            var w = Person(target);
            if (!w.response.Start(duty)) return false;
            w.noticed = true;
            if (w.face)
            {
                var act = duty == WitnessDuty.Call ? VenueActivity.Phone :
                    duty == WitnessDuty.ClearSpace ? VenueActivity.MakeSpace : VenueActivity.Talking;
                w.face.Act(act, duty == WitnessDuty.Call ? 11.9f : 2.15f, viewer);
            }
            if (duty == WitnessDuty.ClearSpace)
                YieldRoom(w, viewer ? viewer.position : Lead.position, 1.08f);
            return true;
        }
    }
}
