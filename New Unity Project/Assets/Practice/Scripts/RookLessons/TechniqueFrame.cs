namespace First180.Practice
{
    // A still follows the learner's hands. A clock cannot advance a procedure, prompt an
    // early release or show a manoeuvre the current patient no longer needs.
    internal readonly struct TechniqueFrame
    {
        internal readonly string Clip;
        internal readonly int Index;
        internal TechniqueFrame(string clip, int index) { Clip = clip; Index = index; }
        internal bool Valid => Clip != null;

        internal static TechniqueFrame For(Encounter run, bool blocked, string held,
            InjectorPractice.Phase needle, bool braced, PressurePractice.State pad, BandPractice.Step strap,
            bool wrapped, bool sealedBag, TrailPractice.Stage winter)
        {
            if (run == null || blocked || run.certification || run.Finished || run.SelectedPatient != 0)
                return default;
            // Dose completion commits the action before checking the safety guard.
            if (held == "epinephrine" && run.Has(held) &&
                needle is InjectorPractice.Phase.Lift or InjectorPractice.Phase.Guard)
                return new TechniqueFrame("thigh", 1);

            string action = run.NextAction;
            if (held != null && run.Evaluate(held) == CareDecision.Recorded && held != "call")
                action = held;
            if (action == "" || run.Evaluate(action) != CareDecision.Recorded) return default;
            switch (action)
            {
                case "epinephrine" when held == action:
                    switch (needle)
                    {
                        case InjectorPractice.Phase.Covered: return new TechniqueFrame(action, 0);
                        case InjectorPractice.Phase.Pulling: return new TechniqueFrame(action, 1);
                        case InjectorPractice.Phase.Ready:
                        case InjectorPractice.Phase.Activated: return new TechniqueFrame("thigh", 0);
                        default: return default;
                    }
                case "backblows":
                case "thrusts":
                    return new TechniqueFrame(action, held == action && braced ? 1 : 0);
                case "pressure":
                    return new TechniqueFrame(action, pad == PressurePractice.State.Idle ? 0 : 1);
                case "tourniquet":
                    // These are device close-ups. None of them demonstrates site selection.
                    if (strap == BandPractice.Step.Pull) return new TechniqueFrame(action, 0);
                    if (strap == BandPractice.Step.Turn) return new TechniqueFrame(action, 1);
                    if (strap is BandPractice.Step.Clip or BandPractice.Step.Time) return new TechniqueFrame(action, 2);
                    return default;
                case "preserve" when run.RecoveryRequired:
                    return new TechniqueFrame(action, sealedBag ? 2 : wrapped ? 1 : 0);
                case "shelter":
                    return new TechniqueFrame(action, winter == TrailPractice.Stage.Folded ? 0 : 1);
                case "protect":
                    return new TechniqueFrame(action, winter == TrailPractice.Stage.Separated ? 1 : 0);
                default: return default;
            }
        }
    }
}
