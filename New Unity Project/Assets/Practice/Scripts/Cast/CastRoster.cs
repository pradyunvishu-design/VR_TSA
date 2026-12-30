using System;

namespace First180.Practice
{
    // Physical stature is taken from the supplied Blender handoff, not inferred from mesh bounds.
    // An eligible case is a responsive adult. Smaller family members never inherit adult drills.
    public sealed class CastMember
    {
        public readonly string name;
        public readonly int months;
        public readonly float height;
        public bool Adult => months >= 18 * 12;
        public bool Infant => months < 24;
        public bool Child => months >= 24 && months < 13 * 12;
        public bool Teen => months >= 13 * 12 && !Adult;

        internal CastMember(string name, int age, float stature, bool inMonths = false)
        {
            this.name = name;
            months = inMonths ? age : age * 12;
            height = stature;
        }
    }

    public static class CastRoster
    {
        public static readonly CastMember[] Members =
        {
            new CastMember("Olivia", 26, 1.6764f), new CastMember("Amara", 34, 1.727f),
            new CastMember("Sofia", 42, 1.626f), new CastMember("Evelyn", 58, 1.651f),
            new CastMember("Ethan", 28, 1.829f), new CastMember("Marcus", 39, 1.880f),
            new CastMember("Daniel", 52, 1.778f), new CastMember("Maya", 16, 1.626f),
            new CastMember("Noah", 15, 1.702f), new CastMember("Ava", 8, 1.270f),
            new CastMember("Lucas", 6, 1.168f), new CastMember("Isla", 9, .711f, true)
        };

        public const int WalkingCount = 12;
        public const int FamilyHost = 7;
        public const int FamilyGuest = 8;
        public const int FirstWitness = 3;
        public const int Nursery = 12;
        public static bool PublicVenue(int scene) => scene == 0 || scene == 1 || scene == 4;
        public static int OtherErrand(int scene) => scene == 1 || scene == 2 ? 1 : 2;
        public static CastMember Find(string name) => Array.Find(Members, m => m.name == name);

        // The first three positions correspond to actual scene patient IDs, then the
        // nine existing witness lanes. A supervised infant can join the stationary pair.
        // Keep repeated faces on different sides of the building, with distinct jobs.
        public static CastMember[] Plan(int scene, int seed, string previousLead)
        {
            if (scene < 0 || scene >= ScenarioCatalog.All.Length) throw new ArgumentOutOfRangeException(nameof(scene));
            var random = new Random(seed);
            var adults = Shuffle(Array.FindAll(Members, m => m.Adult), random);
            var teens = Shuffle(Array.FindAll(Members, m => m.Teen), random);
            var children = Shuffle(Array.FindAll(Members, m => m.Child), random);
            if (adults[0].name == previousLead)
            {
                int j = random.Next(1, adults.Length);
                (adults[0], adults[j]) = (adults[j], adults[0]);
            }
            var plan = new CastMember[(scene == 0 || scene == 1) ? WalkingCount + 1 : WalkingCount];
            int peer = OtherErrand(scene);
            plan[0] = adults[0];
            plan[peer] = adults[1];
            plan[3] = adults[2]; // Staff at the service point.
            plan[FamilyHost] = adults[3];
            plan[6] = adults[4]; // Working runner.
            plan[11] = adults[5]; // Handling an item.
            plan[4] = adults[6];
            if (PublicVenue(scene))
            {
                plan[3 - peer] = teens[0];
                plan[5] = teens[1];
                plan[FamilyGuest] = children[0];
                plan[9] = adults[2];
                plan[10] = adults[6];
                if (plan.Length > Nursery) plan[Nursery] = Find("Isla");
            }
            else
            {
                // No minors on loading or fabrication floors, even in the visitor lanes.
                plan[3 - peer] = adults[5];
                plan[5] = adults[1];
                plan[FamilyGuest] = adults[6];
                plan[9] = adults[2];
                plan[10] = adults[4];
            }
            return plan;
        }

        public static CastMember[] Gallery(int seed)
        {
            var adults = Array.FindAll(Members, member => member.Adult);
            Shuffle(adults, new Random(seed));
            Array.Resize(ref adults, 5);
            return adults;
        }

        public static CastMember[] Seated(int scene, int seed, CastMember[] walking, int count)
        {
            if (count <= 0) return Array.Empty<CastMember>();
            if (walking == null || walking.Length < WalkingCount)
                throw new ArgumentException("Walking assignments are required before seating.", nameof(walking));
            // The guest by the entrance should never look like the person the learner is looking for.
            // Avoid the nearby supervisor and carried-item role on this side of the floor.
            var deck = Array.FindAll(Members, m => m.Adult && m != walking[0] &&
                m != walking[FamilyHost] && m != walking[11]);
            var random = new Random(unchecked(seed + 7919 * (scene + 1)));
            Shuffle(deck, random);
            var seated = new CastMember[count];
            for (int i = 0; i < count; ++i)
                seated[i] = deck[i % deck.Length];
            return seated;
        }

        static CastMember[] Shuffle(CastMember[] deck, Random random)
        {
            for (int i = deck.Length - 1; i > 0; --i)
            {
                int j = random.Next(i + 1);
                (deck[i], deck[j]) = (deck[j], deck[i]);
            }
            return deck;
        }
    }
}
