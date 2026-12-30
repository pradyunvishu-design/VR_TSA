// A blank physical display and key on the existing glove. The owner supplies content and activation.
using UnityEngine;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class WristUnit : MonoBehaviour
    {
        const string Label = "Field wrist unit";
        const float Travel = .00142f;
        public static Vector2 ScreenSize => new Vector2(.042f, .026f);
        public Transform Screen { get; private set; }
        public Transform Control { get; private set; }
        public bool Valid => key && Screen && Control;

        Transform key;
        Vector3 button;

        /// <summary>Mount once per glove. Screen and control use local XY, with −Z outward.</summary>
        public static WristUnit Mount(ResponderHand hand, bool left)
        {
            if (!hand || !hand.Valid || !hand.Palm || !hand.Palm.parent) return null;
            Transform frame = hand.Palm.parent;
            Transform previous = frame.Find(Label);
            if (previous && previous.TryGetComponent(out WristUnit found)) return found;
            if (!Read(out var model)) return null;
            float sign = left ? 1f : -1f;
            // Mirror the casing alone. Keep both UI anchors right-handed on either wrist.
            var root = PersonalModel.Child(frame, Label, new Vector3(-sign * .0017f, 0f, 0f));
            var art = root.gameObject.AddComponent<WristUnit>();
            var mount = PersonalModel.Child(root, "Casing", Vector3.zero);
            mount.localScale = new Vector3(sign, 1f, 1f);
            model.Attach("Body", mount, Vector3.zero);
            art.key = PersonalModel.Child(mount, "Button travel", Vector3.zero);
            model.Attach("Key", art.key, Vector3.zero);
            var display = Vector3.Scale(model.Point("Screen"), mount.localScale);
            art.button = Vector3.Scale(model.Point("Control"), mount.localScale);
            art.Screen = PersonalModel.Child(root, "Display plane", display);
            art.Control = PersonalModel.Child(root, "Control face", art.button);
            art.Screen.localRotation = art.Control.localRotation = Quaternion.AngleAxis(90f, Vector3.right);
            return art;
        }

        /// <summary>Only animate button travel. The unit does not poll input or select an action.</summary>
        public void SetControl(float press01)
        {
            if (!Valid) return;
            Vector3 motion = Vector3.down * (Travel * (float.IsFinite(press01) ? Mathf.Clamp01(press01) : 0f));
            key.localPosition = motion;
            Control.localPosition = button + motion;
        }

        public static bool ValidatePack(out string problem)
        {
            bool ok = Read(out _);
            problem = ok ? string.Empty : "Missing PULSE wrist unit, field finish or face markers.";
            return ok;
        }

        static bool Read(out PersonalModel model) =>
            PersonalModel.Load("Wrist", out model) && model.Includes("Body") && model.Includes("Key") &&
            model.Marked("Screen") && model.Marked("Control");
    }
}
