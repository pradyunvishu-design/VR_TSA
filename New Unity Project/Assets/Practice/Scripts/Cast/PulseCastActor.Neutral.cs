using UnityEngine;

namespace First180.Practice
{
    // A small snapshot of the walker's intent. The source rig keeps its own
    // motion for fallback. Do not copy an aimed elbow between unlike bind poses.
    internal readonly struct VenueArmPose
    {
        internal readonly bool Valid, Carry, Support;
        internal readonly float Swing, Gesture;
        internal readonly Vector3? Reach;
        internal enum Load { Ordinary, Cart, Case }

        internal VenueArmPose(float swing, bool carry, Vector3? reach, bool support, float gesture)
        {
            Valid = true;
            Swing = swing;
            Carry = carry;
            Reach = reach;
            Support = support;
            Gesture = gesture;
        }
    }

    public sealed partial class ScenarioRoutine
    {
        internal VenueArmPose ReadVenueArms(PulseCastActor actor, out Transform held, out VenueArmPose.Load load)
        {
            held = null;
            load = VenueArmPose.Load.Ordinary;
            if (!forCare && lead != null && peer != null)
            {
                var errand = actor.Anchor == lead.actor ? lead : actor.Anchor == peer.actor ? peer : null;
                if (errand != null)
                {
                    held = errand.prop;
                    return errand.walker.ArmPose;
                }
            }

            int i = actor.Slot - CastRoster.FirstWitness;
            if (witnesses == null || i < 0 || i >= witnesses.Length) return default;
            var w = witnesses[i];
            if (w?.walker == null || w.walker.Actor != actor.Anchor) return default;
            if (w.delivered)
            {
                load = VenueArmPose.Load.Case;
                held = w.delivered;
            }
            else if (w.trolley && !w.noticed)
            {
                load = VenueArmPose.Load.Cart;
                held = w.trolley;
            }
            else held = w.carried;
            return w.walker.ArmPose;
        }

        // A nearby static surface can catch the second patron's item. Otherwise
        // put it at their feet, away from the person the learner needs to reach.
        // The routine meshes have no new collision or incident audio.
        Vector3 PeerLanding()
        {
            Vector3 foot = peer.mark;
            Vector3 at = peer.prop.position;
            float radius = room.scenarioId switch { 0 => .09f, 1 => .22f, 2 => .24f, _ => .14f };
            Vector3 side = Vector3.ProjectOnPlane(foot - lead.mark, Vector3.up).normalized;
            if (side.sqrMagnitude < .01f) side = peer.walker.Facing;
            Vector3 reach = Vector3.ClampMagnitude(Vector3.ProjectOnPlane(at - foot, Vector3.up), .64f);
            Vector3 spot = foot + reach;
            // One support under the centre and four corners. Never use a person,
            // trigger, narrow railing or movable object as a shelf.
            if (Support(spot, out var top) && top.point.y > foot.y + .53f)
            {
                bool wide = true;
                for (int i = 0; i < 4; i++)
                {
                    var corner = spot + new Vector3(i < 2 ? radius : -radius, 0f, (i & 1) == 0 ? radius : -radius);
                    if (!Support(corner, out var edge) || edge.collider != top.collider ||
                        Mathf.Abs(edge.point.y - top.point.y) > .012f) { wide = false; break; }
                }
                if (wide) return top.point + Vector3.up * peer.halfHeight;
            }
            // Stay close to the owner's feet with room for the largest package.
            return foot + side * (.27f + radius) + Vector3.up * peer.halfHeight;

            bool Support(Vector3 position, out RaycastHit hit)
            {
                position.y = Mathf.Min(at.y + .03f, foot.y + 1.42f);
                return Physics.Raycast(position, Vector3.down, out hit, 1.5f, ~0, QueryTriggerInteraction.Ignore)
                    && hit.normal.y > .97f && !hit.rigidbody && !hit.collider.GetComponentInParent<PracticePatient>()
                    && !hit.collider.GetComponentInParent<CrowdBystander>();
            }
        }
    }

