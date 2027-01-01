using System;

namespace First180.Practice
{
    /// <summary>
    /// One recorder per visit. Observes physical input after the procedure samples it.
    /// Has no reference to an encounter, patient, saved best or treatment command.
    /// </summary>
    public sealed class TreatmentSkill
    {
        struct Score
        {
            public double earned, possible;
            public int attempts;
        }

        // Match stable action IDs rather than assuming that every visit has every step.
        static int Index(string action) => action switch {
            "epinephrine" => 0, "backblows" => 1, "thrusts" => 2, "pressure" => 3,
            "tourniquet" => 4, "preserve" => 5, "shelter" => 6, "protect" => 7, _ => -1
        };

        readonly Score[] tasks = new Score[8];
        double elapsed, precise;
        int sampling = -1;
        string input = "", pendingInput = "";
        bool onSite;

        // Use only the control methods that contributed a scored movement.
        // Grabbing a controller at handoff or abandoning a hold cannot change a best.
        public string ControlMethod { get; private set; } = "";
        internal void ObserveInput(string method) => input = method;
        static string Combine(string prior, string method) =>
            prior.Length == 0 || prior == method ? method : "Mixed";

        public string Action { get; private set; } = "";
        public string Label { get; private set; } = "";
        public float Value { get; private set; }
        public float TargetMin { get; private set; }
        public float TargetMax => 1f;
        public float Progress { get; private set; }
        public bool Active => Action.Length > 0;
        public bool InZone => Active && onSite && Value >= TargetMin;
        public int Streak { get; private set; }
        public int BestStreak { get; private set; }
        public int TaskCount { get; private set; }
        internal readonly float[] ContactTrace = new float[24];
        float sampleTime;
        internal void SamplePad(bool pressed, float dt)
        {
            if (!float.IsFinite(dt) || dt <= 0) return;
            sampleTime += Math.Min(.1f, dt);
            while (sampleTime >= .04f)
            {
                sampleTime -= .04f;
                Array.Copy(ContactTrace, 1, ContactTrace, 0, ContactTrace.Length - 1);
                ContactTrace[ContactTrace.Length - 1] = pressed && onSite ? Value : 0f;
            }
        }

        public bool HasScore => TaskCount != 0;

        // Average one fraction per attempted technique. A long hold and a single
        // gesture sequence have equal weight. Unneeded and unmeasured tasks drop out.
        public int Percent
        {
            get
            {
                if (!HasScore) return 0;
                double total = 0;
                foreach (var task in tasks)
                    if (task.possible > 0) total += task.earned / task.possible;
                return PercentOf(total, TaskCount);
            }
        }

        public int Stars => StarsFor(Percent);
        public static int StarsFor(int percent) => percent >= 95 ? 3 : percent >= 80 ? 2 : percent >= 60 ? 1 : 0;
        static int PercentOf(double earned, double possible) => (int)Math.Round(100 * earned / possible, MidpointRounding.AwayFromZero);

        public int ScoreFor(string actionId)
        {
            int i = Index(actionId);
            if (i < 0 || tasks[i].possible <= 0) return -1;
            return PercentOf(tasks[i].earned, tasks[i].possible);
        }

        public int AttemptsFor(string actionId)
        {
            int i = Index(actionId);
            return i < 0 ? 0 : tasks[i].attempts;
        }

        internal void Advance(float progress) => Progress = Unit(progress);

        static float Unit(float v) => float.IsFinite(v) ? Math.Clamp(v,0f,1f) : 0f;

        // Only Action, Label and Value are equipment readouts. Progress and
        // precision targets are coaching signals and stay off the assessment HUD.
        internal void Display(string action, string label, float value, float progress, float min, bool atSite = true)
        {
            onSite = atSite;
            Action = action;
            Label = label;
            Value = Unit(value);
            TargetMin = Unit(min);
            Progress = Unit(progress);
        }

        internal void Hide()
        {
            Action = Label = "";
            Progress = Value = TargetMin = 0;
        }

        internal void Motion(string action, bool clean)
        {
            int i = Index(action);
            if (i >= 0) Record(i, clean ? 1 : 0, 1, clean, input);
        }

        // Weight holds by elapsed simulation time. A dropped controller cancels
        // the pending interval entirely. A voluntary early release loses it.
        internal void Hold(string action, float dt, bool steady)
        {
            int i = Index(action);
            if (i < 0 || !float.IsFinite(dt) || dt <= 0) return;
            if (sampling != i) CancelHold();
            sampling = i;
            pendingInput = Combine(pendingInput, input);
            elapsed += dt;
            if (steady) precise += dt;
        }

        internal void FinishHold(string action, bool completed)
        {
            int i = Index(action);
            if (i < 0 || i != sampling || elapsed <= 0) return;
            Record(i, completed ? precise : 0, elapsed, completed && precise == elapsed, pendingInput);
            CancelHold();
        }

        internal void CancelHold()
        {
            sampling = -1;
            pendingInput = "";
            elapsed = precise = 0;
        }

        void Record(int index, double earned, double possible, bool clean, string method)
        {
            ControlMethod = Combine(ControlMethod, method);
            ref var score = ref tasks[index];
            if (score.attempts++ == 0) ++TaskCount;
            score.earned += earned;
            score.possible += possible;
            Streak = clean ? Streak + 1 : 0;
            BestStreak = Math.Max(BestStreak, Streak);
        }
    }
}
