using System;

namespace First180.Practice
{
    public enum PatientStage { Ordinary, Struggling, Declining, Critical, Responding, Holding, Escalated }

    /// <summary>
    /// A scripted adult case, not a physiological predictor. All fractions, timing, trend
    /// and pulse values drive game cues only. A fall in responsiveness stops these drills.
    /// </summary>
    public sealed class PatientCourse
    {
        readonly VisitPlan visit;
        readonly int id;
        readonly bool bleed;
        float answerDelay;
        bool active, effective, pressure, sheltered, protectedFingers, missed;
        bool pressureContact, padReady;
        public bool PressureMaintained => pressure || pressureContact;

        // Temporary visual response during the pad hand-off. Only the validated
        // action can award control. Losing contact can reveal new seepage again.
        public bool FreshBleeding => active && bleed && !BleedingControlled && !padReady;
        public void DirectContact(bool steady, bool ready = false)
        {
            if (!active || !bleed || Escalated || pressure || BleedingControlled) return;
            pressureContact = steady;
            padReady = steady && ready && id == 2 && visit.earlyResolution;
        }
        public void SetFlowStopped()
        {
            if (!active || !bleed || !pressure || Escalated || effective) return;
            BleedingControlled = true;
        }

        public void SecureWindlass()
        {
            if (!active || !bleed || !pressure || !BleedingControlled || Escalated || effective) return;
            Respond(1.15f);
            RefreshCues(0f);
        }

        public bool Sheltered => sheltered;
        public bool Protected => protectedFingers;
        public bool BleedingControlled { get; private set; }
        public bool ObstructionCleared => id == 1 && effective;
        public bool Treated => effective || sheltered;
        public bool CanSpeak => !active || !Escalated && (id != 1 || effective);
        public bool Stable => Stage == PatientStage.Holding;
        public bool Escalated => Stage == PatientStage.Escalated;
        public bool Worsened { get; private set; }
        public float HeartRate { get; private set; } = 76f;
        public float Airway { get; private set; } = 1f;
        public float Breathing { get; private set; } = 1f;
        public float BloodLoss { get; private set; }
        public float Pain { get; private set; }
        public float Responsiveness { get; private set; } = 1f;
        public float Stability { get; private set; } = 100f;
        public float Severity => 100f - Stability;
        public float Exposure { get; private set; }
        public float Strain => Math.Min(1f, Severity * .015f);
        public float InitialStability => visit.stability;
        public PatientStage Stage { get; private set; }

        public PatientCourse(VisitPlan plan)
        {
            visit = plan ?? throw new ArgumentNullException(nameof(plan));
            id = visit.scenario;
            bleed = id == 2 || id == 3;
        }

        public void Begin()
        {
            if (active) return;
            active = true;
            Stability = visit.stability;
            Exposure = id == 4 ? .40f + visit.weather * .19f : 0f;
            BloodLoss = bleed ? .07f : 0f;
            Stage = PatientStage.Struggling;
            HeartRate = 88f + visit.story * 4f;
            RefreshCues(0f);
        }

        public void Harm()
        {
            if (!active || Escalated) return;
            missed = true;
            Worsened = true;
            Stability = Math.Max(visit.certification ? 0f : 25f, Stability - 6f);
            RefreshCues(0f);
        }

        public void Apply(string action)
        {
            if (!active || Escalated) return;
            // Only the controller's validated actions reach this method. Checking a
            // patient, selecting a diagnosis and asking for help do not change vital signs.
            switch (action)
            {
                case "epinephrine" when id == 0: Respond(2.4f); break;
                case "backblows" when id == 1 && visit.earlyResolution:
                case "thrusts" when id == 1 && !visit.earlyResolution:
                    Respond(.65f);
                    break;
                case "pressure" when bleed:
                    pressureContact = padReady = false;
                    pressure = true;
                    if (id == 2 && visit.earlyResolution)
                    {
                        BleedingControlled = true;
                        Respond(1.15f);
                    }
                    break;
                case "tourniquet" when bleed && pressure:
                    BleedingControlled = true;
                    Respond(1.15f);
                    break;
                case "shelter" when id == 4: sheltered = true; break;
                case "protect" when id == 4 && sheltered:
                    protectedFingers = true;
                    Respond(1.5f);
                    break;
            }
            RefreshCues(0f);
        }

        void Respond(float seconds)
        {
            if (effective) return;
            effective = true;
            answerDelay = seconds;
            Stage = PatientStage.Responding;
            missed = false;
        }

