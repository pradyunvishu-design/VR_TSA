using UnityEngine;

namespace First180.Practice
{
    public enum VenueActivity { Idle, Listening, Talking, Working, Eating, Drinking, ReturningTray, Reading, Phone, MakeSpace, Startle }

    public sealed partial class PulseCastActor
    {
        [SerializeField] VenueActivity activity;
        float activityWeight, activityEnd, activityStart, supportWeight;
        Transform interest;
        bool seated, tuckFeet;
        bool companionArms;
        Vector3 seat;
        public bool Seated => seated;
        public VenueActivity Activity => activity;

        bool changingTask;

        public void Sit(Vector3 position)
        {
            seat = position;
            seated = true;
            tuckFeet = false;
            SeatBody();
        }

        public void Act(VenueActivity next, float seconds, Transform target = null)
        {
            if (next != VenueActivity.Phone) StowWitnessPhone();
            if (activity != next || localSeconds >= activityEnd)
            {
                changingTask |= activityWeight > .01f;
                activityStart = localSeconds;
                activityWeight = 0f;
            }
            activity = next;
            activityEnd = localSeconds + Mathf.Max(.15f, seconds);
            interest = target;
            if (interest) LookAt(interest, seconds);
        }

        public void EndActivity()
        {
            StowWitnessPhone();
            changingTask |= activity == VenueActivity.Phone;
            activityEnd = localSeconds;
            speakUntil = localSeconds;
        }

        void AnimateActivity(float dt)
        {
            if (seated) SeatBody();
            if (patient && patient.patientId == 0 && room.EmergencyActive)
            {
                if (room.scenarioId == 1) PositionDiner(dt);
                if (room.scenarioId != 0)
                {
                    // Choking arms must actually come down after relief. Continue
                    // supporting a dressed arm even during a successful handover.
                    float rest = room.scenarioId switch { 1 => 0f, 2 or 3 => .98f, _ => .54f };
                    bool easing = room.scenarioId == 4 ? protectedHand : condition && condition.treated;
                    float goalWeight = easing ? rest : 1f;
                    supportWeight = Mathf.MoveTowards(supportWeight, goalWeight, dt * 1.45f);
                    SupportPatient(Mathf.SmoothStep(0f, 1f, supportWeight));
                }
                return;
            }
            bool active = localSeconds < activityEnd;
            // Let a startled witness raise a hand quickly, then lower it more
            // gradually. Keep the original onset time and contact animations.
            float pace = activity == VenueActivity.Startle ? (active ? 3.1f : 2.5f) : 4.6f;
            activityWeight = Mathf.MoveTowards(activityWeight, active ? 1f : 0f, dt * pace);
            gestureStrength = room.EmergencyActive && (activity == VenueActivity.Startle ||
                activity == VenueActivity.MakeSpace || activity == VenueActivity.Phone) ? activityWeight * .72f : 0f;
            if (activityWeight <= 0f) { activity = VenueActivity.Idle; return; }

            float w = Mathf.SmoothStep(0, 1, activityWeight);
            var up = Vector3.up;
            var front = Facing;
            var right = (rightUpperArm.position - Bone("UpperArm_L").position).normalized;
            var side = right * standingHeight;
            var lean = Vector3.Cross(Vector3.up, front);
            float t = localSeconds - activityStart;
            float beat = Mathf.Sin(localSeconds * 4.1f + phase);
            Vector3 goal;
            Vector3 outward = right * .65f - up;
            if (AnimateHeldItem(t,w)) return;
            switch (activity)
            {
                case VenueActivity.Phone:
                    if (AnimateWitnessPhone(t)) break;
                    goal = head.position + right * .109f + up * .008f + front * .034f;
                    Reach(rightUpperArm, rightForearm, rightHand, goal, front * .4f + outward, w);
                    break;
                case VenueActivity.Reading:
                    head.rotation = Quaternion.AngleAxis(19f * w, lean) * head.rotation;
                    goal = chest.position + front * .32f - up * (.124f + .018f * beat);
                    Reach(rightUpperArm, rightForearm, rightHand, goal + side * .066f, outward, w);
                    Reach(Bone("UpperArm_L"), Bone("Forearm_L"), leftHand, goal - side * .066f, -right - up, w);
                    break;
                case VenueActivity.Drinking:
                case VenueActivity.Eating:
                    float raise = Mathf.SmoothStep(0, 1, Mathf.Clamp01(Mathf.Min(t, activityEnd - localSeconds) * 1.5f));
                    Vector3 rest = chest.position + front * .34f + side * .1f + Vector3.down * .075f;
                    Vector3 lips = head.position + front * .202f + right * .047f - up * .027f;
                    goal = Vector3.Lerp(rest, lips, raise);
                    Reach(rightUpperArm, rightForearm, rightHand, goal, front * .48f + outward, w);
                    head.rotation = Quaternion.AngleAxis(-6f * raise * w, lean) * head.rotation;
                    break;
                case VenueActivity.Working:
                case VenueActivity.ReturningTray:
                    goal = chest.position + front * (.40f + .047f * beat) + right * (.16f + .08f * Mathf.Cos(t * 3.4f))
                        - up * (.10f + .04f * Mathf.Sin(t * 2f));
                    // Blend the reach out as a worker leaves the counter. A
                    // hard cutoff pops the wrist back to the idle pose in one frame.
                    if (interest)
                    {
                        float distanceSq=(interest.position-chest.position).sqrMagnitude;
                        float reach=1f-Mathf.SmoothStep(0f,1f,Mathf.InverseLerp(.44f,.85f,distanceSq));
                        goal=Vector3.Lerp(goal,interest.position,.7f*reach);
                    }
                    Reach(rightUpperArm, rightForearm, rightHand, goal, outward, w);
                    head.rotation = Quaternion.AngleAxis(11f * w, lean) * head.rotation;
                    break;
                case VenueActivity.MakeSpace:
                    goal = chest.position + side * .22f + front * .30f + up * .07f;
                    Reach(rightUpperArm, rightForearm, rightHand, goal, outward, w * .88f);
                    break;
                case VenueActivity.Startle:
                    if (PoseRestingHands(right, w)) break;
                    goal = chest.position + right * .10f + front * .18f + up * .11f;
                    Reach(rightUpperArm, rightForearm, rightHand, goal, outward, w);
                    chest.rotation = Quaternion.AngleAxis(-6f * w, lean) * chest.rotation;
                    break;
                case VenueActivity.Listening:
                    head.rotation = Quaternion.AngleAxis(3.3f * w * Mathf.Sin(t * 5.6f), lean) * head.rotation;
                    break;
                case VenueActivity.Talking:
                    // A paired speaker already lifted one hand during the arm pass.
                    if (!companionArms)
                    {
                        goal = chest.position + front * .32f + right * .25f + up * (.09f * beat);
                        Reach(rightUpperArm, rightForearm, rightHand, goal, outward, w * .7f);
                    }
                    head.rotation = Quaternion.AngleAxis(2.1f * w * beat, lean) * head.rotation;
                    break;
            }
        }

