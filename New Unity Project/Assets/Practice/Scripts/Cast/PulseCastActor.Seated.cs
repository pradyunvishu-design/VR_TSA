using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        float seatedLift, seatedClock, interruptedLift = -1f;

        // Combined wrist-to-palm lengths on the seven adult rigs, in metres.
        float SeatedHandSize => Mathf.InverseLerp(.151f, .186f, venueLeft.span + venueRight.span);

        // The low apron at the café window requires a different foot reach.
        // Settle into the padding without moving the seat or the visitor anchor.
        internal void SettleOnCushion()
        {
            if (!seated || patient || tuckFeet || !venueLeft.upper || !venueRight.upper) return;
            tuckFeet = true;
            seat -= Vector3.up * Mathf.Lerp(.013f, .032f, SeatedHandSize) + Facing * .016f;
        }

        // Runs on the seated guest after the ordinary face, posture and conversation
        // layers. The prop provides both palm targets, so neither arm drags it through
        // a tabletop. The gallery, standing actors and patients never enter this path.
        internal bool FitSeatedItem(Transform item, VenueActivity task)
        {
            if (!seated || patient || !venueLeft.upper || !venueRight.upper) return false;
            // A distant actor skips some poses. Keep the last solved grip with it.
            if (accumulated > 0f || (seatedClock > 0f && seatedClock == localSeconds)) return true;
            float elapsed = Mathf.Max(0f, localSeconds - seatedClock);
            seatedClock = localSeconds;
            bool reading = task == VenueActivity.Reading;
            bool drinking = task == VenueActivity.Drinking;
            bool chatting = task == VenueActivity.Talking;
            float seconds = Mathf.Min(localSeconds - activityStart, activityEnd - localSeconds);
            // A reply cancels this sip or bite. Never finish it mid-sentence.
            bool replying = IsTalking || localSeconds < acknowledgementAt + acknowledgementLength;
            if (!chatting && activity == task && replying) interruptedLift = activityStart;
            float goal = activity == task && activityStart != interruptedLift
                ? Ease(seconds / (reading ? .75f : .66f)) : 0f;
            seatedLift = Mathf.MoveTowards(seatedLift, goal, elapsed * 2.7f);
            float lift = seatedLift;
            Vector3 up = Vector3.up;
            Vector3 front = Facing;
            Vector3 axis = Vector3.Cross(up, front);
            bool aligned = Vector3.Dot(axis, venueRight.upper.position - venueLeft.upper.position) > 0f;
            Vector3 right = aligned ? axis : -axis;
            Quaternion view = Quaternion.LookRotation(front);
            // Reading table, window café table, communal table and family table
            // measured in the same world metre convention as VenueSeats.For().
            float rim = room.scenarioId == 0 ? (reading ? .74f : .72f) : reading ? .76f : .79f;
            Vector3 edge = seat + front * .38f;
            edge.y = rim;
            float size = SeatedHandSize;
            venueLeft.Restore();
            venueRight.Restore();
            if (reading)
            {
                Quaternion tilt = Quaternion.AngleAxis(-18f - 28f * lift, axis);
                Vector3 centre = edge + up * (.100f + .15f * lift) + front * (.035f * lift);
                item.SetPositionAndRotation(centre, tilt * view);
                HoldPage(venueLeft, -right);
                HoldPage(venueRight, right);
                return true;

                void HoldPage(VenueArm arm, Vector3 side)
                {
                    Vector3 underside = up * Mathf.Lerp(.0017f, .0043f, size) + front * .029f;
                    Vector3 contact = centre + side * .136f - tilt * underside;
                    SeatPalm(arm, contact, tilt * (front * .75f - side * .66f), tilt * up,
                        side * .8f - up + front * .21f, rim);
                }
            }

            if (!drinking) RestHand(venueLeft, -right, 0f);
            if (chatting)
            {
                RestHand(venueRight, right, lift);
                return true;
            }

            // Let the face orient toward the rim or food during the last part of
            // the lift. Keep gaze and reactions free when the hand comes down.
            float align = Ease((lift - .48f) / .52f);
            head.rotation = Quaternion.Slerp(head.rotation,
                Quaternion.AngleAxis(drinking ? -5f : 4f, axis) * view * headAlignment, align);
            Vector3 lips = MouthPoint(Vector3.forward, head.rotation * Quaternion.Inverse(headAlignment));
            Vector3 pole = right * .94f - up + front * .29f;
            Vector3 raised = front * (.050f * Mathf.Sin(lift * Mathf.PI));
            if (drinking)
            {
                var tilt = Quaternion.AngleAxis(-11f * align, axis);
                var lower = edge + up * .121f;
                var cup = Vector3.Lerp(lower, lips + front * .056f - up * .038f, lift) + raised;
                // Rotate the handle forward, leaving a clear rim and room for
                // a two-handed grip on either side of the hot cup.
                var pivot = cup + tilt * front * .0187f;
                item.SetPositionAndRotation(pivot, tilt * view * Quaternion.AngleAxis(60f, up));
                // The two authored palm markers have different spans. Fit the grip
                // to the sides of the same ceramic mesh for every adult hand size.
                float rimOffset = aligned ? 0f : .0017f * (1f - Ease(size * 2f));
                HoldCup(venueLeft, -right, .060f - size * size * .00065f);
                HoldCup(venueRight, right, .0591f - size * .0038f + rimOffset);

                void HoldCup(VenueArm arm, Vector3 side, float width)
                {
                    Vector3 grip = cup + tilt * (side * width + front * .006f - up * .008f);
                    var fingers = front * .62f - side * Mathf.Lerp(.42f, .373f, size * size) + up * .46f;
                    SeatPalm(arm, grip, tilt * fingers, tilt * (-side + up * .17f),
                        side * .94f - up + front * (.29f - .64f * lift), rim);
                }
            }
            else
            {
                var lower = edge + right * .117f + up * .123f;
                var bread = Vector3.Lerp(lower, lips + front * .082f + up * .004f, lift) + raised;
                // With the narrow end toward the mouth, the centre line of the
                // asymmetric sandwich is 20 mm left of the source mesh pivot.
                Quaternion tilt = Quaternion.AngleAxis((aligned ? -30f : 30f) * lift, front);
                item.SetPositionAndRotation(bread + tilt * axis * .020f, tilt * view * Quaternion.AngleAxis(31f, up));
                // The broad and narrow edges swap sides on a reflected rig.
                float depth = aligned ? Mathf.Lerp(.032f, .0306f, size) : .0324f;
                var support = right * .019f + front * .006f - up * depth;
                SeatPalm(venueRight, bread + tilt * support, tilt * (front * .54f - right * .84f),
                    tilt * up, pole, rim);
            }
            return true;

            void RestHand(VenueArm arm, Vector3 side, float expressive)
            {
                if (SpeechReduced) expressive *= .36f;
                float beat = SpeechReduced ? 0f : expressive * Mathf.Sin(localSeconds * 4.1f + phase);
                float height = Mathf.Lerp(.025f, .029f, size) + .160f * expressive + .047f * beat;
                var rest = edge + side * (.175f + .021f * beat) + up * height;
                SeatPalm(arm, rest, front - side * .30f + up * (.43f * expressive - .16f),
                    -up * (1f - expressive) - side * expressive, side * .8f - up + front * .18f, rim);
            }
        }

        // Share the pronation and supination with the forearm. A bend-only
        // elbow otherwise leaves the full twist at the wrist skin.
        void SeatPalm(VenueArm arm, Vector3 target, Vector3 fingers, Vector3 normal, Vector3 pole, float rim)
        {
            Quaternion bind = arm.wrist.localRotation;
            AimPalm(arm, target, fingers, normal, pole, rim: rim);
            Quaternion keep = arm.wrist.rotation;
            Quaternion delta = keep * Quaternion.Inverse(arm.elbow.rotation * bind);
            Vector3 axis = (arm.wrist.position - arm.elbow.position).normalized;
            float projection = Vector3.Dot(axis, new Vector3(delta.x, delta.y, delta.z));
            float signed = delta.w < 0f ? -projection : projection;
            float twist = Mathf.Atan2(signed, Mathf.Abs(delta.w)) * 2f * Mathf.Rad2Deg;
            arm.elbow.rotation = Quaternion.AngleAxis(Mathf.Clamp(twist * .76f, -70f, 70f), axis) * arm.elbow.rotation;
            arm.wrist.rotation = keep;
        }
    }
}
