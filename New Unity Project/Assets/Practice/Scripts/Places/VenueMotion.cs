using UnityEngine;

namespace First180.Practice
{
    /// <summary>Scenic movement only. No event state, interactions, audio, or random draws.</summary>
    public sealed class VenueMotion : MonoBehaviour
    {
        PracticeRoom room;
        float seconds;
        MovingPart train, hours, minutes, sweep;

        internal void Bind(PracticeRoom owner)
        {
            room = owner;
            foreach (var part in GetComponentsInChildren<MeshRenderer>(true))
            {
                switch (part.name)
                {
                    case "Ridge express": train = new MovingPart(part.transform); break;
                    case "Clock Hours": hours = new MovingPart(part.transform); break;
                    case "Clock Minutes": minutes = new MovingPart(part.transform); break;
                    case "Clock Seconds": sweep = new MovingPart(part.transform); break;
                }
            }
        }

        void Update()
        {
            if (!room || room.Paused || room.result != null) return;
            seconds += Time.deltaTime;
            var pivot = new Vector3(3.80f, 3.219f, -2.23f);
            hours.Rotate(pivot, Vector3.forward, -seconds / 120f);
            minutes.Rotate(pivot, Vector3.forward, -seconds * .1f);
            sweep.Rotate(pivot, Vector3.forward, -Mathf.Floor(seconds) * 6f);

            // The car spends its first twelve seconds in the station. It is behind solid
            // end screens before resetting at the opposite end of the track.
            float t = Mathf.Repeat(seconds, 48f);
            float offset = t < 12 ? 0 : t < 28 ? Mathf.SmoothStep(0, 64, (t - 12) / 16f)
                : Mathf.SmoothStep(-64, 0, (t - 28) / 20f);
            train.Move(Vector3.forward * offset);
        }

        // Imported batches share a model-space origin. Use an absolute pose each frame
        // to keep clock pivots aligned across long practice sessions.
        readonly struct MovingPart
        {
            readonly Transform part;
            readonly Vector3 position;
            readonly Quaternion rotation;
            internal MovingPart(Transform item)
            {
                part = item;
                position = item.position;
                rotation = item.rotation;
            }
            internal void Move(Vector3 delta)
            {
                if (part) part.position = position + delta;
            }
            internal void Rotate(Vector3 around, Vector3 axis, float angle)
            {
                if (!part) return;
                var delta = Quaternion.AngleAxis(angle, axis);
                part.SetPositionAndRotation(around + delta * (position - around), delta * rotation);
            }
        }
    }
}
