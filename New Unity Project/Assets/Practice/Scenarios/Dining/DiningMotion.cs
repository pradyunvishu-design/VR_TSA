using UnityEngine;

namespace First180.Practice
{
    internal static class DiningMotion
    {
        public const float RollSeconds = 1.04f;

        public static Vector3 Transfer(Vector3 from, Vector3 to, float t, float lift)
        {
            if (lift <= 0f) return Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, t));
            // Clear the lip before moving across the adjacent tray stack.
            var pose = Vector3.Lerp(from, to, Mathf.SmoothStep(0f, 1f, (t - .26f) / .61f));
            float apex = Mathf.Max(from.y, to.y) + lift;
            pose.y = t < .38f ? Mathf.SmoothStep(from.y, apex, t / .38f)
                : Mathf.SmoothStep(apex, to.y, (t - .65f) / .35f);
            return pose;
        }

        public static Vector3 Spill(float time, float distance, float height)
        {
            float t = Mathf.Clamp01(time / RollSeconds);
            float x = distance * t * (2f - t);
            // Hop over the rim, rebound once, then roll to rest on the terrazzo.
            const float floor = .045f, contact = .21f, bounce = .104f;
            float y = floor;
            if (time < contact)
                y = Mathf.Lerp(height, floor, time / contact) + 4.905f * time * (contact - time);
            else if (time < contact + bounce)
                y += 4.905f * (time - contact) * (contact + bounce - time);
            return new Vector3(x, y - height, 0f);
        }
    }
}
