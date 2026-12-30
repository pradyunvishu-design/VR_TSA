using UnityEngine;

namespace First180.Practice
{
    // One sample per rendered frame. Direct hand placement and accessible pointing both resolve to
    // measured sites. The caller still has to select equipment, the person and the physical location.
    internal readonly struct ToolFrame
    {
        public readonly TreatmentTarget target;
        public readonly bool pressed, secondary, assisted, secondaryVisible;
        public readonly float dt;
        public readonly Vector3 tip, axis, pinch, support;
        public readonly Quaternion orientation;
        public readonly int side;
        public readonly Ray pointer;
        public ToolFrame(TreatmentTarget target, bool pressed, bool secondary, float dt, bool assisted,
            int side = -1, Vector3 tip = default, Vector3 axis = default, Quaternion orientation = default,
            bool secondaryVisible = false, Vector3 pinch = default, Vector3 support = default, Ray pointer = default)
        {
            this.target = target;
            this.pressed = pressed;
            this.secondary = secondary;
            this.dt = float.IsFinite(dt) ? Mathf.Clamp(dt, 0, .1f) : 0;
            this.assisted = assisted;
            this.side = side;
            this.pointer = pointer;
            this.tip = tip;
            this.axis = axis;
            this.orientation = orientation;
            this.secondaryVisible = secondaryVisible;
            this.pinch = pinch;
            this.support = support;
        }
    }
}
