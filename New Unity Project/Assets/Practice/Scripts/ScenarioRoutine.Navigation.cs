using System;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class ScenarioRoutine
    {
        enum ContactState { Normal, ApproachingSupplies, Loading, BringingKit, Delivering, ToDoor, WaitingAtDoor }
        Witness runner;
        Func<bool> lift;
        Func<Vector3, DeliveryPoint, bool, bool> putDown;
        DeliveryPoint delivery;
        Vector3 destination;
        Transform supplyCase;

        // Resolve both legs before accepting the errand. A helper must never make an
        // unreachable bag, or one already in the player's hand, disappear.
        internal bool RequestKit(CrowdBystander target, Transform supplies, Func<bool> take, Func<Vector3, DeliveryPoint, bool, bool> drop)
        {
            if (!supplies || !viewer || take == null || drop == null || navigation == null ||
                !CanAssist(target, WitnessDuty.CollectKit)) return false;
            var w = Person(target);
            var offset = w.walker.Position - supplies.position;
            var shelf = supplies.position;
            if (!navigation.TryApproach(w.walker.Position, shelf, offset, .86f, w.path) &&
                !navigation.TryApproach(w.walker.Position, shelf, offset, 1.03f, w.path)) return false;
            var from = w.path[w.path.Count - 1];
            // Freeze the meeting point when asked. A later choice cannot redirect a
            // helper across the building or reveal who actually needs treatment.
            GroundPoint Floor(Vector3 p) => new GroundPoint(p.x,p.z);
            int chosen = room.encounter.SelectedPatient;
            GroundPoint? selected = (uint)chosen < (uint)room.patients.Length && room.patients[chosen] ?
                Floor(room.patients[chosen].transform.position) : null;
            var plan = new DeliveryPoint(Floor(viewer.position),Floor(from),selected);
            var meet = new Vector3(plan.Spot.x,from.y,plan.Spot.z);
            var side = new Vector3(plan.Approach.x,0,plan.Approach.z);
            if (!navigation.TryApproach(from, meet, side, DeliveryPoint.Radius, w.homePath)) return false;
            if (!w.response.Start(WitnessDuty.CollectKit)) return false;
            delivery = plan;
            destination = meet;
            runner = w;
            lift = take;
            putDown = drop;
            supplyCase = supplies;
            BeginWalk(w, ContactState.ApproachingSupplies);
            return true;
        }

        public bool MeetResponders(CrowdBystander target, Vector3 entrance)
        {
            if (navigation == null || !CanAssist(target, WitnessDuty.MeetResponders)) return false;
            var w = Person(target);
            entrance.y = w.walker.Position.y;
            if (!navigation.TryApproach(w.walker.Position, entrance, w.walker.Position - entrance, 1.16f, w.path))
                return false;
            if (!w.response.Start(WitnessDuty.MeetResponders)) return false;
            BeginWalk(w, ContactState.ToDoor);
            return true;
        }

        public void CancelDelivery()
        {
            if (runner != null) CompleteWalk(runner, false);
        }

        void BeginWalk(Witness w, ContactState state)
        {
            w.yielding = w.returning = false;
            w.blockedTime = 0f;
            w.decisionDelay = 0f;
            w.stage = state;
            w.waypoint = 0;
            w.noticed = true;
            if (w.face) w.face.EndActivity();
        }

        void CompleteWalk(Witness w, bool success)
        {
            var duty = w.response.Duty;
            var callback = w == runner ? putDown : null;
            var casePoint = w.walker.Position;
            if (w == runner)
            {
                if (w.delivered)
                {
                    var candidate = casePoint + w.walker.Facing * DeliveryPoint.Reach;
                    if (navigation.Straight(casePoint, candidate)) casePoint = candidate;
                    w.delivered = null;
                }
                lift = null;
                putDown = null;
                supplyCase = null;
                runner = null;
            }
            w.response.FinishDuty();
            // A helper who left a walking lane stays at the new location. Do not start
            // walking directly back to the old lane through a wall.
            if (w.stage != ContactState.Normal)
            {
                // Sitting or fixed staff status is an authored mobility limit. A
                // standing runner can accept a second assignment from this new post.
                w.atPost = true;
                w.resume = Vector3.zero;
                w.blockedTime = 0;
            }
            w.stage = ContactState.Normal;
            w.yielding = w.returning = false;
            w.path.Clear();
            w.homePath.Clear();
            w.nextAction = sceneTime + 1.2f;
            if (callback != null) success = callback(casePoint, delivery, success);
            DutyFinished?.Invoke(w.role, duty, success);
        }

        void AdvanceDuty(Witness w, float dt)
        {
            if (w == runner && !supplyCase) { CompleteWalk(w, false); return; }
            if (w.stage == ContactState.Loading || w.stage == ContactState.Delivering)
            {
                bool loading = w.stage == ContactState.Loading;
                w.walker.Rest(dt);
                w.walker.Face((loading ? supplyCase.position : destination) - w.walker.Position, dt);
                if ((w.decisionDelay -= dt) > 0f) return;
                if (!loading) { CompleteWalk(w, true); return; }
                if ((supplyCase.position - w.walker.Position).sqrMagnitude > 3.3f || !lift())
                {
                    CompleteWalk(w, false);
                    return;
                }
                w.delivered = supplyCase;
                w.path.Clear();
                w.path.AddRange(w.homePath);
                BeginWalk(w, ContactState.BringingKit);
                return;
            }
            if (w.stage == ContactState.WaitingAtDoor)
            {
                w.walker.Rest(dt);
                if ((w.decisionDelay -= dt) < 0) CompleteWalk(w, true);
                return;
            }
            if (w.waypoint < w.path.Count)
            {
                float speed = w.stage == ContactState.BringingKit ? 1.39f : 1.57f;
                if (WalkSafely(w, w.path[w.waypoint], speed, dt)) ++w.waypoint;
                else if (w.blockedTime >= 6f) CompleteWalk(w, false);
                return;
            }
            w.decisionDelay = .72f;
            if (w.stage == ContactState.ToDoor)
            {
                w.stage = ContactState.WaitingAtDoor;
                w.decisionDelay = 10f;
                if (w.face) w.face.Act(VenueActivity.MakeSpace, 2.4f);
            }
            else
            {
                w.stage = w.stage == ContactState.BringingKit ? ContactState.Delivering : ContactState.Loading;
                if (w.face) w.face.Act(VenueActivity.Working, .69f, supplyCase);
            }
        }

        static Vector3 Flat(Vector3 v) { v.y = 0f; return v; }

        bool ClearOfPeople(Witness actor, Vector3 to, float radius)
        {
            float r2 = radius * radius;
            if (viewer && Flat(viewer.position - to).sqrMagnitude < r2) return false;
            foreach (var p in room.patients)
                if (Flat(p.transform.position - to).sqrMagnitude < r2) return false;
            foreach (var other in witnesses)
                if (other != actor && Flat(other.walker.Position - to).sqrMagnitude < r2) return false;
            return true;
        }

        Transform recoveryTable;
        internal void ReserveRecovery(RecoveryBerth berth, Transform stand)
        {
            if (navigation != null) berth.Reserve(navigation.Surface);
            recoveryTable = stand;
        }

        bool Blocker(Witness actor, Vector3 goal, out Vector3 blocker)
        {
            Vector3 here = actor.walker.Position;
            Vector3 line = Flat(goal - here);
            float length = line.magnitude;
            float width = actor.delivered || actor.trolley ? .78f : .61f;
            Vector3 direction = line / Mathf.Max(.0001f, length);
            bool InWay(Vector3 p)
            {
                Vector3 offset = Flat(p - here);
                float projection = Vector3.Dot(offset, direction);
                if (projection <= .012f || projection > 1.2f) return false;
                return (offset - direction * Mathf.Min(length, projection)).sqrMagnitude < width * width;
            }
            if (recoveryTable && InWay(recoveryTable.position)) { blocker=recoveryTable.position; return true; }
            if (viewer && InWay(viewer.position)) { blocker = viewer.position; return true; }
            foreach (var patient in room.patients)
                if (InWay(patient.transform.position)) { blocker = patient.transform.position; return true; }
            foreach (var other in witnesses)
                if (other != actor && InWay(other.walker.Position))
                { blocker = other.walker.Position; return true; }
            blocker = Vector3.zero;
            return false;
        }

        void YieldRoom(Witness w, Vector3 subject, float step)
        {
            if (w.stationed || w.trolley || w.yielding || navigation == null) return;
            Vector3 here = w.walker.Position;
            Vector3 away = Flat(here - subject).normalized;
            if (away.sqrMagnitude < .05f) away = -w.walker.Facing;
            for (int i = 0; i < 7; i++)
            {
                float angle = ((i + 1) / 2) * (i % 2 == 0 ? 26f : -26f) * w.response.Side;
                var to = here + Quaternion.AngleAxis(angle, Vector3.up) * away * step;
                if (!navigation.Straight(here, to) || !ClearOfPeople(w, to, .75f)) continue;
                w.yielding = true;
                w.returning = false;
                w.resume = here;
                w.detour = to;
                w.yieldCooldown = sceneTime + 2.25f;
                return;
            }
        }

        bool WalkSafely(Witness w, Vector3 goal, float speed, float dt)
        {
            var here = w.walker.Position;
            if (w.returning)
            {
                if (Blocker(w, w.detour, out _) || !navigation.Straight(here, w.detour))
                {
                    w.returning = false;
                    w.blockedTime += dt;
                    w.walker.Rest(dt);
                    return false;
                }
                if (w.walker.Walk(w.detour, speed * .82f, dt)) w.returning = false;
                return false;
            }
            if (!Blocker(w, goal, out var block))
            {
                w.blockedTime = 0f;
                return w.walker.Walk(goal, speed, dt);
            }
            w.walker.Rest(dt);
            w.blockedTime += dt;
            // First give a crossing pedestrian time to pass. A trolley needs its
            // dedicated lane, so it never steers sideways into a work surface.
            if (navigation == null || w.trolley || w.blockedTime < .42f || w.yieldCooldown > sceneTime) return false;
            w.yieldCooldown = sceneTime + .5f;
            var forward = Flat(goal - here).normalized;
            var side = Vector3.Cross(Vector3.up, forward) * w.response.Side;
            for (int sign = 1; sign >= -1; sign -= 2)
            {
                var trial = here + side * sign * .93f + forward * .05f;
                if (!navigation.Straight(here, trial) || !navigation.Straight(trial, goal) ||
                    !ClearOfPeople(w, trial, .74f) || Blocker(w, trial, out _)) continue;
                if ((trial - Flat(block)).sqrMagnitude < .7f) continue;
                w.detour = trial;
                w.returning = true;
                return false;
            }
            if (w.blockedTime > 3f && w.stage == ContactState.Normal)
            {
                w.turn = !w.turn;
                w.blockedTime = 0f;
            }
            return false;
        }

        partial void InspectWorkshop(Witness w, float dt);

        void MoveWitness(Witness w, float dt)
        {
            if (w.stage != ContactState.Normal) { AdvanceDuty(w, dt); return; }
            if (w.yielding)
            {
                if (!Blocker(w, w.detour, out _))
                {
                    if (!w.walker.Walk(w.detour, .83f, dt)) return;
                }
                else w.walker.Rest(dt);
                w.yielding = false;
            }
            if (w.noticed)
            {
                w.walker.Rest(dt);
                if (!w.stationed && !w.trolley)
                {
                    bool attendingPlayer = !w.response.Localized || w.atPost ||
                        w.response.Duty == WitnessDuty.Answer || w.response.Duty == WitnessDuty.ClearSpace;
                    w.walker.Face((attendingPlayer && viewer ? viewer.position : Lead.position) - w.walker.Position, dt);
                    if (viewer && sceneTime >= w.yieldCooldown && !attendingPlayer &&
                        Flat(viewer.position - w.walker.Position).sqrMagnitude < .86f)
                    {
                        YieldRoom(w, viewer.position, .76f);
                        w.yieldCooldown = sceneTime + 2.25f;
                    }
                }
                return;
            }
            if (w.stationed || w.atPost) { w.walker.Rest(dt); return; }
            if (w.remaining > 0f)
            {
                w.remaining -= dt;
                w.walker.Rest(dt);
                // Pivot in the open half of each bay, away from the west cone and east patient.
                if (w.trolley && w.remaining <= .42f) w.walker.Face(w.turn ? Vector3.forward : Vector3.back, dt);
                if (room.scenarioId == 3 && (w.slot == 3 || w.slot == 4))
                    InspectWorkshop(w, dt);
                else if (w.slot == 3 && !w.trolley && room.scenarioId != 4)
                    w.walker.Face(room.scenarioId == 1 ? Vector3.right : Vector3.back, dt);
                return;
            }
            var goal = w.turn ? w.first : w.second;
            if (w.resume != Vector3.zero)
            {
                if (navigation.Straight(w.walker.Position, goal)) w.resume = Vector3.zero;
                else if (WalkSafely(w, w.resume, w.speed, dt)) w.resume = Vector3.zero;
                return;
            }
            if (WalkSafely(w, goal, w.speed, dt))
            {
                w.turn = !w.turn;
                w.remaining = w.dwell + Between(.02f, .8f);
            }
        }
    }
}
