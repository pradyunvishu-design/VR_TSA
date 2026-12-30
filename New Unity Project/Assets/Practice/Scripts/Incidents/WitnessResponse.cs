using System;

namespace First180.Practice
{
    public enum WitnessPhase { Ordinary, Orienting, Reacting, Watching, Working, Recovering }
    public enum WitnessDuty { None, Call, CollectKit, MeetResponders, ClearSpace, Answer }

    /// <summary>Sensor-driven witness behavior. An account never invents a view of the onset.</summary>
    public sealed class WitnessResponse
    {
        readonly WitnessPlan plan;
        readonly bool eligible;
        float age;
        bool noticed;
        public bool SawOnset { get; private set; }
        public bool HeardIncident { get; private set; }
        public bool Localized { get; private set; }
        public bool Aware => noticed;
        public WitnessPhase Phase { get; private set; }
        public WitnessDuty Duty { get; private set; }
        public WitnessReaction Response => plan.response;
        public bool CanHelp => eligible && plan.offersHelp;
        public int Side => plan.direction;
        public bool CanStart(WitnessDuty task)
        {
            // A new request may interrupt conversation, never an assigned job.
            if (task == WitnessDuty.None || (Duty!=WitnessDuty.None && Duty!=WitnessDuty.Answer)) return false;
            if (task == WitnessDuty.Answer) return Duty==WitnessDuty.None;
            return eligible && (task == WitnessDuty.ClearSpace && Response != WitnessReaction.StayWithFamily ||
                CanHelp && (task == WitnessDuty.CollectKit || task == WitnessDuty.Call ||
                task == WitnessDuty.MeetResponders));
        }
        public bool Attending => Phase == WitnessPhase.Reacting || Phase == WitnessPhase.Watching ||
            Phase == WitnessPhase.Working;
        public float Age => age;

        public WitnessResponse(VisitPlan visit, int slot)
        {
            if (slot < 1 || slot >= visit.reactions.Length) throw new ArgumentOutOfRangeException(nameof(slot));
            plan = visit.reactions[slot];
            eligible = visit.cast[slot].Adult;
        }

        // Seated observers can provide accounts, but cannot be recruited to a walking
        // task without a tested stand-up motion and a clear route away from their chair.
        public WitnessResponse(VisitPlan visit, int seat, CastMember member)
        {
            if (member == null || seat <= CastRoster.Nursery) throw new ArgumentOutOfRangeException(nameof(seat));
            var local = new Random(unchecked(visit.seed * 47 + seat * 1297));
            plan = new WitnessPlan(local, seat, member, false, false);
            eligible = false;
        }

        public void Notice(float distance, bool inSight, bool atOnset, bool machineryStop = false)
        {
            if (noticed || Phase != WitnessPhase.Ordinary || distance < 0 || float.IsNaN(distance)) return;
            SawOnset = inSight && atOnset && distance < 9f;
            HeardIncident = atOnset && distance <= plan.attentionRange;
            if (!HeardIncident && !SawOnset && !(inSight && distance < 4.75f) && !machineryStop) return;
            Localized = HeardIncident || SawOnset || inSight && distance < 4.75f;
            noticed = true;
            Change(WitnessPhase.Orienting);
        }

        public bool Start(WitnessDuty task)
        {
            if (!CanStart(task)) return false;
            noticed = true;
            Duty = task;
            Change(WitnessPhase.Working);
            return true;
        }

        public void FinishDuty()
        {
            if (Duty == WitnessDuty.None) return;
            Duty = WitnessDuty.None;
            Change(WitnessPhase.Watching);
        }

        public bool Tick(float delta, bool closeToIncident)
        {
            if (!(delta > 0f) || float.IsInfinity(delta)) return false;
            var previous = Phase;
            age += delta;
            switch (Phase)
            {
                case WitnessPhase.Orienting when age >= plan.reactionDelay:
                    Change(WitnessPhase.Reacting);
                    break;
                case WitnessPhase.Reacting when age >= 1.16f:
                    Change(WitnessPhase.Watching);
                    break;
                case WitnessPhase.Watching when !closeToIncident && age >= plan.pauseSeconds:
                    Change(WitnessPhase.Recovering);
                    break;
                case WitnessPhase.Recovering when age > 1.2f:
                    Change(WitnessPhase.Ordinary);
                    break;
                case WitnessPhase.Working:
                    if ((Duty == WitnessDuty.Answer && age >= 2.6f) ||
                        (Duty == WitnessDuty.Call && age >= 12f) ||
                        (Duty == WitnessDuty.ClearSpace && age >= 4.5f)) FinishDuty();
                    break;
            }
            return previous != Phase;
        }

        void Change(WitnessPhase phase)
        {
            Phase = phase;
            age = 0;
        }
    }
}
