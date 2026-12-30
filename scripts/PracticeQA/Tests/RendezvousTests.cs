using System;
using First180.Practice;

static partial class PulseTests
{
    static void Rendezvous()
    {
        int mobile = 0;
        var director = new EmergencyDirector(7781);
        for (int i = 0; i < 720; ++i)
        {
            float angle = i * (MathF.PI / 180f);
            float x = MathF.Cos(angle), z = MathF.Sin(angle);
            var person = new GroundPoint(1 + x, -3 + z);
            var origin = new GroundPoint(1, -3);
            var supplies = new GroundPoint(1-3*x, -3-3*z);
            foreach(var selected in new GroundPoint?[] { null, person, new GroundPoint(8,6) })
            {
                var plan = new DeliveryPoint(origin,supplies,selected);
                var target = selected.HasValue && selected.Value.SquaredDistance(origin) < 1.5f ? person : origin;
                Check(plan.Spot.SquaredDistance(target)<.00001f, "Kit sent toward an undisclosed target");
                Check(!plan.KeepsSpace(target), "No case at the learner's feet");
                Check(plan.KeepsSpace(new GroundPoint(target.x+x*(DeliveryPoint.Radius-DeliveryPoint.Reach),
                    target.z+z*(DeliveryPoint.Radius-DeliveryPoint.Reach))), "Leave the treatment circle clear");
                float facing=plan.Approach.x*x+plan.Approach.z*z;
                Check(target.SquaredDistance(origin)>.5f ? facing>.9f : facing<-.9f,
                    "Place delivery across the patient or approach the caller from the cart");
            }
            var visit = director.Next(i%5,true,IncidentBounds.Standard);
            for (int slot=1;slot<visit.reactions.Length;++slot)
            {
                var helper=new WitnessResponse(visit,slot);
                if (!helper.CanStart(WitnessDuty.CollectKit)) continue;
                Check(helper.Start(WitnessDuty.CollectKit) && !helper.Localized,
                    "Accepting a request must not disclose the patient");
                Check(!helper.CanStart(WitnessDuty.MeetResponders),"One task per runner");
                helper.FinishDuty();
                Check(helper.Start(WitnessDuty.CollectKit) && !helper.Localized,"Failed pickup can be retried");
                helper.FinishDuty();
                Check(helper.CanStart(WitnessDuty.MeetResponders) && helper.CanStart(WitnessDuty.Call),
                    "Mobile helper remains available for another task");
                var seen = new WitnessResponse(visit,slot);
                seen.Notice(2,true,true);
                Check(seen.Localized && seen.SawOnset,"An actual witness can locate the incident");
                var stop = new WitnessResponse(visit,slot);
                stop.Notice(30,false,true,true);
                Check(stop.Aware && !stop.Localized, "A distant equipment stop cannot identify the patient");
                ++mobile;
            }
        }
        Check(mobile>720,"Sufficient helpers for the repeated jobs");
        Console.WriteLine("PASS 2,160 rendezvous positions and "+mobile+" repeated helper jobs");
    }
}