    public sealed partial class PulseCastActor
    {
        readonly struct VenueArm
        {
            internal readonly Transform upper, elbow, wrist, marker;
            internal readonly Quaternion align;
            internal readonly float span;
            readonly Quaternion shoulderRest, elbowRest, wristRest;

            internal VenueArm(Transform arm, Transform middle, Transform hand, Transform point, Vector3 inward)
            {
                upper = arm;
                elbow = middle;
                wrist = hand;
                marker = point;
                shoulderRest = arm.localRotation;
                elbowRest = middle.localRotation;
                wristRest = hand.localRotation;
                Vector3 direction = point.position - hand.position;
                span = direction.magnitude * .72f;
                align = Quaternion.Inverse(Quaternion.LookRotation(direction, inward)) * hand.rotation;
            }

            internal void Restore()
            {
                upper.localRotation = shoulderRest;
                elbow.localRotation = elbowRest;
                wrist.localRotation = wristRest;
            }

            internal void RelaxTwist(float weight)
            {
                // Converge on the same bind rotations used for the full reach.
                upper.localRotation = Quaternion.Slerp(upper.localRotation, shoulderRest, weight);
                elbow.localRotation = Quaternion.Slerp(elbow.localRotation, elbowRest, weight);
                wrist.localRotation = Quaternion.Slerp(wrist.localRotation, wristRest, weight);
            }

            internal Vector3 Palm => Vector3.Lerp(wrist.position, marker.position, .72f);
        }

        VenueArm venueLeft, venueRight;
        VenueArmPose armPose;
        VenueArmPose.Load handLoad;
        Transform heldItem, sandwich;
        Quaternion initialFacing, headAlignment, cupTilt;
        Vector3 acrossBody, pickupAnchor, mealPosition;
        float tableHeight, tableDistance, pickupTime, liftTime, reachAmount, shelfWeight, mapLift, breadFall;
        bool atCounter, holdingMeal, followingBread;
        float shoulderSwing, forearmSwing;
        Vector3 breadStart;

        void CaptureVenueArms()
        {
            if (Member.Infant) return;
            var arm = Bone("UpperArm_L");
            var tip = Bone("ColdHandTarget");
            var grip = Bone("GripTarget_R");
            if (!tip || !grip) return; // Older models keep their original motion.
            Vector3 across = (rightUpperArm.position - arm.position).normalized;
            if (Vector3.Cross(tip.position - leftHand.position, across).sqrMagnitude < .00001f ||
                Vector3.Cross(grip.position - rightHand.position, across).sqrMagnitude < .00001f) return;
            venueLeft = new VenueArm(arm, Bone("Forearm_L"), leftHand, tip, across);
            venueRight = new VenueArm(rightUpperArm, rightForearm, rightHand, grip, -across);
            headAlignment = Quaternion.Inverse(Quaternion.LookRotation(Facing)) * head.rotation;
        }

        void RetargetVenueArms(float dt)
        {
            companionArms = false;
            armPose = default;
            holdingMeal = false;
            cupTilt = Quaternion.identity;
            mapLift = 0f;
            if (seated || !venueRight.marker || !venueLeft.marker || (patient && room.EmergencyActive)) return;

            Transform item = null;
            handLoad = VenueArmPose.Load.Ordinary;
            if (GalleryWalk != null) armPose = GalleryWalk.ArmPose;
            else if (routine) armPose = routine.ReadVenueArms(this, out item, out handLoad);
            if (!armPose.Valid)
            {
                // The third assessed person stays on their mark without a
                // walker. Preserve their authored idle swing until onset.
                if (!routine || !patient || patient.patientId != 3 - CastRoster.OtherErrand(room.scenarioId))
                    return;
                float swing = Vector3.Dot((rightForearm.position - rightUpperArm.position).normalized -
                    (venueLeft.elbow.position - venueLeft.upper.position).normalized, Facing) / .76f;
                armPose = new VenueArmPose(Mathf.Clamp(swing, -.25f, .25f), false, null, false, 0f);
            }
            if (item != heldItem)
            {
                heldItem = item;
                sandwich = item && room.scenarioId == 1 && handLoad == VenueArmPose.Load.Ordinary
                    ? item.Find("Sandwich") : null;
                followingBread = false;
                atCounter = false;
            }

            Vector3 front = Facing;
            acrossBody = Vector3.Cross(Vector3.up, front);
            if (Vector3.Dot(acrossBody, rightUpperArm.position - venueLeft.upper.position) < 0f)
                acrossBody = -acrossBody;

            Vector3 centre = chest.position;
            UpdatePickup(dt, front);
            // Tangents of measured shoulder splay on both mesh levels, including
            // the puffer and vest. Keep each elbow outside its own sleeve.
            float splay = character switch
            {
                "Evelyn" => .55f, "Noah" => .47f, "Sofia" => .38f, "Amara" => .39f,
                "Daniel" => .33f, "Ethan" or "Olivia" => .31f, "Marcus" => .34f, _ => .39f
            };
            // Keep the distance-driven cadence. Let a relaxed elbow trail its
            // shoulder a little, especially as a walker stops at a counter.
            shoulderSwing = Mathf.Lerp(shoulderSwing, armPose.Swing, 1f - Mathf.Exp(-24f * dt));
            forearmSwing = Mathf.Lerp(forearmSwing, shoulderSwing, 1f - Mathf.Exp(-16f * dt));
            PlaceCompanionArms(dt, front, splay, ref companionArms);
            if (companionArms) return;
            PlaceVenueArm(venueLeft, -1f, centre, front, splay);
            PlaceVenueArm(venueRight, 1f, centre, front, splay);
        }