        public void Advance(float dt)
        {
            if (!active || Escalated || !(dt > 0f) || float.IsInfinity(dt)) return;
            // At low frame rates an input or pause must not change the final branch.
            // Split hitches, not normal frames. Never integrate an invalid endless delta.
            float remaining = Math.Min(dt, 900f);
            while (remaining > 0f && !Escalated)
            {
                float part = Math.Min(.12f, remaining);
                Evolve(part);
                remaining -= part;
            }
        }

        void Evolve(float dt)
        {
            if (effective)
            {
                answerDelay = Math.Max(0f, answerDelay - dt);
                // Improvement is partial. Lost blood and exposed tissue do not reset.
                float ceiling = Math.Max(InitialStability, bleed || id == 4 ? 80f : 93f);
                Stability = Math.Min(ceiling, Stability + dt * (bleed ? .54f : 1.7f));
            }
            else
            {
                float intensity = id switch
                {
                    0 => 1.35f, 1 => 1.82f, 2 => PressureMaintained ? .40f : 1.33f,
                    3 => PressureMaintained ? .51f : 1.57f, _ => sheltered ? .06f : .70f + visit.weather * .25f
                };
                // Training retains the critical warning while giving time to retry.
                float floor = visit.certification ? 0f : 25f;
                Stability = Math.Max(floor, Stability - visit.lossRate * intensity * dt);
                if (FreshBleeding)
                    BloodLoss = Math.Min(1f, BloodLoss + (PressureMaintained ? .00068f : id == 3 ? .0044f : .0036f) * dt);
                if (id == 4 && !sheltered)
                    Exposure = Math.Min(1f, Exposure + dt * (.0016f + visit.weather * .0012f));
            }
            RefreshCues(dt);
        }

        static float Toward(float value, float goal, float speed) =>
            value < goal ? Math.Min(goal, value + speed) : Math.Max(goal, value - speed);

        void RefreshCues(float dt)
        {
            if (!active) return;
            bool weakening = Stability < InitialStability - 12f;
            if (weakening) Worsened = true;
            if (Stability <= 9f && !effective)
            {
                Stage = PatientStage.Escalated;
                Worsened = true;
                Responsiveness = 0f;
                if (id < 2) Breathing = Airway = 0f;
                return;
            }
            Stage = effective ? (answerDelay > .001f ? PatientStage.Responding : PatientStage.Holding)
                : Stability <= 32f ? PatientStage.Critical
                : weakening || missed ? PatientStage.Declining : PatientStage.Struggling;
            if (id == 0)
            {
                if (!effective) Airway = Math.Max(.09f, .61f - .44f * Strain);
                else Airway = Toward(Airway, .84f, .085f * dt);
                Breathing = Airway;
            }
            else if (id == 1)
            {
                Airway = effective ? 1f : .025f;
                Breathing = effective ? Toward(Breathing, .98f, dt * .89f) : .015f;
            }
            else Breathing = Math.Max(.55f, 1f - .21f * Strain);
            Responsiveness = Stability < 26f ? .57f : 1f;
            Pain = bleed ? 6f + 2.4f * Strain : id == 4 ? 1.8f + 2f * Exposure : 2.5f + 3f * Strain;
            float demand = effective ? (bleed ? 99f : 86f) : (id == 4 ? 90f : 103f) + 48f * Strain;
            if (missed) demand += 4f;
            HeartRate = Toward(HeartRate, demand, dt * (effective ? 3.4f : 6.7f));
        }

        public string Change => Stage switch
        {
            PatientStage.Declining => id == 4 ? "The hiker is slowing down and shivering." :
                bleed ? "The worker looks paler and more unsteady." : "Breathing is getting worse.",
            PatientStage.Critical => "Their response is getting weaker.",
            PatientStage.Escalated => id == 1 ? "The diner became unresponsive. The responsive choking exercise has ended." :
                "They became unresponsive. The responsive-adult exercise has ended.",
            PatientStage.Responding => id switch
            {
                0 => "The device activated. Breathing is still strained.",
                1 => "The blockage has cleared. The diner begins to breathe.",
                2 or 3 => "The bleeding has stopped. The worker remains pale.",
                _ => "The hand is protected. The fingers are still numb."
            },
            PatientStage.Holding => id switch
            {
                0 => "Breathing is easing. The rash is still visible.",
                1 => "The diner can breathe and speak again.",
                2 or 3 => "No fresh blood is visible. The worker is still responsive.",
                _ => "The hiker is alert. The protected fingers are still numb."
            },
            _ => ""
        };
    }
}
