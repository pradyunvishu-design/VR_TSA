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
                // A second appearance of the peer at the east windows stays
                // clear of their possible errand at the southern counter.
                plan[5] = adults[2];
                plan[FamilyGuest] = adults[6];
                plan[9] = adults[1];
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

        public static CastMember[] Seated(int scene, int seed, CastMember[] walking, int count,
            bool peerAtSecondCounter = true)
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
            SeparateMatches(deck, walking, scene, count, peerAtSecondCounter);
            var seated = new CastMember[count];
            for (int i = 0; i < count; ++i)
                seated[i] = deck[i % deck.Length];
            return seated;
        }

        static void SeparateMatches(CastMember[] deck, CastMember[] walking, int scene, int count,
            bool peerAtSecondCounter)
        {
            // Repair only nearby duplicates. Prefer an unused guest or a swap
            // that resolves two conflicts. No additional draws affect the visit.
            int used = Math.Min(count, deck.Length);
            for (int i = 0; i < used; ++i)
            {
                if (!Nearby(i, deck[i])) continue;
                int partner = -1;
                for (int j = deck.Length - 1; j >= 0; --j)
                {
                    if (Nearby(i, deck[j]) || (j < used && Nearby(j, deck[i]))) continue;
                    if (j >= used || Nearby(j, deck[j])) { partner = j; break; }
                    if (partner < 0) partner = j;
                }
                if (partner >= 0) (deck[i], deck[partner]) = (deck[partner], deck[i]);
            }

            // Café seat 1 trades remarks with walkers 6 and 9 across a wider gap
            // (3.48 m). Repair this after the close pairs so other seats can stay
            // put. Both walkers fit seat 2 or 3 and only two guests can match.
            if (scene == 0 && used > 1 && ConversationPartner(deck[1]))
            {
                int swap = ConversationPartner(deck[2]) ? 3 : 2;
                (deck[1], deck[swap]) = (deck[swap], deck[1]);
            }

            bool ConversationPartner(CastMember guest) => guest == walking[6] || guest == walking[9];

            // The named seats lie within three metres of these ordinary
            // lanes. scripts/PerformanceStudy/Seating verifies the source paths.
            bool Nearby(int seat, CastMember guest) => (scene, seat) switch
            {
                (0, 0) or (1, 0) or (4, 2) => guest == walking[9],
                (2, 2) or (3, 1) or (4, 0) => guest == walking[10],
                (0, 3) => guest == walking[4] || (peerAtSecondCounter && guest == walking[OtherErrand(scene)]),
                (1, 2) => guest == walking[OtherErrand(scene)],
                (1, 3) => peerAtSecondCounter && guest == walking[OtherErrand(scene)],
                _ => false
            };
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