        partial void PlaceCompanionArms(float dt, Vector3 front, float splay, ref bool placed);

        void UpdatePickup(float dt, Vector3 front)
        {
            // Match Errand's .68 s approach and .40 s lift. Hold the object
            // above the ledge until the actor has taken a step away from it.
            bool collecting = armPose.Reach.HasValue;
            if (collecting)
            {
                if (!atCounter)
                {
                    initialFacing = heldItem ? heldItem.rotation : Quaternion.identity;
                    pickupAnchor = Anchor.position;
                    pickupTime = 0f;
                    var delta = armPose.Reach.Value - pickupAnchor;
                    tableHeight = armPose.Reach.Value.y;
                    tableDistance = Vector3.ProjectOnPlane(delta, Vector3.up).magnitude;
                }
                atCounter = true;
                pickupTime += dt;
                liftTime = 0f;
                shelfWeight = 1f;
            }
            else if (atCounter)
            {
                liftTime += dt;
                shelfWeight = 1f - Ease((Vector3.Distance(pickupAnchor, Anchor.position) - .12f) / .42f);
                if (!armPose.Carry || (liftTime >= .4f && shelfWeight <= 0f)) atCounter = false;
            }
            reachAmount = !atCounter ? 0f : collecting ? Ease((pickupTime - .29f) / .39f) : 1f - Ease(liftTime / .4f);
            if (reachAmount <= 0f) return;

            float drop = rightUpperArm.position.y - tableHeight;
            float curve = 98f * (drop - .242f) + 85f * (tableDistance - .445f) - (room.scenarioId == 4 ? 6f : 0f);
            float lean = Mathf.Clamp(curve, 0f, 38f) * reachAmount;
            if (lean <= 0f) return;
            var a = Bone("Thigh_L");
            var b = Bone("Thigh_R");
            var l = a.rotation;
            var r = b.rotation;
            hips.rotation = Quaternion.AngleAxis(lean, Vector3.Cross(Vector3.up, front)) * hips.rotation;
            a.rotation = l;
            b.rotation = r;
        }

        static float Ease(float t) => Mathf.SmoothStep(0f, 1f, t);

