using UnityEngine;

namespace First180.Practice
{
    // A witness's handset is a visual under their own model. RoomTalk owns
    // the simulated connection and the learner's equipment remains separate.
    public sealed partial class PulseCastActor
    {
        CrowdBystander phoneCaller;
        FieldInstrument witnessPhone;
        bool phoneAttempted, phoneRaised, phoneConnected;

        bool OnCall => activity == VenueActivity.Phone && localSeconds < activityEnd &&
            !patient && !seated && Member != null && Member.Adult &&
            room && room.EmergencyActive && room.Talk && room.Talk.isActiveAndEnabled &&
            room.Talk.CanCommunicate && phoneCaller && phoneCaller.isActiveAndEnabled &&
            phoneCaller.Cast == this && phoneCaller.Response?.Duty == WitnessDuty.Call;

        bool CallerVisible => Showing(nearView) || Showing(distanceView);
        static bool Showing(SkinnedMeshRenderer view) => view && view.enabled &&
            view.gameObject.activeInHierarchy && !view.forceRenderingOff && view.isVisible;

        // Run before pause and distance throttling. Neither may leave a stale
        // handset on screen after the assigned witness changes task.
        void CheckWitnessPhone()
        {
            phoneRaised = false;
            if (witnessPhone && witnessPhone.gameObject.activeSelf && (!OnCall || !CallerVisible))
                StowWitnessPhone();
        }

        void OnDisable() => StowWitnessPhone();

        void StowWitnessPhone()
        {
            phoneRaised = false;
            if (!witnessPhone || !witnessPhone.gameObject.activeSelf) return;
            if (phoneConnected) witnessPhone.SetCallActive(false);
            phoneConnected = false;
            witnessPhone.gameObject.SetActive(false);
        }

        // Lateral distance from Head to palm and palm-to-handset depth in
        // metres. Measurements include the largest hair and headwear envelope.
        Vector2 PhoneFit => character switch
        {
            "Amara" => new Vector2(.147f, .0185f),
            "Sofia" => new Vector2(.135f, .0185f),
            "Olivia" => new Vector2(.163f, .0185f),
            "Evelyn" => new Vector2(.148f, .0185f),
            "Ethan" => new Vector2(.138f, .0205f),
            "Marcus" => new Vector2(.139f, .0205f),
            "Daniel" => new Vector2(.137f, .0205f),
            _ => new Vector2(.163f, .0205f)
        };

        bool AnimateWitnessPhone(float t)
        {
            if (!venueRight.marker) return false;
            if (!phoneCaller && Anchor) phoneCaller = Anchor.GetComponent<CrowdBystander>();
            if (!OnCall || !armPose.Valid || heldItem || armPose.Carry || armPose.Reach.HasValue) return true;

            // Reverse the same path near release. Show the device once the
            // palm clears the pocket on the way up and tuck it away on return.
            float seconds = Mathf.Max(0f, Mathf.Min(t, activityEnd - localSeconds));
            phoneRaised = seconds >= .12f;
            float lift = Ease(seconds / .67f);
            float listen = Ease((seconds - .62f) / .62f);
            Vector3 front = Facing;
            Vector3 right = acrossBody;
            Vector3 up = Vector3.up;
            var glance = Quaternion.AngleAxis(14f * (1f - listen), Vector3.Cross(up, front));
            var gaze = glance * Quaternion.LookRotation(front, up) * headAlignment;
            head.rotation = Quaternion.Slerp(head.rotation, gaze, Ease(seconds / .58f));

            Vector3 read = chest.position + right * .209f + front * .304f + up * .019f;
            Vector3 ear = head.position + right * PhoneFit.x + front * .091f - up * .016f;
            Vector3 palm = Vector3.Lerp(read, ear, listen) +
                (front * .068f + right * .045f) * Mathf.Sin(Mathf.PI * listen);
            float pocket = .052f * Mathf.Sin(Mathf.PI * Ease(seconds / .47f));
            palm = Vector3.Lerp(venueRight.Palm, palm, lift) + right * (.040f * Mathf.Sin(Mathf.PI * lift) + pocket);
            Vector3 fingers = Vector3.Lerp((front * .72f + up * .68f - right * .10f).normalized,
                (up - front * .53f).normalized, listen);
            Vector3 normal = Vector3.Lerp((-right * .71f - front * .41f + up * .40f).normalized, -right, listen);
            Vector3 elbow = Vector3.Lerp(right * 1.3f - up + front * .64f,
                right * .82f - up + front * .65f, listen);
            var rest = rightHand.rotation * Quaternion.Inverse(venueRight.align);
            // Delay the wrist turn just enough to clear a thick jacket cuff
            // when a call starts on the back swing of a stride.
            float turn = lift - .08f * Mathf.Sin(Mathf.PI * lift);
            var frame = Quaternion.Slerp(rest, Quaternion.LookRotation(fingers, normal), turn);
            Reach(rightUpperArm, rightForearm, rightHand, palm - frame * Vector3.forward * venueRight.span,
                elbow, Mathf.Min(lift * 8f, 1f));
            rightHand.rotation = frame * venueRight.align;
            return true;
        }

        // Follow the final wrist after the normal torso clearance pass.
        void AlignWitnessPhone()
        {
            if (!phoneRaised || !CallerVisible)
            {
                if (witnessPhone) StowWitnessPhone();
                return;
            }
            if (!phoneAttempted)
            {
                phoneAttempted = true;
                witnessPhone = FieldInstrument.Create("call", transform);
            }
            if (!witnessPhone) return;
            var frame = rightHand.rotation * Quaternion.Inverse(venueRight.align);
            var position = venueRight.Palm + frame * new Vector3(0f, PhoneFit.y, .042f);
            witnessPhone.transform.SetPositionAndRotation(position, frame);
            bool connected = room.encounter.Has("call");
            if (connected != phoneConnected)
            {
                witnessPhone.SetCallActive(connected);
                phoneConnected = connected;
            }
            if (!witnessPhone.gameObject.activeSelf) witnessPhone.gameObject.SetActive(true);
        }
    }
}
