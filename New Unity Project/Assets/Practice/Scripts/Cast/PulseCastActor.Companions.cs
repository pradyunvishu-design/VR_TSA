using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastActor
    {
        float companionPitch;

        // The standing adult and child can differ by 70 cm in eye height.
        // Use the neck for the remaining pitch while the head still nods.
        partial void AimCompanion(float elevation, Vector3 right, float speed)
        {
            if (Slot != CastRoster.FamilyHost && Slot != CastRoster.FamilyGuest) return;
            if (patient || seated || !room || !CastRoster.PublicVenue(room.scenarioId)) return;
            float goal = 0f;
            if (!room.EmergencyActive && !SpeechReduced && lookAt && localSeconds < glanceUntil &&
                localSeconds < activityEnd && (activity is VenueActivity.Listening or VenueActivity.Talking) &&
                room.CastStage)
            {
                int partner = Slot == CastRoster.FamilyHost ? CastRoster.FamilyGuest : CastRoster.FamilyHost;
                var peer = room.CastStage.BySlot(partner);
                if (peer && peer.Head == lookAt)
                {
                    float headAim = Mathf.Clamp(elevation * .6f, -14f, 16f);
                    goal = Mathf.Clamp(elevation, -28f, 28f) - headAim;
                }
            }
            // Release toward the player, a new focus or an incident without
            // snapping the neck on the first frame of the interruption.
            companionPitch = Mathf.Lerp(companionPitch, goal, goal == 0f ? speed * 1.9f : speed);
            if (Mathf.Abs(companionPitch) < .01f) return;
            var neck = Bone("Neck");
            if (neck) neck.rotation = Quaternion.AngleAxis(-companionPitch, right) * neck.rotation;
        }
    }
}