        void PlaceVenueArm(VenueArm arm, float sign, Vector3 centre, Vector3 front, float splay)
        {
            arm.Restore();
            Vector3 outward = acrossBody * sign;
            bool gripping = sign > 0f || armPose.Support;
            bool collecting = armPose.Reach.HasValue;
            bool lifting = atCounter && !collecting;
            float blend = collecting ? Ease(pickupTime / .29f) :
                lifting && !gripping ? Ease((.40f - liftTime) / .24f) : 1f;
            if ((!atCounter && (!gripping || !armPose.Carry)) || blend < 1f)
            {
                float swing = sign * shoulderSwing;
                float lower = sign * forearmSwing;
                float talk = sign < 0f ? armPose.Gesture : 0f;
                Aim(arm.upper, arm.elbow, Vector3.down + outward * splay +
                    front * (.52f * talk + .38f * swing), 1f);
                Aim(arm.elbow, arm.wrist, Vector3.down * (1f - talk) + front *
                    (.15f + .95f * talk + .30f * lower + .07f * Mathf.Max(0f, lower)) + outward * .022f, 1f);
                if (!atCounter || blend < .0001f) return;
            }

            float h = standingHeight;
            int id = room.scenarioId;
            Vector3 up = Vector3.up;
            Vector3 pole = outward * .94f - up + front * .29f;
            Vector3 palm, fingers, normal;
            if (handLoad == VenueArmPose.Load.Case)
            {
                palm = centre + front * (h * .198f) + outward * .282f + up * (h * .003f);
                fingers = front - outward * .22f;
                normal = up;
            }
            else if (handLoad == VenueArmPose.Load.Cart)
            {
                palm = centre + front * (h * .213f) + outward * .155f - up * (h * .106f);
                fingers = front - up * .46f;
                normal = -up;
            }
            else if (id == 2)
            {
                // The parcel has recessed sides, 148.5 mm from its centre.
                palm = centre + front * (h * .235f) + outward * (.1485f + h * .0097f) - up * (h * .065f);
                fingers = front - outward * .066f - up * .06f;
                normal = -outward;
            }
            else if (id == 1 || id == 4)
            {
                palm = centre + front * (h * .212f) + outward * (id == 1 ? .109f : .077f) - up * (h * .048f);
                fingers = front * .74f - outward * .66f - up * .014f;
                normal = up;
            }
            else if (id == 0)
            {
                palm = centre + front * (h * .213f) + outward * .188f - up * (h * .044f);
                fingers = front - outward * .063f + up * .16f;
                normal = -outward;
            }
            else
            {
                palm = centre + front * (h * .213f) + outward * .185f - up * (h * .059f);
                fingers = front * .68f - outward * .72f + up * .057f;
                normal = up;
            }

            float rim = float.NegativeInfinity;
            if (atCounter)
            {
                float half = id switch { 0 => .053f, 1 => .026f, 2 => .165f, 3 => .017f, _ => .008f };
                float surface = tableHeight - half;
                rim = surface;
                Vector3 item = Anchor.position + front * tableDistance;
                item.y = tableHeight;
                Vector3 raised = centre + front * .212f + outward * (h * .18f) - up * .014f;
                raised.y = Mathf.Max(raised.y, item.y + .104f);
                float t = lifting && !gripping ? Ease((.17f - liftTime) / .17f) : reachAmount;
                if (lifting && gripping)
                {
                    rim -= .018f * (1f - t) * (1f - t) + .55f * (1f - shelfWeight);
                    float min = id switch { 0 => .122f, 1 => .101f, 2 => .195f, 3 => .087f, _ => .10f };
                    palm.y = Mathf.Lerp(palm.y, Mathf.Max(palm.y, surface + min), shelfWeight);
                }
                else
                {
                    pole = Vector3.Lerp(outward * 1.5f - up * .92f - front * .78f, pole, t);
                    rim -= .35f * (1f - Ease(2f * t));
                }

                if (!gripping)
                {
                    fingers = Vector3.Lerp(front * .70f + up * .68f, front + acrossBody * .12f - up * .08f, t);
                    palm = Vector3.Lerp(raised, item + outward * .24f - front * .061f + up * .036f, t);
                    normal = Vector3.Lerp(-outward, -up, t);
                }
                else
                {
                    if (collecting)
                    {
                        palm = raised;
                        fingers = front * .70f + up * .68f;
                        normal = -outward;
                    }
                    float span = id switch
                    {
                        0 => .057f, 1 => .171f, 2 => .1485f + h * .0097f, 3 => .026f, _ => .071f
                    };
                    var pickup = item + outward * span - PickupOffset(id, front);
                    Vector3 down = id == 4 ? front * .88f - outward * .38f - up * .36f :
                        front - outward * (id == 3 ? .32f : .045f) - up * (id == 2 ? .19f : .75f);
                    float arc = Mathf.Sin(t * Mathf.PI);
                    palm = Vector3.Lerp(palm, pickup, t) + up * (arc * (lifting ? .056f : .048f));
                    if (collecting && id == 3) palm += outward * (arc * .036f);
                    if (lifting && (id == 1 || id == 4)) palm += outward * (arc * (id == 1 ? .053f : .060f));
                    fingers = Vector3.Lerp(fingers.normalized, down.normalized, t);
                    normal = id == 4 ? Vector3.Lerp(normal, -up, t) - outward * arc :
                        Vector3.Lerp(normal, -outward, t);
                }
            }
            AimPalm(arm, palm, fingers, normal, pole, blend, rim);
        }

