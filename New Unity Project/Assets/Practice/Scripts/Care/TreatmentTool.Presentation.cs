using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentTool
    {
        // Only the desktop proxy can interpolate to a selected contact. The XR hand always
        // stays on its physical grip, including when the user opts for ray-assisted targeting.
        internal void PresentAt(TreatmentTarget target, Vector3 direction, float dt, bool inspect,
            DinerHandFit hand = default, Vector3 displayOffset = default, float fold = 0f)
        {
            if (!Held || !Desktop || !transform.parent) return;
            var eye = transform.parent;
            Vector3 rest = inspect ? new Vector3(.09f, -.08f, .39f) : DesktopRest;
            Quaternion turn = inspect ? Quaternion.Euler(0, -80f, -4f) : Quaternion.identity;
            if (fold > 0f) turn = Quaternion.Slerp(turn, Quaternion.Euler(-61f,30f,90f), fold);
            float speed = 26f;
            if (target && direction.sqrMagnitude > .001f)
            {
                var tip = transform.InverseTransformPoint(Contact.position);
                var axis = direction.normalized;
                // The diner's reaction passes through near-vertical. Keep the
                // palm aligned to their spine as the viewing direction changes.
                bool fitted = hand.Up.sqrMagnitude > .5f;
                var rotation = Quaternion.LookRotation(axis,
                    fitted ? hand.Up : Mathf.Abs(axis.y) > .98f ? eye.forward : Vector3.up);
                if (fitted)
                {
                    rotation *= hand.Tilt;
                    // Settle by the end of the short assisted gesture.
                    speed = 38f;
                }
                var origin = target.transform.position - rotation * tip;
                if (fitted) origin += axis * hand.Inset;
                rest = eye.InverseTransformPoint(origin);
                turn = Quaternion.Inverse(eye.rotation) * rotation;
            }
            // A world-space visual adjustment can apply at rest or on approach.
            if (displayOffset.sqrMagnitude > 0f) rest += Quaternion.Inverse(eye.rotation) * displayOffset;
            float ease = 1 - Mathf.Exp(-speed * Mathf.Clamp(dt, 0, .1f));
            transform.SetLocalPositionAndRotation(Vector3.Lerp(transform.localPosition, rest, ease),
                Quaternion.Slerp(transform.localRotation, turn, ease));
        }
    }
}
