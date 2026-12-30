#if UNITY_EDITOR
using UnityEngine;

namespace First180.Practice
{
    // Deterministic assist input samples for Editor smoke tests only. These calls still travel through
    // the same procedure/placement checks. They never directly mark an intervention complete.
    public static class PracticeProcedureQa
    {
        public static void Exercise(TreatmentManager care, TreatmentTarget site)
        {
            var item = care.held;
            if (!item) return;
            const int hz = 90;
            const float dt = 1f / hz;
            void Sample(bool trigger = false, bool second = false) => care.Use(site, trigger, dt, second);
            void Hold(float duration)
            {
                for (int i = 0; i <= Mathf.CeilToInt(hz * duration); ++i) Sample(true);
            }
            switch (item.actionId)
            {
                case "epinephrine":
                    Sample(false, true);
                    for (int i = 0; i < hz / 2; ++i) Sample();
                    Hold(3.08f);
                    Sample();
                    Sample(false, true);
                    break;
                default: Hold(item.holdSeconds + .12f); break;
            }
            Sample();
        }
    }
}
#endif