        Vector3 PickupOffset(int id, Vector3 front)
        {
            float y = id switch
            {
                0 => .030f, 1 => .066f, 2 => -.012f, 3 => .065f,
                _ => .037f + Mathf.Clamp((standingHeight - 1.7f) * .05f, 0f, .006f)
            };
            return front * (id == 0 ? .031f : .011f) - Vector3.up * y;
        }

        void AimPalm(VenueArm arm, Vector3 palm, Vector3 fingers, Vector3 normal, Vector3 pole,
            float blend = 1f, float rim = float.NegativeInfinity)
        {
            if (Vector3.Cross(fingers, normal).sqrMagnitude < .00001f) return;
            var frame = Quaternion.LookRotation(fingers, normal);
            if (blend < 1f)
            {
                var current = arm.wrist.rotation * Quaternion.Inverse(arm.align);
                frame = Quaternion.Slerp(current, frame, blend);
                palm = Vector3.Lerp(arm.Palm, palm, blend) - Facing * (.062f * Mathf.Sin(blend * Mathf.PI));
                arm.RelaxTwist(blend);
            }
            Vector3 goal = palm - frame * Vector3.forward * arm.span;
            if (blend >= 1f && !float.IsNegativeInfinity(rim))
                pole = AboveCounter(arm, goal, pole, rim + standingHeight * .051f);
            Reach(arm.upper, arm.elbow, arm.wrist, goal, pole, Mathf.Min(1f, blend * 8f));
            arm.wrist.rotation = frame * arm.align;
        }

        // Elbow positions form a circle perpendicular to the shoulder-wrist
        // line. Select the nearest bend on the actor's side above the worktop.
        static Vector3 AboveCounter(VenueArm arm, Vector3 goal, Vector3 preferred, float minimum)
        {
            Vector3 origin = arm.upper.position;
            float a = Vector3.Distance(origin, arm.elbow.position);
            float b = Vector3.Distance(arm.elbow.position, arm.wrist.position);
            Vector3 delta = goal - origin;
            Vector3 axis = delta.normalized;
            Vector3 up = Vector3.ProjectOnPlane(Vector3.up, axis);
            if (up.sqrMagnitude <= .0025f || a < .001f || b < .001f) return preferred;
            float d = Mathf.Clamp(delta.magnitude, Mathf.Abs(a - b) + .001f, (a + b) * .985f);
            float along = (a * a - b * b + d * d) / (2f * d);
            float radius = Mathf.Sqrt(Mathf.Max(0f, a * a - along * along));
            float centre = origin.y + axis.y * along;
            if (radius < .0001f || centre +
                Vector3.ProjectOnPlane(preferred, axis).normalized.y * radius >= minimum) return preferred;
            up.Normalize();
            Vector3 flat = Vector3.Cross(axis, up);
            if (Vector3.Dot(flat, preferred) < 0f) flat = -flat;
            float k = Mathf.Clamp((minimum - centre) / (radius * up.y), -1f, 1f);
            return up * k + flat * Mathf.Sqrt(Mathf.Max(0f, 1f - k * k));
        }

        // Centimetre-scale positions from the seven neutral lip patches. Read
        // only for the two adult meal gestures, never for diagnosis or scoring.
        Vector3 MouthPoint(Vector3 front, Quaternion pitch)
        {
            Vector2 offset = character switch
            {
                "Amara" => new Vector2(.138f, .011f), "Olivia" => new Vector2(.131f, .011f),
                "Sofia" => new Vector2(.126f, .010f), "Evelyn" => new Vector2(.127f, .011f),
                "Ethan" => new Vector2(.131f, .002f), "Marcus" => new Vector2(.135f, 0f),
                _ => new Vector2(.127f, -.001f)
            };
            return head.position + pitch * (front * offset.x + Vector3.up * offset.y);
        }

