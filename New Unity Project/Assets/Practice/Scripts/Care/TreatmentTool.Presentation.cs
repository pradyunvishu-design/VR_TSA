using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentTool
    {
        // Only the desktop proxy can interpolate to a selected contact. The XR hand always
        // stays on its physical grip, including when the user opts for ray-assisted targeting.
        internal void PresentAt(TreatmentTarget target, Vector3 direction, float dt, bool inspect)
        {
            if (!Held || !Desktop || !transform.parent) return;
            var eye = transform.parent;
            Vector3 rest = inspect ? new Vector3(.09f, -.08f, .39f) : new Vector3(.245f, -.165f, .46f);
            Quaternion turn = inspect ? Quaternion.Euler(0, -80f, -4f) : Quaternion.identity;
            if (target && direction.sqrMagnitude > .001f)
            {
                var tip = transform.InverseTransformPoint(Contact.position);
                var axis = direction.normalized;
                var rotation = Quaternion.LookRotation(axis,
                    Mathf.Abs(axis.y) > .98f ? eye.forward : Vector3.up);
                rest = eye.InverseTransformPoint(target.transform.position - rotation * tip);
                turn = Quaternion.Inverse(eye.rotation) * rotation;
            }
            float ease = 1 - Mathf.Exp(-26f * Mathf.Clamp(dt, 0, .1f));
            transform.SetLocalPositionAndRotation(Vector3.Lerp(transform.localPosition, rest, ease),
                Quaternion.Slerp(transform.localRotation, turn, ease));
        }
    }
}
