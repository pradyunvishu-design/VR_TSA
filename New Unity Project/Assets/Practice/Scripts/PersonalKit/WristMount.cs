// Display-only adapter. The owner selects a tracked glove and decides whether
// a shortcut is available. Turning a wrist never triggers an action.
using UnityEngine;

namespace First180.Practice
{
    internal sealed class WristMount
    {
        const string Label = "Glance frame";
        const float Settle = .18f;
        internal const float Scale = .0001f;
        internal int Width => Portrait ? 240 : 400;
        internal int Height => Portrait ? 400 : 240;
        internal WristUnit Unit { get; private set; }
        internal Transform Frame { get; private set; }
        internal bool Reading { get; private set; }
        internal bool Portrait { get; private set; }

        ResponderHand owner;
        bool leftSide;
        float elapsed;
        Vector3 origin, initialUp, initialForward;

        // Use the same left flag as ResponderHand.Mount. The unselected unit
        // stays dormant on its own hand and can be reused after a side swap.
        internal bool Bind(ResponderHand hand, bool left)
        {
            if (!hand || !hand.isActiveAndEnabled || !hand.Valid)
            {
                Release();
                return false;
            }
            // Keep a missing asset on the ordinary control path until rebind.
            if (owner == hand && leftSide == left)
            {
                if (Unit && Unit.Valid && Unit.isActiveAndEnabled && Frame) return true;
                return Hide();
            }

            Release();
            owner = hand;
            leftSide = left;
            var unit = WristUnit.Mount(hand, left);
            if (!unit || !unit.Valid) return false;
            if ((unit.Control.localPosition.x > unit.Screen.localPosition.x) != left) return false;
            Unit = unit;
            Frame = unit.Screen.Find(Label);
            if (!Frame) Frame = PersonalModel.Child(unit.Screen, Label, Vector3.zero);
            Frame.gameObject.SetActive(false);
            unit.SetControl(0f);
            unit.gameObject.SetActive(true);
            return true;
        }

        internal void Release()
        {
            Hide();
            if (Unit) Unit.gameObject.SetActive(false);
            Unit = null;
            Frame = null;
            owner = null;
            Portrait = false;
        }

        bool Hide()
        {
            elapsed = 0f;
            if (Reading)
            {
                if (Frame) Frame.gameObject.SetActive(false);
                if (Unit) Unit.SetControl(0f);
            }
            Reading = false;
            return false;
        }

        // Call after posing the gloves. Pass available=false for occupied
        // hands, active menus, procedures or lost tracking. Local -Z is out.
        internal bool Sample(Transform head, bool available, float dt)
        {
            if (!available || !head || !owner || !owner.isActiveAndEnabled || !owner.Valid ||
                !Unit || !Unit.Valid || !Unit.isActiveAndEnabled || !Frame || !(dt > 0f && dt <= .25f))
                return Hide();
            var screen = Unit.Screen;
            Vector3 delta = screen.position - head.position;
            float distance = delta.magnitude;
            if (!(distance >= (Reading ? .20f : .24f) && distance <= (Reading ? .72f : .65f) &&
                delta.y >= (Reading ? -.52f : -.44f) && delta.y <= (Reading ? .16f : .10f)))
                return Hide();

            Vector3 ray = delta / distance;
            Vector3 forward = screen.forward, up = screen.up;
            if (!(Vector3.Dot(head.forward, ray) >= (Reading ? .80f : .90f) &&
                Vector3.Dot(forward, ray) >= (Reading ? .65f : .78f)))
                return Hide();

            Vector3 viewUp = Vector3.ProjectOnPlane(head.up, ray).normalized;
            float x = Vector3.Dot(screen.right, viewUp), y = Vector3.Dot(up, viewUp);
            if (!(x * x + y * y > .25f)) return Hide();
            // Lock the quarter turn for the entire glance. Only a substantial
            // roll can dismiss it, so noise near a diagonal never flips type.
            if (Reading)
            {
                if (Vector3.Dot(Frame.up, viewUp) > .55f * Mathf.Abs(Vector3.Dot(Frame.right, viewUp)))
                    return true;
                return Hide();
            }

            if (elapsed <= 0f || (delta - origin).sqrMagnitude > .055f * .055f ||
                Vector3.Dot(initialUp, up) < .95f || Vector3.Dot(initialForward, forward) < .95f)
            {
                origin = delta;
                initialUp = up;
                initialForward = forward;
                elapsed = 0f;
            }
            elapsed += Mathf.Min(dt, .05f);
            if (elapsed < Settle) return false;

            Portrait = Mathf.Abs(x) > Mathf.Abs(y);
            float roll = Portrait ? (x > 0f ? -90f : 90f) : y < 0f ? 180f : 0f;
            Frame.localRotation = Quaternion.AngleAxis(roll, Vector3.forward);
            Reading = true;
            Frame.gameObject.SetActive(true);
            return true;
        }
    }
}
