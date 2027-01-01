using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        readonly TreatmentSkill skill = new TreatmentSkill();

        public TreatmentSkill Skill
        {
            get
            {
                if (!held || held.actionId != skill.Action || !room || room.Suspended ||
                    !room.EmergencyActive || room.result != null || room.encounter == null || room.encounter.SelectedPatient < 0)
                    skill.Hide();
                return skill;
            }
        }

        void SkillInput(in ToolFrame frame) =>
            skill.ObserveInput(held.Desktop ? "Desktop" : frame.assisted ? "VR assisted" : "VR");

        void ShowAim(in ToolFrame frame, string label, float value, float travel, float threshold)
        {
            SkillInput(frame);
            bool onSite = frame.target && frame.target.patientId == room.encounter.SelectedPatient &&
                frame.target.Accepts(held.actionId);
            skill.Display(held.actionId, label, value, travel, threshold, onSite);
        }

        // Measure the ray before the desktop animation snaps to the actor. In
        // direct VR measure the actual contact tip. Use the point under the hand
        // even when it is the wrong one, so this reading never identifies a site.
        static float Centering(in ToolFrame frame)
        {
            if (!frame.target) return 0;
            var point = frame.target.transform.position;
            if (!frame.assisted)
                return Mathf.Clamp01(1f - (frame.tip - point).magnitude / .14f);
            var ray = frame.pointer;
            var direction = ray.direction.normalized;
            // Headless procedure exercises pass a site directly without a ray.
            if (!(direction.sqrMagnitude > .99f)) return 1f;
            var toPoint = point - ray.origin;
            float depth = Vector3.Dot(toPoint, direction);
            if (depth <= 0) return 0;
            float radius = .084f + .028f * depth;
            return Mathf.Clamp01(1f - (toPoint - direction * depth).magnitude / radius);
        }
    }
}
