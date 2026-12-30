using UnityEngine;

namespace First180.Practice
{
    // At rest a labelled hand choice occupies one flat key. TreatmentTool.Grab
    // and Release set Held before changing the parent. Reuse their unmodified
    // held art and glove handling, including the desktop fallback.
    public sealed class StationGesture : MonoBehaviour
    {
        TreatmentTool owner;
        Renderer[] forms;

        internal bool Bind(TreatmentTool tool)
        {
            if (!tool || !tool.Gesture || !tool.Art) return false;
            owner = tool;
            forms = tool.Art.GetComponentsInChildren<Renderer>(true);
            OnTransformParentChanged();
            return forms.Length > 0;
        }

        void OnTransformParentChanged()
        {
            if (!owner || forms == null) return;
            foreach (var form in forms) if (form) form.forceRenderingOff = !owner.Held;
        }
    }
}
