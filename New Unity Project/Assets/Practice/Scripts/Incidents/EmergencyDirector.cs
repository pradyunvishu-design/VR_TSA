using System;

namespace First180.Practice
{
    // All random decisions that affect fairness are drawn before the player enters.
    // Animation, UI and audio can consume their own randomness without changing the case.
    public enum OnsetCue { DroppedObject, FurnitureShift, CallFromNearby }
    public enum WitnessReaction { CheckSound, Startle, MakeRoom, StayWithFamily, PauseWork, AskAround }

    public readonly struct WitnessPlan
    {
        public readonly WitnessReaction response;
        public readonly float reactionDelay, attentionRange, pauseSeconds;
        public readonly bool offersHelp;
        public readonly int direction;

        internal WitnessPlan(Random rng, int slot, CastMember member, bool publicSpace, bool designated)
        {
            bool family = publicSpace && (slot == CastRoster.FamilyHost || slot == CastRoster.FamilyGuest);
            bool staff = slot == 3 || slot == 6;
            response = family ? WitnessReaction.StayWithFamily : staff ? WitnessReaction.PauseWork :
                rng.Next(4) switch
                {
                    0 => WitnessReaction.CheckSound,
                    1 => WitnessReaction.Startle,
                    2 => WitnessReaction.MakeRoom,
                    _ => WitnessReaction.AskAround
                };
            reactionDelay = .24f + (float)rng.NextDouble() * (staff ? .94f : 2.35f);
            attentionRange = 5.2f + (float)rng.NextDouble() * 6.3f;
            pauseSeconds = 3.3f + (float)rng.NextDouble() * 5.5f;
            offersHelp = member != null && member.Adult && !family && slot > 0 &&
                (designated || rng.Next(4) != 0);
            direction = rng.Next(2) == 0 ? -1 : 1;
        }
    }

    public readonly struct IncidentBounds
    {
        public readonly float earliest, latest, slowest, fastest;
        public readonly bool allowEarlyResolution;

        public IncidentBounds(float minimumDelay, float maximumDelay, float minimumRate, float maximumRate,
            bool variants)
        {
            earliest = Clamp(minimumDelay, 2f, 60f, 8f);
            latest = Clamp(maximumDelay, earliest, 75f, Math.Max(earliest, 18f));
            slowest = Clamp(minimumRate, .05f, .65f, .22f);
            fastest = Clamp(maximumRate, slowest, .8f, Math.Max(slowest, .38f));
            allowEarlyResolution = variants;
        }

        static float Clamp(float x, float floor, float ceiling, float fallback) =>
            float.IsNaN(x) || float.IsInfinity(x) ? fallback : Math.Max(floor, Math.Min(ceiling, x));
        public static IncidentBounds Standard => new IncidentBounds(8f, 18f, .22f, .38f, true);
    }

    public sealed class VisitPlan
    {
        public readonly int scenario, seed, castSeed, crowdSeed, minorInjury, story, helperSlot;
        public readonly float openingSeconds, reactionSeconds, stability, lossRate, weather, activity;
        public readonly bool certification, earlyResolution, firstCounter, pairedReturn, recoveryAvailable;
        public readonly int backBlows, thrusts;
        public readonly OnsetCue sound;
        public readonly CastMember[] cast;
        public readonly WitnessPlan[] reactions;
        public readonly int[] marks, variants, labels;
        public bool InConcourse => marks[0] == 3;

