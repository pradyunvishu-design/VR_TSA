using System;
using System.Collections.Generic;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static int checks;
    static void Check(bool value, string reason)
    {
        if (!value) throw new InvalidOperationException(reason);
        checks++;
    }

    static void Main(string[] args)
    {
        Navigation(args[0]);
        Cast();
        Gallery();
        Wing();
        RecordingRuns();
        NestedChecks();
        AudioPolicy();
        OrientationLoop();
        ReviewScreen();
        DebriefBook();
        CaseCards();
        Controls();
        Preferences();
        InputOwner();
        Survey();
        Rendezvous();
        Demonstrations();
        Snapshots();
        Conversations();
        Companion();
        CareFocusBeats();
        PersonalPanels();
        Visits();
        Witnesses();
        Commands();
        Cases();
        Clinical();
        Kit();
        Injector();
        Airway();
        Pressure();
        Band();
        Trail();
        Recovery();
        Pocket();
        Console.WriteLine($"PASS {checks:N0} assertions on the production C# rules. No Unity engine was run.");
    }

    static void Cast()
    {
        Check(CastRoster.Members.Select(m => m.name).Distinct().Count() == 12, "Source cast names");
        Check(CastRoster.Members.Count(m => m.Adult) == 7, "Eligible adult population");
        Check(CastRoster.Members.Single(m => m.Infant).name == "Isla", "Infant profile");
        for (int scene = 0; scene < 5; scene++)
        {
            var pool = new HashSet<string>();
            string previous = null;
            for (int seed = 0; seed < 1024; seed++)
            {
                var list = CastRoster.Plan(scene, seed, previous);
                Check(list.SequenceEqual(CastRoster.Plan(scene, seed, previous)), "Reproducible roster");
                Check(list.All(m => m != null), "No open roles");
                Check(list[0].Adult && list[0].name != previous, "Eligible non-repeating lead");
                Check(list.Count(x => x == list[0]) == 1, "No duplicate patient appearance");
                Check(list[CastRoster.OtherErrand(scene)].Adult && list[3].Adult, "Two adult errands and adult staff");
                Check(!list.Take(CastRoster.WalkingCount).Any(m => m.Infant), "Never make an infant walk");
                Check(list[CastRoster.FamilyHost].Adult, "Adult companion");
                if (scene == 0 || scene == 1)
                    Check(list.Length == 13 && list[CastRoster.Nursery].Infant, "Parked pram slot only");
                else Check(list.Length == 12, "Exactly twelve walking roles");
                if (CastRoster.PublicVenue(scene))
                    Check(list[CastRoster.FamilyGuest].Child && list.Count(m => m.Child) == 1, "Supervised family role");
                else Check(list.All(m => m.Adult), "No children on industrial floors");
                var seats = CastRoster.Seated(scene, seed, list, 4);
                Check(seats.Distinct().Count() == 4, "Individual seats get four distinct adults");
                Check(seats.All(g => g.Adult && g != list[0] && g != list[CastRoster.FamilyHost] && g != list[11]),
                    "Seated roles cannot duplicate the patient or nearest family");
                Check(seats.SequenceEqual(CastRoster.Seated(scene, seed, list, 4)), "Reproducible seating");
                if (scene == 0)
                {
                    foreach (var second in new[] { false, true })
                    {
                        var seatsHere = CastRoster.Seated(scene, seed, list, 4, second);
                        Check(seatsHere[1] != list[6] && seatsHere[1] != list[9],
                            "Cafe conversation partners must have distinct faces");
                        Check(seatsHere[0] != list[9] && seatsHere[3] != list[4] &&
                            (!second || seatsHere[3] != list[CastRoster.OtherErrand(scene)]),
                            "Cafe seat swaps must keep other close matches apart");
                    }
                }
                int uniforms = 0;
                for (int i = 0; i < list.Length; i++)
                {
                    var style = WardrobePlan.For(scene, i, list[i], false);
                    if (style != Uniform.Everyday) ++uniforms;
                    if (style == Uniform.Work || style == Uniform.Cafe)
                        Check(list[i].Adult, "Adult staff only");
                    if (list[i].Infant) Check(style == Uniform.Everyday, "No infant equipment");
                    if (scene == 4) Check(style == Uniform.Cold, "All hikers dressed for snow");
                }
                Check(uniforms == (scene < 2 ? 2 : 12), "Required staff, workwear or outdoor layers");
                foreach (var seated in seats)
                {
                    var style = WardrobePlan.For(scene, 14, seated, true);
                    Check(style == (scene == 4 ? Uniform.Cold : scene == 2 || scene == 3 ? Uniform.Work :
                        Uniform.Everyday), "Seated guest gets a fitted outfit, never the standing apron");
                }
                previous = list[0].name;
                pool.Add(previous);
            }
            Check(pool.Count == 7, "All seven adult patients are reachable");
        }
        Console.WriteLine("PASS 5,120 randomized rosters • eligibility, supervision and no repeat incident subject");
    }

    static void Cases()
    {
        Check(!PracticeRules.CanCertify(null), "Missing scores cannot unlock certification");
        Check(!PracticeRules.CanCertify(new[] {100, 100, 100, 100, 99}), "One point below mastery is locked");
        Check(PracticeRules.CanCertify(new[] {100, 100, 100, 100, 100}), "Five perfect training cases unlock");
        var perfect = new List<CaseResult>();
        foreach (var def in ScenarioCatalog.All)
        {
            Check(def.actions.Length == def.instructions.Length, "Cards match care actions");
            Check(def.actions.All(a => ScenarioCatalog.ActionIds.Contains(a)), "Known action");
            var attempt = new Encounter(def.id, false);
            Check(!attempt.Perform("water", 0) && attempt.Step == 0, "Premature care does not count");
            Check(attempt.ChoosePatient(0, 2f) && attempt.Diagnose(def.id, 4f), "Clinical selection");
            float time = 5;
            foreach (string action in def.actions) Check(attempt.Perform(action, time++), "Expected " + action);
            var result = attempt.Finish(time);
            Check(result.completed && result.score == 100 && result.quality == 100, "Perfect run");
            Check(!attempt.Perform("monitor", time + 1), "Finished run is frozen");
            perfect.Add(result);

            var missed = new Encounter(def.id, false);
            Check(!missed.ChoosePatient(2, 2f) && missed.ChoosePatient(0, 3), "Can retry selection");
            Check(!missed.Diagnose((def.id + 1) % 5, 4) && missed.Diagnose(def.id, 5), "Can retry recognition");
            missed.PlacementError(def.actions[2], 6);
            foreach (string action in def.actions) Check(missed.Perform(action, ++time), "Recovered step " + action);
            var corrected = missed.Finish(time);
            Check(corrected.completed && corrected.score < 100 && corrected.incorrectActions >= 3,
                "Correction does not grant mastery");
        }
        Check(AnalyticsManager.Passed(perfect), "Successful practice result");
        var orders = new HashSet<string>();
        for (int seed = 0; seed < 4096; seed++)
        {
            var order = PracticeRules.ShuffledOrder(new Random(seed));
            Check(order.OrderBy(x => x).SequenceEqual(new[] {0,1,2,3,4}), "Every case once");
            orders.Add(string.Join(",", order));
        }
        Check(orders.Count == 120, "All permutations reachable");
        Console.WriteLine("PASS guided recovery, mastery and all 120 certification orders");
    }
}
