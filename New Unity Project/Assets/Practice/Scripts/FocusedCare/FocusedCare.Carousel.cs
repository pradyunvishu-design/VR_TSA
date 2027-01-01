using UnityEngine;

namespace First180.Practice
{
    public sealed partial class FocusedCare
    {
        // One inventory cursor for both panels. Physical stock is owned by TreatmentManager.
        int stockMask, selected = -1;
        bool offered, expanded;
        float pickedAt;
        InstrumentPreview previews;
        public bool Browsing => expanded && HasSupplies;
        internal bool HasSupplies => stockMask != 0 && FreeHands;
        bool FreeHands => Active && !room.Paused && !session.landingPreview && !care.held &&
            !care.Checking && !care.Anchored() && !(room.Talk && room.Talk.OwnsInput);
        internal float Reveal => session.reducedMotion ? 1 :
            Mathf.SmoothStep(0, 1, (Time.unscaledTime - pickedAt) / .23f);

        void ResetSelection()
        {
            offered = expanded = false;
            selected = -1;
            stockMask = 0;
        }

        void RefreshSelection()
        {
            if (!FreeHands) return;
            int mask = 0;
            for (int i = 0; i < SlotCount; i++)
                if (Source(i)) mask |= 1 << i;
            stockMask = mask;
            if (mask == 0)
            {
                ResetSelection();
                return;
            }
            if (selected < 0 || (mask & (1 << selected)) == 0)
                selected = Neighbour(-1, 1);
            if (!offered)
            {
                offered = expanded = true;
                pickedAt = Time.unscaledTime;
            }
            if (!Browsing) return;
            previews ??= new InstrumentPreview();
            for (int i = -1; i <= 1; ++i)
            {
                int slot = DisplaySlot(i);
                if (slot >= 0) previews.Render(slot, Source(slot), i == 0 ? Reveal : 0);
            }
        }

        int Neighbour(int start, int direction)
        {
            for (int j = 1; j <= SlotCount; j++)
            {
                int slot = (start + SlotCount + direction * j) % SlotCount;
                if ((stockMask & (1 << slot)) != 0) return slot;
            }
            return -1;
        }

        // With two choices, show only one neighbour. Never invent extra copies.
        public int DisplaySlot(int offset)
        {
            if (!Browsing || selected < 0 || offset < -1 || offset > 1) return -1;
            if (offset == 0) return selected;
            int slot = Neighbour(selected, offset);
            return slot == selected || offset < 0 && slot == Neighbour(selected, 1) ? -1 : slot;
        }

        internal Texture Preview(int slot) => slot < 0 ? null : previews?.Image(slot);

        internal void Fold(bool folded)
        {
            offered = true;
            expanded = !folded;
            if (expanded) pickedAt = Time.unscaledTime;
            StopOverview();
        }

        public bool Browse(int direction)
        {
            if (!HasSupplies || direction == 0) return false;
            if (expanded) selected = Neighbour(selected, direction > 0 ? 1 : -1);
            Fold(false);
            return true;
        }

        internal bool Choose(int slot, Transform hand)
        {
            if (slot < 0 || slot != DisplaySlot(0) || !CanTake(slot)) return false;
            return Take(slot, hand);
        }

        void OnDestroy()
        {
            previews?.Dispose();
            ReleasePortrait();
        }
    }
}