        bool AnimateHeldItem(float t, float weight)
        {
            if (!armPose.Valid || !armPose.Carry || !heldItem || atCounter) return false;
            // The pickup reach can still be fading as the helper begins to walk.
            if (handLoad == VenueArmPose.Load.Case) return activity == VenueActivity.Working;
            if (handLoad != VenueArmPose.Load.Ordinary) return false;
            Vector3 up = Vector3.up;
            Vector3 front = Facing;
            Vector3 right = acrossBody;
            Vector3 bend = Vector3.Cross(up, front);
            float seconds = Mathf.Max(0f, Mathf.Min(t, activityEnd - localSeconds));
            if (room.scenarioId == 4 && activity == VenueActivity.Reading)
            {
                mapLift = Ease(seconds / .6f);
                head.rotation = Quaternion.AngleAxis(19f * weight, bend) * head.rotation;
                RaiseMapHand(venueLeft, -right);
                RaiseMapHand(venueRight, right);
                return true;
            }

            bool drink = room.scenarioId == 0 && activity == VenueActivity.Drinking;
            if (!drink && !(room.scenarioId == 1 && activity == VenueActivity.Eating && sandwich)) return false;
            float raise = Ease(seconds / (drink ? .66f : .86f));
            var pitch = Quaternion.AngleAxis((drink ? -6f : 5f) * raise, bend);
            head.rotation = Quaternion.Slerp(head.rotation, pitch * Quaternion.LookRotation(front) * headAlignment, raise);
            Vector3 lips = MouthPoint(front, pitch);
            Vector3 rest = venueRight.Palm;
            Vector3 pole = right * .94f - up + front * .29f;
            if (drink)
            {
                cupTilt = Quaternion.AngleAxis(-13f * raise, bend);
                Vector3 cup = lips + front * .065f + right * .016f - up * .043f;
                Vector3 grasp = cup + right * .057f + front * .021f - up * .005f;
                AimPalm(venueRight, Vector3.Lerp(rest, grasp, raise),
                    front - right * .063f + up * (.16f + .62f * raise), -right, pole);
                return true;
            }

            // The left palm supports a level tray. Bring the other hand around
            // the rim, pick up only the sandwich, then reverse on the way down.
            float slide = Ease(seconds / .135f);
            float arc = Ease((seconds - .135f) / .15f);
            float graspFood = Ease((seconds - .285f) / .175f);
            float bite = Ease((seconds - .46f) / .42f);
            float turn = Ease(bite / .48f);
            Vector3 tray = venueLeft.Palm + right * .109f + up * .038f;
            Vector3 mouth = lips + front * .079f + right * .022f - up * .001f;
            mealPosition = Vector3.Lerp(tray + up * .029f, mouth, bite)
                + (up * .042f + front * .030f) * Mathf.Sin(Mathf.PI * bite);
            Vector3 target = Vector3.Lerp(rest, tray + right * .24f - up * .066f, slide);
            target = Vector3.Lerp(target, tray + right * .238f + up * .108f, arc);
            Vector3 handle = Vector3.Lerp(right * .045f - front * .020f + up * .040f,
                right * .073f - front * .024f, turn);
            target = Vector3.Lerp(target, mealPosition + handle, graspFood);
            Vector3 fingers = Vector3.Lerp((front * .74f - right * .66f - up * .014f).normalized, front, slide);
            fingers = Vector3.Lerp(fingers, (front - right * .08f + up * .17f).normalized, turn);
            Vector3 normal = Vector3.Lerp(up * Mathf.Cos(arc * 2.42f) - right * Mathf.Sin(arc * 2.42f), -right, turn);
            AimPalm(venueRight, target, fingers, normal, pole);
            holdingMeal = true;
            return true;

            void RaiseMapHand(VenueArm arm, Vector3 outward)
            {
                Vector3 point = arm.Palm + (up * .118f - front * .021f) * mapLift;
                Vector3 tips = front * .74f - outward * .66f + up * (.25f * mapLift - .014f);
                AimPalm(arm, point, tips, up, outward * .94f - up + front * .29f);
            }
        }

