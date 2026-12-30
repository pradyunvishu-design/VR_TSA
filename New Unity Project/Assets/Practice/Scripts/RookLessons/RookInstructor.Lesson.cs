using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        internal TechniqueFrame Demonstrate(Encounter run, bool blocked) =>
            TechniqueFrame.For(run, blocked, held ? held.actionId : null, injector.State,
                SupportEngaged, pressure.Phase, band.Phase, recovery.Wrapped, recovery.Sealed, trail.Step);
    }

    public partial class RookInstructor
    {
        RawImage example;
        TechniqueFrame displayed;

        void ShowTechnique(bool visible)
        {
            var current = !visible || !room || !care || session.certification ? default :
                care.Demonstrate(room.encounter, !room.EmergencyActive || room.SelectingPatient ||
                    room.SelectingCondition || room.Suspended);
            if (current.Clip == displayed.Clip && current.Index == displayed.Index) return;
            displayed = current;
            Texture2D atlas = null;
            Rect sample = default;
            bool open = current.Valid && RookLessons.TryFrame(current.Clip, current.Index, out atlas, out sample);
            if (open)
            {
                if (!example)
                {
                    example = Element("Live technique", card, 8, 8, 224, 176).gameObject.AddComponent<RawImage>();
                    example.raycastTarget = false;
                }
                example.texture = atlas;
                example.uvRect = sample;
            }
            if (example) example.enabled = open;
            portrait.enabled = !open;
            // Keep the same hit rectangle for the instructor and the example. No second
            // floating panel across the patient, hand target or conversation controls.
            card.sizeDelta = new Vector2(760, open ? 192 : 134);
            if (spatial) ((RectTransform)canvas.transform).sizeDelta = card.sizeDelta;
            float inset = open ? 248 : 142;
            title.rectTransform.anchoredPosition = new Vector2(inset, open ? 147 : 98);
            title.rectTransform.sizeDelta = new Vector2(745 - inset, 26);
            caption.rectTransform.anchoredPosition = new Vector2(inset, 9);
            caption.rectTransform.sizeDelta = new Vector2(745 - inset, open ? 134 : 84);
        }
    }
}
