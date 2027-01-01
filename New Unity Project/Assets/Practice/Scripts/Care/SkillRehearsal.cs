using System;

namespace First180.Practice
{
    // A tabletop repeat uses the same assisted control gates as live practice.
    // Never receives a room, score, inventory item, patient, or live skill object.
    internal sealed class SkillRehearsal
    {
        readonly InjectorPractice pen = new InjectorPractice();
        readonly AirwayPractice airway = new AirwayPractice();
        readonly PressurePractice pad = new PressurePractice();
        readonly BandPractice band = new BandPractice();
        readonly RecoveryPractice pack = new RecoveryPractice();
        readonly TrailPractice trail = new TrailPractice();
        internal readonly string Action;
        internal bool Complete { get; private set; }
        internal bool Waiting { get; private set; } = true;
        internal bool ReleaseNeeded => Waiting || pen.State==InjectorPractice.Phase.Lift;
        internal float Progress { get; private set; }
        internal float Motion { get; private set; }
        internal int Frame { get; private set; }
        internal string Clip => Action switch
        {
            "epinephrine" when !pen.Covered => "thigh",
            "shelter" or "protect" => trail.HasDrape ? "protect" : "shelter",
            _ => Action
        };
        bool lost, helper;
        float time;

        internal SkillRehearsal(string action)
        {
            Action=action;
            if (action!="protect") return;
            // The protection exercise starts under shelter with the dry wrap
            // already in place. Prepare only this private tabletop model.
            for (int i=0;i<12 && !trail.HasDrape;i++)
            {
                var before=trail.Step;
                trail.Touch(true,true,true,true,true,true,true,0,.1f);
                if (before!=trail.Step) trail.Stop(false);
            }
        }

        internal string Prompt => Complete ?
            (Action is "backblows" or "thrusts" ? "One motion complete. Recheck and stop if the blockage clears." :
                "Skill repeated. Your original result is unchanged.") :
            Waiting ? "Release to continue." : Action switch
        {
            "epinephrine" => pen.State switch
            {
                InjectorPractice.Phase.Covered or InjectorPractice.Phase.Pulling =>
                    "Pull the blue cap straight off the prescribed trainer.",
                InjectorPractice.Phase.Ready or InjectorPractice.Phase.Activated =>
                    lost ? "Hold interrupted. Try again with a fresh virtual trainer for 3 full seconds." :
                    "Press the orange end into the middle outer thigh. Hold for 3 full seconds after activation.",
                InjectorPractice.Phase.Lift => "Release to lift the trainer straight off.",
                _ => "Inspect the extended orange guard."
            },
            "backblows" => "Supported adult leaning forward. Simulate one heel-of-hand blow between the shoulder blades.",
            "thrusts" => "Still blocked. From behind, thrust inward and up just above the adult’s navel, below the ribs.",
            "pressure" => helper ? "Keep pressing while the helper takes over." :
                lost ? "Contact broke. Press the original dressing again and hold." :
                "Keep steady pressure on the dressing until the helper takes over.",
            "tourniquet" => band.Phase switch
            {
                BandPractice.Step.SelectSite => "Bleeding persists. Fit the trainer 2–3 inches above the wound, clear of joints.",
                BandPractice.Step.Pull => "Pull the strap as tight as possible.",
                BandPractice.Step.Turn => "Turn the rod until simulated bleeding stops.",
                BandPractice.Step.Clip => "Secure the rod in its clip.",
                _ => "Record the time. Leave the band secured."
            },
            "preserve" => Handle switch
            {
                RecoveryPractice.Handle.Cloth => "Bleeding controlled. Wrap the recovered part in clean damp cloth.",
                RecoveryPractice.Handle.Seal => "Seal the wrapped part inside the bag.",
                RecoveryPractice.Handle.Lid => pack.Packed && pack.Cooling ? "Close the carrier for handoff." : "Open the carrier.",
                RecoveryPractice.Handle.Parcel => "Lift the sealed bag.",
                RecoveryPractice.Handle.Bay => "Place the sealed bag in the dry compartment.",
                _ => "Cool from the outer compartment. Keep ice away from the part."
            },
            _ => trail.Step switch
            {
                TrailPractice.Stage.Folded => "Under shelter, spread the dry wrap.",
                TrailPractice.Stage.Open => "Cover the shoulders and keep the face clear.",
                TrailPractice.Stage.Insulated => "Separate the fingers gently with dry, sterile gauze.",
                _ => "Add a loose, dry sterile dressing without rubbing."
            }
        };

        RecoveryPractice.Handle Handle => !pack.Wrapped ? RecoveryPractice.Handle.Cloth :
            !pack.Sealed ? RecoveryPractice.Handle.Seal : !pack.Open ? RecoveryPractice.Handle.Lid :
            pack.Carrying ? RecoveryPractice.Handle.Bay : !pack.Packed ? RecoveryPractice.Handle.Parcel :
            !pack.Cooling ? RecoveryPractice.Handle.Coolant : RecoveryPractice.Handle.Lid;

