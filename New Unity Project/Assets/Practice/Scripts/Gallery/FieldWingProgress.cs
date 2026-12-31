using System;

namespace First180.Practice
{
    // Pure exploration state for the optional Field Skills Wing. It is kept
    // separate from clinical scores, mastery and certification so collecting
    // notes can never award or change assessment credit.
    public sealed class FieldWingProgress
    {
        public const int Count = 5;
        readonly bool[] logged = new bool[Count];

        public bool Has(int id) => (uint)id < Count && logged[id];

        public int Logged
        {
            get
            {
                int total = 0;
                for (int i = 0; i < Count; ++i) if (logged[i]) ++total;
                return total;
            }
        }

        public bool Complete => Logged == Count;

        public int Mask
        {
            get
            {
                int mask = 0;
                for (int i = 0; i < Count; ++i) if (logged[i]) mask |= 1 << i;
                return mask;
            }
        }

        public bool Collect(int id)
        {
            if ((uint)id >= Count || logged[id]) return false;
            logged[id] = true;
            return true;
        }

        public void Restore(int mask)
        {
            for (int i = 0; i < Count; ++i) logged[i] = (mask & (1 << i)) != 0;
        }

        public int NextMissing()
        {
            for (int i = 0; i < Count; ++i) if (!logged[i]) return i;
            return -1;
        }

        public static string Title(int id) => id switch
        {
            0 => "Switchback Coffee",
            1 => "Relay Hall",
            2 => "Parcel Exchange",
            3 => "Fabrication Workshop",
            4 => "North Ridge",
            _ => "Field note"
        };

        public static string Note(int id) => id switch
        {
            0 => "Field note 01 — Switchback Coffee: the first exhibit on the left side of the gallery. Look for the window, then step through its doorway.",
            1 => "Field note 02 — Relay Hall: the second exhibit on the left. Lunch rush, tray line and a busy south commons.",
            2 => "Field note 03 — Parcel Exchange: straight ahead at the centre of the exhibit arc. The loading lane runs between the two van bays.",
            3 => "Field note 04 — Fabrication Workshop: the first exhibit on the right. The fitting benches sit beside the guarded inspection cell.",
            4 => "Field note 05 — North Ridge: the far-right exhibit. The refuge, lookout and wind gauge wait beyond its doorway.",
            _ => "Every exhibit has a story. Explore the gallery and the south wing to find them."
        };

        public string NextHint
        {
            get
            {
                int next = NextMissing();
                return next < 0 ? "Field Guide complete — all five notes logged." :
                    "Next field note: " + Title(next) + " exhibit in the gallery.";
            }
        }
    }
}