        internal VisitPlan(int id, bool assessment, IncidentBounds bounds, int draw, VisitPlan last)
        {
            scenario = id;
            seed = draw;
            certification = assessment;
            var rng = new Random(seed);
            float Range(float lo, float hi) => lo + (hi - lo) * (float)rng.NextDouble();
            castSeed = rng.Next();
            crowdSeed = rng.Next();
            cast = CastRoster.Plan(id, castSeed, last?.cast[0].name);
            story = rng.Next(3);
            sound = (OnsetCue)rng.Next(3);
            weather = Range(.17f, .96f);
            activity = Range(.78f, 1.13f);
            openingSeconds = assessment ? Range(bounds.earliest, bounds.latest) : Range(2f, 4.5f);
            reactionSeconds = assessment ? Range(.62f, 3.75f) : Range(.45f, 1.35f);
            stability = assessment ? Range(73f, 95f) : 95f;
            lossRate = assessment ? Range(bounds.slowest, bounds.fastest) : .08f;
            firstCounter = rng.Next(2) == 0;
            minorInjury = rng.Next(1, 3);
            earlyResolution = assessment && bounds.allowEarlyResolution && (id == 1 || id == 2) && rng.Next(3) == 0;
            // A single early clearance or a complete first set, with further actions only as needed.
            backBlows = id != 1 ? 0 : earlyResolution ? rng.Next(1, 6) : 5;
            thrusts = id != 1 || earlyResolution ? 0 : assessment ? rng.Next(1, 6) : 3;

            marks = Permutation(rng);
            labels = Permutation(rng);
            variants = new[] { rng.Next(2), rng.Next(2), rng.Next(2) };
            // Draw an area on the first visit. Guarantee a change on immediate replay.
            // The close foreground, clothing, identifier and point of service vary independently.
            pairedReturn = last != null && !last.pairedReturn;
            bool south = pairedReturn ? !last.InConcourse : rng.Next(2) == 0;
            int visitor = south ? 0 : rng.Next(1, 3);
            marks[visitor] = 3;
            if (last != null && last.marks[0] == marks[0]) variants[0] = 1 - last.variants[0];

            // A free adult in a public aisle, not someone carrying a hot tray or supervising a child.
            helperSlot = rng.Next(2) == 0 ? 4 : 10;
            reactions = new WitnessPlan[CastRoster.WalkingCount];
            for (int i = 1; i < reactions.Length; ++i)
                reactions[i] = new WitnessPlan(rng, i, cast[i], CastRoster.PublicVenue(id),
                    i == helperSlot || i == CastRoster.OtherErrand(id));
            // The controlled Workshop always includes the packaging exercise. Some
            // assessments have no recovered part, so leaving care to search is never required.
            recoveryAvailable = id == 3 && (!assessment || !bounds.allowEarlyResolution || rng.Next(4)!=0);
        }

        static int[] Permutation(Random rng)
        {
            int[] data = { 0, 1, 2 };
            for (int i = 2; i > 0; --i)
            {
                int other = rng.Next(i + 1);
                (data[i], data[other]) = (data[other], data[i]);
            }
            return data;
        }

        public ScenarioDefinition CreateDefinition(float limit)
        {
            var original = ScenarioCatalog.All[scenario];
            var actions = new System.Collections.Generic.List<string>(original.actions);
            var instructions = new System.Collections.Generic.List<string>(original.instructions);
            if (earlyResolution)
            {
                // Only branch after a genuine change in this scripted patient's condition.
                int extra = actions.IndexOf(scenario == 1 ? "thrusts" : "tourniquet");
                if (extra >= 0) { actions.RemoveAt(extra); instructions.RemoveAt(extra); }
            }
            if (scenario == 3 && !recoveryAvailable)
            {
                int recovered = actions.IndexOf("preserve");
                if (recovered >= 0) { actions.RemoveAt(recovered); instructions.RemoveAt(recovered); }
                int observe = actions.IndexOf("monitor");
                if (observe >= 0)
                    instructions[observe] = "Staff could not recover the part safely. Stay with the worker. Recheck breathing and bleeding for EMS.";
            }
            return new ScenarioDefinition
            {
                id = original.id, title = original.title, location = original.location,
                scene = original.scene, normal = original.normal, incident = original.incident,
                symptoms = original.symptoms, actions = actions.ToArray(), instructions = instructions.ToArray(),
                timeLimit = float.IsInfinity(limit) || float.IsNaN(limit) || limit < 15f ? 180f : Math.Min(limit, 900f)
            };
        }

        public string Identifier(int clinicalIndex) => ((char)('A' + labels[clinicalIndex])).ToString();
        public bool IsHelper(int slot) => slot > 0 && slot < reactions.Length && reactions[slot].offersHelp;

        // The incident clock starts only after a cue the player can perceive.
        public bool RequiresSight(bool audible) => !certification || !audible;
    }

    public sealed class EmergencyDirector
    {
        readonly VisitPlan[] previous = new VisitPlan[5];
        readonly Random draws;
        public EmergencyDirector() : this(Environment.TickCount) { }
        public EmergencyDirector(int seed) => draws = new Random(seed);

        public VisitPlan Next(int scene, bool certification, IncidentBounds bounds)
        {
            if (scene < 0 || scene >= previous.Length) throw new ArgumentOutOfRangeException(nameof(scene));
            return previous[scene] = new VisitPlan(scene, certification, bounds, draws.Next(), previous[scene]);
        }

        // Optional checks and the explicitly labeled playback use their own independent instance.
        public static VisitPlan Rehearse(int scene, bool certification, int seed) =>
            new VisitPlan(scene, certification, IncidentBounds.Standard, seed, null);
    }
}