        void SeatBody()
        {
            Vector3 front = Facing;
            Vector3 right = (Bone("Thigh_R").position - Bone("Thigh_L").position).normalized;
            hips.position = seat + Vector3.up * (.053f * standingHeight) + front * .032f;
            float sway = SpeechReduced ? 0f : .008f * Mathf.Sin(localSeconds * 1.16f + phase);
            float lean = SpeechReduced ? 0f : .80f * Mathf.Sin(localSeconds * .67f + phase);
            chest.rotation = Quaternion.AngleAxis(lean, front) * chest.rotation;
            head.rotation = Quaternion.AngleAxis(-.7f * lean, front) * head.rotation;
            chest.rotation = Quaternion.AngleAxis(6f + sway * 90f, Vector3.Cross(Vector3.up, front)) * chest.rotation;
            SeatLeg("Thigh_L", "Shin_L", "Foot_L", -right, tuckFeet ? .124f : .25f);
            SeatLeg("Thigh_R", "Shin_R", "Foot_R", right, tuckFeet ? .110f : .224f);
            if (PoseRestingHands(right)) return;
            Reach(rightUpperArm, rightForearm, rightHand,
                hips.position + front * .275f + right * .16f + Vector3.up * .085f, right - Vector3.up, .9f);
            Reach(Bone("UpperArm_L"), Bone("Forearm_L"), leftHand,
                hips.position + front * .255f - right * .17f + Vector3.up * .092f, -right - Vector3.up, .9f);
        }