        Transform handleBar, postA, postB;
        Quaternion cupRest;
        bool tipped;

        void AlignVenueProp(float dt)
        {
            if (sandwich && !holdingMeal && followingBread)
            {
                // An incident can interrupt a bite. Let the loose item settle
                // with the released tray, without retaining either arm.
                if (breadFall <= 0f) breadStart = sandwich.localPosition;
                breadFall = Mathf.Min(1f, breadFall + dt / .24f);
                sandwich.localPosition = Vector3.Lerp(breadStart, Vector3.up * .029f, breadFall * breadFall);
                followingBread = breadFall < 1f;
            }

            if (!heldItem) return;
            if (!armPose.Valid || !armPose.Carry)
            {
                if (tipped)
                {
                    heldItem.rotation = Quaternion.RotateTowards(heldItem.rotation, cupRest, 130f * dt);
                    if (Quaternion.Angle(heldItem.rotation, cupRest) < .05f) tipped = false;
                }
                return;
            }

            Vector3 front = Facing;
            Vector3 up = Vector3.up;
            Vector3 centre = venueRight.Palm;
            if (armPose.Support) centre = (centre + venueLeft.Palm) * .5f;
            var rotation = Quaternion.LookRotation(front);
            if (handLoad == VenueArmPose.Load.Case)
            {
                // The closed case's pivot is on its base, not at its centre.
                heldItem.SetPositionAndRotation(centre + front * .119f + up * .018f, rotation);
                return;
            }
            if (handLoad == VenueArmPose.Load.Cart)
            {
                FitTrolley(centre, rotation);
                return;
            }

            int id = room.scenarioId;
            Vector3 offset = id switch
            {
                0 => -acrossBody * .057f - front * .021f + up * .005f,
                1 => up * .038f, 2 => up * .045f, 3 => up * .023f, _ => up * .019f
            };
            if (reachAmount > 0f)
            {
                Vector3 start = PickupOffset(id, front);
                if (!armPose.Support) start -= acrossBody * (id == 0 ? .057f : .026f);
                offset = Vector3.Lerp(offset, start, reachAmount);
                rotation = Quaternion.Slerp(rotation, initialFacing, reachAmount);
            }
            if (id == 0)
            {
                cupRest = rotation;
                tipped = activity == VenueActivity.Drinking;
                rotation = cupTilt * rotation;
            }
            if (id == 4 && mapLift > 0f)
                rotation = Quaternion.AngleAxis(-14f * mapLift, Vector3.Cross(up, front)) * rotation;
            if (holdingMeal)
                centre = venueLeft.Palm + acrossBody * .109f;
            heldItem.SetPositionAndRotation(centre + offset, rotation);
            if (holdingMeal && sandwich)
            {
                sandwich.position = mealPosition;
                followingBread = true;
                breadFall = 0f;
            }
        }

        void FitTrolley(Vector3 centre, Quaternion rotation)
        {
            // Extend the two uprights only. Scaling the entire trolley stretches
            // its casters, carton and platform whenever a taller worker pushes.
            if (!handleBar || handleBar.parent != heldItem)
            {
                handleBar = heldItem.Find("Grip");
                postA = postB = null;
                for (int i = 0; i < heldItem.childCount; i++)
                {
                    var child = heldItem.GetChild(i);
                    if (child.name != "Handle upright") continue;
                    if (!postA) postA = child;
                    else postB = child;
                }
            }
            if (!handleBar || !postA || !postB) return;
            float height = Mathf.Clamp(centre.y - Anchor.position.y - .039f, .69f, 1.12f);
            heldItem.localScale = Vector3.one;
            Vector3 basePoint = centre + Facing * .003f;
            basePoint.y = Anchor.position.y;
            heldItem.SetPositionAndRotation(basePoint, rotation);
            handleBar.localPosition = Vector3.up * height;
            SetPost(postA, height);
            SetPost(postB, height);

            static void SetPost(Transform post, float top)
            {
                Vector3 p = post.localPosition;
                p.y = (top + .14f) * .5f;
                post.localPosition = p;
                post.localScale = new Vector3(.033f, top - .12f, .033f);
            }
        }
    }
}
