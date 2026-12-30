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
                case "preserve":
                    care.RehearseRecovery();
                    break;
                case "shelter":
                    for (int i=0; i<hz/2; ++i) Sample(false,true);
                    Sample();
                    Hold(.51f);
                    break;
                case "protect":
                    Hold(.42f);
                    Sample();
                    Hold(.42f);
                    break;
                case "tourniquet":
                    Hold(.35f);
                    Sample();
                    for (int i=0; i<hz/2; ++i) Sample(false,true);
                    Sample();
                    Hold(2.15f);
                    Sample();
                    for (int i=0; i<hz/3; ++i) Sample(false,true);
                    Sample();
                    Hold(.27f);
                    break;
                case "pressure":
                    Hold(.72f);
                    Sample(true,true);
                    Hold(.43f);
                    break;
                case "backblows":
                case "thrusts":
                    if (!care.SupportEngaged) Sample(false, true);
                    Sample();
                    for (int i = 0; i < 5 && !care.GetComponent<PracticeRoom>().encounter.Has(item.actionId); ++i)
                    {
                        Hold(.30f);
                        for (int j = 0; j < 20; j++) Sample();
                    }
                    break;
                default: Hold(item.holdSeconds + .12f); break;
            }
            Sample();
        }
    }
}
#endif