        void SeatLeg(string upper, string lower, string foot, Vector3 side, float reach)
        {
            var ankle = Bone(foot);
            Quaternion original = ankle.rotation;
            Vector3 goal = seat + Facing * (reach * standingHeight) + side * (standingHeight * .068f);
            // Feet land at the imported sole height. The knee target stays within reach of
            // shorter bodies when the chair is high.
            goal.y = Mathf.Max(Anchor.position.y + standingHeight * .055f, seat.y - standingHeight * .26f);
            Reach(Bone(upper), Bone(lower), ankle, goal, Facing + Vector3.up, 1f);
            ankle.rotation = original;
        }

        void SupportPatient(float weight)
        {
            // Retarget each authored stance to the actual shoulder width.
            // The two worker poses are checked with fitted devices in scripts/PressureFit.
            var arm = Bone("UpperArm_L");
            var elbow = Bone("Forearm_L");
            Vector3 side = (rightUpperArm.position - arm.position).normalized;
            Vector3 up = (Bone("Neck").position - hips.position).normalized;
            Vector3 forward = Vector3.Cross(side, up).normalized;
            if (Vector3.Dot(forward, Facing) < 0f) forward = -forward;
            float first = Vector3.Distance(arm.position, elbow.position);
            var palm = Bone("GripTarget_R");
            var fingertips = Bone("ColdHandTarget");
            if (room.scenarioId == 1)
            {
                DinerHands(side, up, forward, first);
                return;
            }
            if (room.scenarioId == 2 || room.scenarioId == 3)
            {
                // Hold the elbow clear of the vest and leave room for the raised
                // windlass. The free hand follows the finished cover in SupportCover.
                Aim(rightUpperArm, rightForearm, forward * .93f - up * .27f + side * .34f, weight);
                Aim(rightForearm, rightHand, forward * .67f - up * .63f - side * .40f, weight);
                if (room.scenarioId == 2 && palm)
                    Aim(rightHand, palm, forward * .65f - up * .55f - side * .30f, weight);
                return;
            }
            if (room.scenarioId == 4)
            {
                // The exposed hand comes up first. Keep the settled dressing fit.
                float cradle = protectedHand ? weight : weight - .42f * weight * (1f - weight);
                Reach(arm, elbow, leftHand, chest.position + first * (forward - side * .21f + up * .09f),
                    forward * .4f - up * .9f - side * .65f, weight);
                Aim(leftHand, fingertips, forward * .65f + side * .34f + up * .58f, weight);
                Reach(rightUpperArm, rightForearm, rightHand,
                    leftHand.position + first * (side * .43f + forward * .04f - up * .24f),
                    forward * .4f - up * .9f + side * .65f, cradle);
                if (palm) Aim(rightHand, palm, -side + up * .08f - forward * .11f, cradle);
                return;
            }
        }

        internal static void Reach(Transform upper, Transform middle, Transform end, Vector3 goal, Vector3 hint, float blend)
        {
            Vector3 delta = goal - upper.position;
            float first = Vector3.Distance(upper.position, middle.position);
            float second = Vector3.Distance(middle.position, end.position);
            if (first <= .001f || second <= .001f || delta.sqrMagnitude < .00001f) return;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(first - second) + .001f, (first + second) * .985f);
            Vector3 axis = delta.normalized;
            var pole = Vector3.ProjectOnPlane(hint, axis);
            if (pole.sqrMagnitude < .00001f) pole = Vector3.ProjectOnPlane(middle.position - upper.position, axis);
            if (pole.sqrMagnitude < .00001f) return;
            float along = (first * first - second * second + d * d) / (2f * d);
            float across = Mathf.Sqrt(Mathf.Max(0f, first * first - along * along));
            Aim(upper, middle, axis * along + pole.normalized * across, blend);
            Aim(middle, end, goal - middle.position, blend);
        }

        static void Aim(Transform parent, Transform point, Vector3 direction, float weight)
        {
            var current = point.position - parent.position;
            if (current.sqrMagnitude < .00001f || direction.sqrMagnitude < .00001f) return;
            var desired = Quaternion.FromToRotation(current, direction) * parent.rotation;
            parent.rotation = Quaternion.Slerp(parent.rotation, desired, weight);
        }
    }
}