        internal void Sample(bool held, float dt)
        {
            if (Complete || !float.IsFinite(dt) || dt <= 0 || Waiting && held) return;
            dt = Math.Min(.1f, dt);
            time += dt;
            Waiting = false;
            switch (Action)
            {
                case "epinephrine":
                    Injector(held, dt);
                    break;
                case "thrusts":
                case "backblows":
                    Complete = airway.Step(Action=="thrusts",true,held,true,true,true,true,0,0,0,dt)
                        == AirwayPractice.Result.Contact;
                    Motion = Progress = airway.Fraction;
                    Frame = Progress >= .5f || Complete ? 1 : 0;
                    break;
                case "pressure":
                    var contact = pad.Sample(held,true,true,helper,dt);
                    if (contact == PressurePractice.Signal.Ready) helper = true;
                    if (contact == PressurePractice.Signal.Lost) { helper = false; lost = true; }
                    if (contact == PressurePractice.Signal.Started) lost = false;
                    Complete = pad.Phase == PressurePractice.State.Supported;
                    Motion = Progress = pad.Progress;
                    Frame = pad.Maintained ? 1 : 0;
                    break;
                case "tourniquet":
                    var step = band.Phase;
                    bool secondary = step is BandPractice.Step.Pull or BandPractice.Step.Clip;
                    band.Input(true,held && !secondary,held && secondary,true,true,true,true,true,0,0,dt,time,1);
                    Waiting = band.Phase != step;
                    Motion = band.Phase == BandPractice.Step.Pull ? band.Stroke :
                        band.Phase == BandPractice.Step.Turn ? band.Tension : 0;
                    Frame = band.Tight ? 2 : band.Phase == BandPractice.Step.Turn ? 1 : 0;
                    Complete = band.Phase == BandPractice.Step.Complete;
                    Progress = ((int)band.Phase + Motion) / 5;
                    break;
                case "preserve":
                    var at = Handle;
                    pack.Sample(at,held,true,0,0,0,true,dt);
                    Waiting = Handle != at && held;
                    Frame = pack.Sealed ? 2 : pack.Wrapped ? 1 : 0;
                    Motion = pack.Carrying ? pack.Travel : pack.Progress;
                    Complete = pack.Complete;
                    Progress = (Handle switch
                    {
                        RecoveryPractice.Handle.Cloth => 0,
                        RecoveryPractice.Handle.Seal => 1,
                        RecoveryPractice.Handle.Lid => pack.Packed && pack.Cooling ? 6 : 2,
                        RecoveryPractice.Handle.Parcel => 3,
                        RecoveryPractice.Handle.Bay => 4,
                        _ => 5
                    } + Motion) / 7;
                    break;
                default:
                    var stage = trail.Step;
                    trail.Touch(!trail.HasDrape,true,held,held,true,true,true,0,dt);
                    Motion = trail.Fraction;
                    Frame = trail.Step is TrailPractice.Stage.Open or TrailPractice.Stage.Separated or TrailPractice.Stage.Covered ? 1 : 0;
                    Waiting = trail.Step != stage;
                    Complete = Action=="protect" ? trail.Step==TrailPractice.Stage.Covered : trail.HasDrape;
                    int start=Action=="protect" ? (int)TrailPractice.Stage.Insulated : 0;
                    Progress = Math.Max(0,((int)trail.Step-start+Motion)/2);
                    break;
            }
            if (Complete) { Waiting = false; Progress = Motion = 1; }
        }

        void Injector(bool held, float dt)
        {
            if (pen.Covered)
            {
                if (held) pen.TakeCap(0,true);
                if (!held) pen.Cancel();
                Waiting = pen.Pull(0,0,held,dt)==InjectorPractice.Signal.CapOff;
                Motion = pen.Stroke/InjectorPractice.CapTravel;
                Frame = pen.Covered && Motion>.5f ? 1 : 0;
                Progress = .2f * Motion;
                return;
            }
            if (pen.State==InjectorPractice.Phase.Guard)
            {
                if (held) Complete = pen.Check()==InjectorPractice.Signal.Released;
                return;
            }
            // An early release restarts the hold on the sandbox device only.
            if (!held && pen.State==InjectorPractice.Phase.Activated) { pen.Cancel(); lost=true; }
            if (held) lost=false;
            pen.Sample(held,held,true,1,!held,dt);
            Frame = pen.State==InjectorPractice.Phase.Guard ? 1 : 0;
            Motion = pen.Held/InjectorPractice.Seconds;
            Progress = .2f + .65f * Motion + .05f * Frame;
        }
    }
}
