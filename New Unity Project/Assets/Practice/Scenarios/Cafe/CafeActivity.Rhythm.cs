using UnityEngine;

namespace First180.Practice
{
    public sealed partial class CafeActivity
    {
        // Both existing customers get the same opportunities. Schedules follow
        // service positions, independent of patient identity and incident time.
        struct Customer
        {
            internal PulseCastActor actor;
            internal Transform mug;
            internal float next, until;
            internal VenueActivity gesture;
            internal bool drink;
        }

        Customer counter, window;
        System.Random rhythm;
        float nextLook, visibleUntil, quietUntil, greetingUntil;
        bool welcomed;
        int offered;

        partial void PrepareCustomers()
        {
            if (PracticeSession.Get().Presenting) return;
            rhythm = new System.Random(Visit.crowdSeed ^ 0x43616665);
            int other = CastRoster.OtherErrand(Visit.scenario);
            counter.actor = Person(Visit.firstCounter ? 0 : other);
            window.actor = Person(Visit.firstCounter ? other : 0);
            counter.mug = Room.transform.Find("Coffee for pickup");
            window.mug = Room.transform.Find("Window-table coffee");
            counter.drink = rhythm.Next(2) == 0;
            window.drink = !counter.drink;
        }

        float Between(float low, float high) => Mathf.Lerp(low, high, (float)rhythm.NextDouble());

        partial void WatchCounter(ref bool busy, ref bool hold)
        {
            if (rhythm == null) return;
            var talk = Room.Talk;
            busy = !Eye || PracticeSession.Get().landingPreview ||
                talk && (talk.BusyAtArrival || talk.ReservedForReply) ||
                !string.IsNullOrEmpty(Room.observation);
            bool register = Age >= printAt && Age < printAt + .72f ||
                Age >= tearAt && Age < tearAt + .65f;
            if (busy || register)
            {
                ReleaseCustomers();
                quietUntil = Age + .6f;
                if (busy) return;
            }
            if (Age >= nextLook && (shots == 0 || offered < shots || !welcomed))
            {
                nextLook = Age + .16f;
                ObserveService(register);
            }

            // Save the house extraction for a visitor at the bar. A real order
            // takes precedence and retains the second group for its own shot.
            hold = shots == 0 && !fed && Age >= visibleUntil;
            if (!routine || Age < quietUntil) return;
            VisitCustomer(ref counter);
            VisitCustomer(ref window);
        }

        void ObserveService(bool register)
        {
            if (!barista || !barista.Head || barista.IsTalking) return;
            var eye = Eye.transform;
            Vector3 from = eye.position;
            // The two open ends of the counter are visible even when the
            // machine hides the middle of the staff lane from a seated eye.
            if (!Sees(new Vector3(-7.35f, 1.53f, 6.71f)) &&
                !Sees(new Vector3(-4.13f, 1.53f, 6.71f))) return;
            visibleUntil = Age + .34f;
            if (register || !float.IsPositiveInfinity(pourAt)) return;

            float x = barista.Anchor.position.x;
            bool atPass = x >= -4.76f;
            // The printer casing crosses the shortest sightline just east
            // of the till. Wait for the last few centimetres of the lane.
            bool atTill = x <= -7.30f;
            if (!(atPass || atTill) || !Sees(barista.Head.position)) return;
            var toward = from - barista.Head.position;
            toward.y = 0f;
            if (Vector3.Dot(toward, barista.Facing) <= 0f) return;

            // A short greeting, then a look back toward pickup once the
            // barista has finished the last requested shot. Never redirect
            // their hands or disturb the working gesture at a lane endpoint.
            bool ready = shots == (fed ? 2 : 1);
            if (atPass && ready && shots > offered)
            {
                offered = shots;
                welcomed = true;
            }
            else if (welcomed) return;
            else welcomed = true;
            if (Free(barista) && (atPass || barista.Facing.x <= 0 && (!fed || sawTicket)))
            {
                barista.Act(VenueActivity.Listening, .75f, eye);
                greetingUntil = Age + .75f;
            }
            else barista.LookAt(eye, .75f);

            bool Sees(Vector3 target)
            {
                if ((target - from).sqrMagnitude > 7f * 7f) return false;
                Vector3 p = Eye.WorldToViewportPoint(target);
                if (!(p.z > Eye.nearClipPlane && p.x >= .025f && p.x <= .975f &&
                      p.y >= .025f && p.y <= .975f)) return false;
                return !Physics.Linecast(from, target, out var hit, Physics.DefaultRaycastLayers,
                    QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(barista.Anchor);
            }
        }

        void VisitCustomer(ref Customer guest)
        {
            var actor = guest.actor;
            if (!actor || !actor.Head || !guest.mug || Age < guest.next || Age < quietUntil) return;
            if (guest.next == 0f)
            {
                // The route owner starts the first drink at the final mark.
                // Waiting for both routes is a fallback if that gesture was missed.
                if (actor.Activity == VenueActivity.Drinking || routine.ReadyForIncident)
                    guest.next = Age + Between(5.1f, 8.7f);
                return;
            }
            if (!Free(actor))
            {
                guest.next = Age + .85f;
                return;
            }

            var look = guest.drink ? null : NearbyGuest(actor);
            if (!guest.drink && !look) look = guest.mug;
            float seconds = guest.drink ? Between(2.05f, 2.58f) : Between(.86f, 1.32f);
            guest.gesture = guest.drink ? VenueActivity.Drinking : VenueActivity.Listening;
            actor.Act(guest.gesture, seconds, look);
            guest.until = Age + seconds;
            guest.next = guest.until + Between(5.6f, 10.4f);
            guest.drink = !guest.drink;
            quietUntil = guest.until + Between(.4f, 1.25f);
        }

        Transform NearbyGuest(PulseCastActor observer)
        {
            var from = observer.Head.position;
            Transform best = null;
            float nearest = 3.8f * 3.8f;
            for (int slot = CastRoster.FirstWitness; slot < CastRoster.WalkingCount; ++slot)
            {
                var actor = Person(slot);
                if (!actor || !actor.Head || actor.Member == null || !actor.Member.Adult ||
                    actor.Member == observer.Member || actor.IsTalking) continue;
                var point = actor.Head.position;
                var delta = point - from;
                float d = delta.sqrMagnitude;
                if (d >= nearest || Vector3.Dot(observer.Facing, delta.normalized) < .35f ||
                    Physics.Linecast(from, point, out var hit, Physics.DefaultRaycastLayers,
                        QueryTriggerInteraction.Ignore) && !hit.transform.IsChildOf(actor.Anchor)) continue;
                nearest = d;
                best = actor.Head;
            }
            return best;
        }

        partial void ReleaseCustomers()
        {
            Stop(ref counter);
            Stop(ref window);
            if (Age < greetingUntil && barista && !barista.IsTalking &&
                barista.Activity == VenueActivity.Listening) barista.EndActivity();
            greetingUntil = 0f;

            void Stop(ref Customer customer)
            {
                var actor = customer.actor;
                if (Age < customer.until && actor && !actor.IsTalking &&
                    actor.Activity == customer.gesture) actor.EndActivity();
                customer.until = 0f;
            }
        }
    }
}
