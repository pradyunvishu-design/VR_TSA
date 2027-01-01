using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        // Horizontal rocker radii and curvature, in mm. The replacement boots
        // have bevelled edges. Their second number is the edge height instead.
        // Refit against both imported levels with scripts/GaitStudy.
        readonly struct Sole
        {
            public readonly float heel, rear, toe, tip;
            public readonly bool boot;

            Sole(float heel, float rear, float toe, float tip, bool boot = false)
            {
                this.heel = heel * .001f;
                this.rear = rear * .001f;
                this.toe = toe * .001f;
                this.tip = tip * .001f;
                this.boot = boot;
            }

            public static Sole For(string member, bool outerwear)
            {
                if (outerwear)
                {
                    switch (member)
                    {
                        case "Olivia": return new Sole(58, 5, 177, 7, true);
                        case "Maya": return new Sole(64, 5, 172, 7, true);
                        case "Noah": return new Sole(72, 5, 190, 7, true);
                        case "Ava": return new Sole(51, 4, 133, 5, true);
                        case "Lucas": return new Sole(47, 4, 129, 5, true);
                    }
                }
                return member switch
                {
                    "Amara" => new Sole(40, 78, 159, 47),
                    "Olivia" => new Sole(44, 22, 135, 75),
                    "Sofia" => new Sole(33, 90, 149, 43),
                    "Evelyn" => new Sole(18, 134, 154, 39),
                    "Ethan" => new Sole(52, 41, 162, 70),
                    "Marcus" => new Sole(70, 37, 172, 66),
                    "Daniel" => new Sole(62, 49, 165, 57),
                    "Maya" => new Sole(13, 108, 144, 47),
                    "Noah" => new Sole(46, 43, 151, 68),
                    "Ava" => new Sole(8, 97, 113, 35),
                    "Lucas" => new Sole(29, 36, 103, 45),
                    _ => default
                };
            }
        }

        // Each foot keeps its flat, world-space mark until toe-off. Measure at
        // bind time, before the driver poses the body. Only rotate the leg chain.
        sealed class Foot
        {
            readonly Transform thigh, shin;
            readonly Quaternion restThigh, restShin, mount;
            readonly float upper, lower;
            readonly Vector3 restBend;
            public readonly Transform shoe;
            public readonly Vector3 rest;
            public Vector3 mark;
            public Quaternion heading;
            public float lift, tilt, roll;

            public Foot(PulseCastActor person, string suffix, Quaternion yaw)
            {
                thigh = person.Bone("Thigh" + suffix);
                shin = person.Bone("Shin" + suffix);
                shoe = person.Bone("Foot" + suffix);
                restThigh = thigh.localRotation;
                restShin = shin.localRotation;
                var inv = Quaternion.Inverse(yaw);
                mount = inv * shoe.rotation;
                upper = Vector3.Distance(thigh.position, shin.position);
                lower = Vector3.Distance(shin.position, shoe.position);
                rest = inv * (shoe.position - person.Anchor.position);
                restBend = inv * Vector3.ProjectOnPlane(shin.position - thigh.position,
                    shoe.position - thigh.position).normalized;
            }

            public void Reset(Vector3 anchor, Quaternion yaw)
            {
                mark = anchor + yaw * rest;
                heading = yaw;
                tilt = lift = roll = 0f;
            }

            public void Apply(Sole shape, Quaternion yaw, float height, float motion, float dt)
            {
                Vector3 start = thigh.position;
                Vector3 front = heading * Vector3.forward;
                Vector3 from = mark - start;
                from.y = 0f;
                float distance = from.magnitude;
                bool ahead = Vector3.Dot(from, front) > distance * .48f;
                float t = Mathf.Max(0f, distance / height - .014f);
                float bias = shape.heel < .02f ? 75f : 49f;
                float edge = shape.boot ? Mathf.Clamp01(t / .011f) : 0f;
                float angle = ahead ? -Mathf.Min(.49f, bias * t * t + .094f * edge) :
                    Mathf.Min(.95f, .69f * t + 10.2f * t * t + .042f * edge);
                tilt = Mathf.MoveTowards(tilt, angle, dt * 4.95f);

                // Roll horizontally by the integral of the sole height. This
                // keeps the contact patch nearly still as the heel rises.
                float c = 1f - Mathf.Cos(tilt), s = Mathf.Sin(tilt);
                float radius = tilt >= 0f ? shape.toe : -shape.heel;
                float rounding = tilt >= 0f ? shape.tip : shape.rear;
                roll = rest.y * s + radius * c + rounding * (tilt - s);
                float rise = radius * s + (rounding - rest.y) * c;
                if (shape.boot)
                {
                    rise = Mathf.Max(0f, radius * s - rounding * (1f - c)) - rest.y * c;
                    roll = (rest.y - rounding) * s + radius * c;
                }

                // A route can move sideways while the body is still turning.
                // Give each shoe room to pivot, then yield an unreachable mark
                // rather than crossing the legs or stretching a joint.
                var goal = mark + front * roll + Vector3.up * (rise + lift);
                Vector3 outward = (yaw * Vector3.right) * (rest.x > 0f ? 1f : -1f);
                float into = Vector3.Dot(outward, front);
                float width = height * (shape.boot ? .044f : .038f) +
                    (into > 0f ? shape.heel : -shape.toe) * into;
                float space = width - Mathf.Abs(rest.x) * .67f - Vector3.Dot(goal - start, outward);
                if (space > 0f) goal += outward * space;
                float vertical = start.y - goal.y;
                float extended = upper + lower - .0005f;
                float limit = Mathf.Sqrt(Mathf.Max(.00001f, extended * extended - vertical * vertical));
                var flat = goal - start;
                flat.y = 0f;
                if (flat.sqrMagnitude > limit * limit)
                    goal = start + flat.normalized * limit - Vector3.up * vertical;
                if (lift < .00005f) mark = goal - front * roll - Vector3.up * (rise + lift);

                // Leg reach uses the full measured span, including the small
                // bend in the original bind pose. The arm solver reserves more.
                var target = goal - start;
                float length = target.magnitude;
                if (length < .001f) return;
                Vector3 axis = target / length;
                float along = (upper * upper - lower * lower + length * length) / (2f * length);
                float side = Mathf.Sqrt(Mathf.Max(0f, upper * upper - along * along));
                Vector3 hint = Vector3.Lerp(yaw * restBend,
                    Vector3.Lerp(yaw * Vector3.forward, front, .38f) + outward * .085f, motion);
                Vector3 bend = Vector3.ProjectOnPlane(hint, axis).normalized;
                thigh.localRotation = restThigh;
                shin.localRotation = restShin;
                thigh.rotation = Quaternion.FromToRotation(shin.position - start,
                    axis * along + bend * side) * thigh.rotation;
                shin.rotation = Quaternion.FromToRotation(shoe.position - shin.position,
                    goal - shin.position) * shin.rotation;
                shoe.rotation = heading * Quaternion.AngleAxis(tilt * Mathf.Rad2Deg, Vector3.right) * mount;
            }
        }

        Foot leftFoot, rightFoot, swing, stance;
        Vector3 previousAnchor;
        Quaternion previousYaw;
        float stepPhase, walkWeight, liftStart, stepHeight;
        bool firstStep, walking, settling;

        partial void CaptureFeet()
        {
            if (Member.Infant) return;
            var yaw = Quaternion.LookRotation(Facing);
            leftFoot = new Foot(this, "_L", yaw);
            rightFoot = new Foot(this, "_R", yaw);
            ClearStep(Anchor.position, yaw);
        }

        void ClearStep(Vector3 position, Quaternion yaw)
        {
            leftFoot.Reset(position, yaw);
            rightFoot.Reset(position, yaw);
            previousAnchor = position;
            previousYaw = yaw;
            walking = settling = awaitingStamp = false;
            walkWeight = 0f;
        }

        partial void FitFeet(float dt)
        {
            if (leftFoot == null || dt <= 0f) return;
            Quaternion yaw = Quaternion.LookRotation(Facing);
            Vector3 here = Anchor.position;
            // RetargetVenueArms withdraws the walker on the first clinical frame.
            if (!armPose.Valid || seated)
            {
                ClearStep(here, yaw);
                return;
            }
            var shape = Sole.For(character, uniform == Uniform.Cold || uniform == Uniform.Work);
            if (shape.toe == 0f) return;
            Vector3 delta = here - previousAnchor;
            float turn = Vector3.SignedAngle(previousYaw * Vector3.forward, Facing, Vector3.up);
            if (dt > .18f || delta.sqrMagnitude > .34f * .34f || Mathf.Abs(turn) > 56f)
            {
                ClearStep(here, yaw);
                leftFoot.Apply(shape, yaw, standingHeight, 0f, dt);
                rightFoot.Apply(shape, yaw, standingHeight, 0f, dt);
                return;
            }
            previousAnchor = here;
            previousYaw = yaw;
            float distance = delta.magnitude;
            bool travel = distance > .0001f || Mathf.Abs(turn) > .06f;
            if (travel)
            {
                if (!walking || settling)
                {
                    if (!walking)
                    {
                        bool reverse = Mathf.Abs(turn) > .06f ? turn < 0f : armPose.Swing < 0f;
                        swing = reverse ? rightFoot : leftFoot;
                        stance = reverse ? leftFoot : rightFoot;
                    }
                    walking = firstStep = true;
                    settling = awaitingStamp = false;
                    stepPhase = 0f;
                    liftStart = swing.lift;
                    stepHeight = standingHeight * .023f;
                }
                walkWeight = Mathf.MoveTowards(walkWeight, 1f, dt * 6f);
            }
            else
            {
                if (!walking) return;
                if (!settling)
                {
                    settling = true;
                    stepPhase = 0f;
                    liftStart = swing.lift;
                    stepHeight = standingHeight * .012f;
                }
                walkWeight = Mathf.MoveTowards(walkWeight, 0f, dt * 2.6f);
            }

            // Match the walker's distance clock on a straight lane. Shorter
            // steps allow for sidesteps, pivots and the first half stride.
            Vector3 direction = distance > .0001f ? delta / distance : Vector3.zero;
            float aligned = Mathf.Clamp01(Vector3.Dot(direction, Facing));
            float step = (standingHeight - .16f) * .41f;
            float stride = step * Mathf.Lerp(.42f, 1f, aligned * aligned);
            float increment = settling ? dt / .205f :
                Mathf.Max(distance / stride, Mathf.Abs(turn) / 53f) * (firstStep ? 2f : 1f);
            float previous = stepPhase;
            stepPhase = Mathf.Min(1f, stepPhase + increment);
            AdvanceFoot(here, yaw, delta, turn, direction, distance, aligned, increment, previous, dt);
            swing.Apply(shape, yaw, standingHeight, walkWeight, dt);
            stance.Apply(shape, yaw, standingHeight, walkWeight, dt);
            if (!settling && aligned > .82f) OfferFootfall();
            if (stepPhase < 1f) return;

            if (settling && (stance.mark - (here + yaw * stance.rest)).sqrMagnitude < .000009f &&
                Quaternion.Angle(stance.heading, yaw) < .5f && walkWeight < .1f)
            {
                ClearStep(here, yaw);
                return;
            }
            // Strike now. A snow print waits for the rest of the sole.
            bool strike = !settling && aligned > .75f;
            if (strike && routine)
            {
                // Project the rolling contact onto the floor. In a sharp turn
                // the toe may land first, well ahead of the ankle.
                float angle = swing.tilt;
                float radius = angle > 0f ? shape.toe : -shape.heel;
                float edge = angle > 0f ? shape.tip : shape.rear;
                float offset = radius * Mathf.Cos(angle) + (edge - swing.rest.y) * Mathf.Sin(angle);
                var point = swing.shoe.position + swing.heading * Vector3.forward * offset;
                point.y = here.y;
                routine.SoundStep(point);
            }
            awaitingStamp = uniform == Uniform.Cold && strike;
            var previousSwing = swing;
            swing = stance;
            stance = previousSwing;
            stepPhase = settling ? 0f :
                Mathf.Max(0f, previous + increment - 1f) * (firstStep ? .5f : 1f);
            firstStep = false;
            liftStart = 0f;
            stepHeight = standingHeight * (settling ? .016f : .026f);
        }

        void AdvanceFoot(Vector3 here, Quaternion yaw, Vector3 delta, float turn, Vector3 direction,
            float distance, float aligned, float increment, float previous, float dt)
        {
            var target = here + yaw * swing.rest;
            var facing = yaw;
            if (!settling)
            {
                // Aim the boot at the expected landing, with room to turn while
                // the other leg passes. Re-evaluate when a route bends or stops.
                float remaining = (1f - stepPhase) / increment;
                float horizon = (firstStep ? 1.42f : 1f) / increment;
                float lead = standingHeight * (character == "Maya" ? .083f : .096f);
                lead = Mathf.Lerp(.52f * distance * horizon, lead, aligned);
                float turnLead = turn * (remaining + .42f * horizon);
                facing = distance > .0001f ?
                    Quaternion.RotateTowards(yaw, Quaternion.LookRotation(direction), Mathf.Abs(turnLead)) :
                    Quaternion.AngleAxis(turnLead, Vector3.up) * yaw;
                Vector3 pad = swing.rest;
                float sidestep = Mathf.Abs(Vector3.Dot(direction, facing * Vector3.right));
                pad.x += (pad.x > 0f ? 1f : -1f) * sidestep * standingHeight * .011f;
                float progress = aligned * (1f - Mathf.Clamp01(Mathf.Abs(turn) / dt / 140f));
                pad.x *= 1f - .24f * progress;
                pad.z = Mathf.Lerp(pad.z, standingHeight * .009f, progress);
                target = here + delta * remaining + direction * lead + facing * pad;
            }
            float smooth = Mathf.SmoothStep(0f, 1f, stepPhase);
            float blend = 1f - (1f - smooth) /
                Mathf.Max(.000001f, 1f - Mathf.SmoothStep(0f, 1f, previous));
            Vector3 move = (target - swing.mark) * blend;
            float limit = Mathf.Max(3f * dt, distance * 3.05f);
            swing.mark += move.sqrMagnitude > limit * limit ? move.normalized * limit : move;
            swing.heading = Quaternion.RotateTowards(swing.heading,
                Quaternion.Slerp(swing.heading, facing, blend), 650f * dt);
            float arch = Mathf.Sin(stepPhase * Mathf.PI);
            swing.lift = liftStart * (1f - smooth) + stepHeight * arch * arch;
        }

        bool awaitingStamp, stampLeft;
        int stampFrame, stampSerial;
        float stampLength;
        Vector3 stampPoint, stampForward;

        // Read after this actor in LateUpdate. Pauses, skipped poses, pivot
        // steps and the final shuffle do not create additional prints.
        internal bool TryFootfall(out int serial, out Vector3 point, out Vector3 direction, out bool left,
            out float length)
        {
            serial = stampSerial;
            point = stampPoint;
            direction = stampForward;
            left = stampLeft;
            length = stampLength;
            return serial != 0 && stampFrame == Time.frameCount;
        }

        void OfferFootfall()
        {
            if (!awaitingStamp || Mathf.Abs(stance.tilt) > .13f) return;
            awaitingStamp = false;
            // Length and centre offsets in mm, toe-out in degrees. These
            // measurements use the actual insulated outfit where fitted.
            (float length, float forward, float outward, float turn) print = character switch
            {
                "Amara" => (253, 60, 7, 2), "Olivia" => (251, 64, 0, 0),
                "Sofia" => (238, 55, 9, 2), "Evelyn" => (240, 56, 4, 3),
                "Ethan" => (287, 67, 8, 1), "Marcus" => (294, 65, 5, 3),
                "Daniel" => (277, 61, 8, 2), "Maya" => (246, 57, 0, 0),
                "Noah" => (275, 64, 2, 2), "Ava" => (193, 44, 0, 0),
                "Lucas" => (186, 44, 3, 4), _ => default
            };
            if (print.length <= 0f) return;
            stampLeft = stance.rest.x < 0f;
            float sign = stampLeft ? -1f : 1f;
            stampPoint = stance.shoe.position + stance.heading * new Vector3(sign * print.outward * .001f,
                0f, print.forward * .001f - stance.roll);
            stampPoint.y = Anchor.position.y;
            stampForward = stance.heading * Quaternion.AngleAxis(sign * print.turn, Vector3.up) * Vector3.forward;
            stampLength = print.length * .001f;
            stampFrame = Time.frameCount;
            stampSerial++;
        }
    }
}
