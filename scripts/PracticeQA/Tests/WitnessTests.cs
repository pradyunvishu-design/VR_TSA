using System;
using First180.Practice;

static partial class PulseTests
{
    static void Witnesses()
    {
        for(int id = 0; id < 5; id++)
        for(int seed = 0; seed < 200; seed++)
        {
            var visit = EmergencyDirector.Rehearse(id, true, seed);
            var seated = new WitnessResponse(visit, CastRoster.Nursery + 1, visit.cast[4]);
            Check(!seated.CanHelp && !seated.CanStart(WitnessDuty.CollectKit) && seated.Start(WitnessDuty.Answer),
                "Seated witnesses stay at the table but can answer a question");
            var aide = new WitnessResponse(visit, visit.helperSlot);
            Check(visit.helperSlot == 4 || visit.helperSlot == 10, "Helper hands free and in a public aisle");
            Check(aide.Start(WitnessDuty.Answer) && !aide.Start(WitnessDuty.Answer) &&
                aide.Start(WitnessDuty.CollectKit),"A reply can be interrupted by an urgent request");
            Check(!aide.Start(WitnessDuty.Call), "Cannot abandon an errand");
            aide.Tick(55f, false);
            Check(aide.Duty == WitnessDuty.CollectKit, "No imaginary timed delivery");
            aide.FinishDuty();
            Check(aide.Start(WitnessDuty.Call), "Can delegate after drop");
            aide.Tick(13f, true);
            Check(aide.Phase == WitnessPhase.Watching, "No indefinite call animation");
            for (int slot = 1; slot < visit.reactions.Length; slot++)
            {
                var person = new WitnessResponse(visit, slot);
                person.Notice(30, true, true);
                Check(!person.Aware && !person.HeardIncident, "No knowledge across the venue");
                person.Notice(2, false, true);
                Check(person.HeardIncident && !person.SawOnset && !person.Attending, "Sound is not an eyewitness");
                person.Tick(0, false);
                Check(person.Age == 0, "Paused time");
                person.Tick(3.2f, false);
                Check(person.Attending && person.Phase == WitnessPhase.Reacting, "Staggered start");
                person.Tick(2, true);
                person.Tick(30, true);
                Check(person.Attending && person.Phase == WitnessPhase.Watching, "Witness remains near patient");
                person.Tick(.1f, false);
                person.Tick(2, false);
                Check(!person.Attending && person.Phase == WitnessPhase.Ordinary, "Bystander resumes activity");
                person.Notice(1, true, false);
                Check(!person.SawOnset && person.HeardIncident, "Cannot misreport what happened");
                var direct = new WitnessResponse(visit, slot);
                direct.Notice(1, true, true);
                Check(direct.SawOnset && direct.HeardIncident, "Nearby direct witness");
                Check(direct.CanStart(WitnessDuty.Answer), "Can talk");
                if (visit.cast[slot].Adult && direct.Response != WitnessReaction.StayWithFamily) continue;
                Check(!direct.Start(WitnessDuty.Call) && !direct.Start(WitnessDuty.MeetResponders) &&
                    !direct.Start(WitnessDuty.CollectKit) && !direct.Start(WitnessDuty.ClearSpace),
                    "Never send a child or family caretaker away");
            }
        }
        Console.WriteLine("PASS 11,000 witness plans • sensory evidence, delayed reactions, eligibility, single assignments");
    }
}
