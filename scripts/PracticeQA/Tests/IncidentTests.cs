using System;
using System.Collections.Generic;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void Visits()
    {
        var director = new EmergencyDirector(7312);
        var mirror = new EmergencyDirector(7312);
        var bad = new IncidentBounds(float.NegativeInfinity, float.NaN, .3f, .02f, false);
        Check(bad.earliest == 8 && bad.latest == 18 && bad.fastest == .3f, "Recover from invalid config");
        var ids = new HashSet<int>();
        for (int id = 0; id < 5; id++)
        {
            var people = new HashSet<string>();
            var treatmentLocations = new HashSet<int>();
            var labels = new HashSet<string>();
            var sounds = new HashSet<OnsetCue>();
            int early = 0;
            VisitPlan previous = null;
            for (int pass = 0; pass < 2000; ++pass)
            {
                bool certification = pass % 3 != 0;
                var a = director.Next(id, certification, IncidentBounds.Standard);
                var b = mirror.Next(id, certification, IncidentBounds.Standard);
                var d = a.CreateDefinition(180);
                Check(a.seed == b.seed && a.cast.SequenceEqual(b.cast) && a.marks.SequenceEqual(b.marks) &&
                    a.variants.SequenceEqual(b.variants) && a.labels.SequenceEqual(b.labels) &&
                    a.sound == b.sound && a.thrusts == b.thrusts, "Reproducible decisions");
                Check(d.id == id && d.actions.Length == d.instructions.Length && !ReferenceEquals(d.actions,
                    ScenarioCatalog.All[id].actions), "Independent aligned instructions");
                int site = a.marks[0] * 2 + a.variants[0];
                if (previous != null)
                {
                    Check(previous.cast[0] != a.cast[0], "No immediate patient repeat");
                    Check(previous.marks[0] * 2 + previous.variants[0] != site, "No immediate discovery mark repeat");
                    if (pass % 2 == 1) Check(a.InConcourse != previous.InConcourse, "Explore both areas in visit pair");
                }
                Check(a.marks.Distinct().Count() == 3 && a.marks.Count(m => m == 3) == 1 &&
                    a.marks.All(m => m >= 0 && m <= 3) && a.variants.All(v => v == 0 || v == 1), "Distinct valid marks");
                Check(a.labels.OrderBy(i => i).SequenceEqual(new[]{0, 1, 2}), "Display labels are a permutation");
                Check(a.minorInjury == 1 || a.minorInjury == 2, "Urgent case cannot be assigned minor signs");
                Check(a.IsHelper(a.helperSlot) && !a.IsHelper(0) && !a.IsHelper(-1) && !a.IsHelper(20), "Available assistance");
                for (int slot = 1; slot < CastRoster.WalkingCount; ++slot)
                {
                    Check(!a.IsHelper(slot) || a.cast[slot].Adult, "Adult helpers only");
                    Check(a.reactions[slot].reactionDelay > 0 && a.reactions[slot].attentionRange > 5, "Human reaction delay");
                }
                Check(a.RequiresSight(false) && a.RequiresSight(true) == !certification, "Discoverable onset");
                Check(a.certification ? a.stability >= 73 && a.stability <= 95 && a.lossRate >= .22f && a.lossRate <= .38f :
                    a.lossRate == .08f, "Variation bounded");
                Check(d.actions[0] == "safety" && d.actions[1] == "call" && d.actions.Last() == "monitor",
                    "Required care is not shuffled");
                if (a.earlyResolution)
                {
                    Check(certification && (id == 1 || id == 2), "Only two cases can resolve on the first intervention");
                    Check(!d.actions.Contains("thrusts") && !d.actions.Contains("tourniquet"), "No care after early relief");
                    early++;
                }
                if (id == 1)
                {
                    Check(a.backBlows > 0 && a.backBlows <= 5 && a.thrusts >= 0 && a.thrusts <= 5, "Airway set size");
                    Check(a.earlyResolution == (a.thrusts == 0) && (a.earlyResolution || a.backBlows == 5), "Stop on clearance");
                }
                else Check(a.backBlows == 0 && a.thrusts == 0, "Airway cues only where applicable");
                people.Add(a.cast[0].name);
                labels.Add(a.Identifier(0));
                treatmentLocations.Add(site);
                sounds.Add(a.sound);
                ids.Add(a.seed);
                previous = a;
            }
            Check(people.Count == 7 && treatmentLocations.Count == 8 && labels.Count == 3 && sounds.Count == 3,
                "All supplied adults, locations, identifiers and onset cues reachable");
            Check(id == 1 || id == 2 ? early >= 250 && early <= 650 : early == 0,
                "Branch distribution in deterministic sample");
        }
        Check(ids.Count > 9990, "Seed spread");
        Console.WriteLine("PASS 10,000 reproducible visits with eligible adults, paired exploration, aligned steps and audible/visible discovery");
    }
}
