using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class FocusedCare
    {
        // Display order is fixed across all five diagnoses. Special procedures still use
        // hand poses, the owner's pouch or the recovery table in the original scene.
        public const int SlotCount = 6;
        static readonly string[] Names = { "Gloves", "Dressing", "Strap", "Check card", "Gauze", "Dry layer" };
        static readonly string[] Actions = { "safety", "pressure", "tourniquet", "monitor", "protect", "shelter" };
        static readonly int[] CaseSlots = { 0, 1, 2, 5, 4, -1 };
        readonly TreatmentTool[] stored = new TreatmentTool[SlotCount];
        TreatmentTool[] shelves;
        TreatmentTool carried;

        public string Label(int slot) => (uint)slot < SlotCount ? Names[slot] : "";
        public string Status
        {
            get
            {
                if (!Active) return "Room view";
                if (care.held) return "Hands occupied";
                if (!room.Assessment) return "Training supplies";
                for (int i = 0; i < SlotCount; i++) if (CanTake(i)) return "Available supplies";
                for (int i = 0; i < 2; i++)
                {
                    var kit = care.Kit(i);
                    if (kit && (kit.Assigned || kit.InTransit)) return "Case in transit";
                    if (kit && kit.Delivered && !kit.Open) return "Case closed";
                }
                return "No supplies here";
            }
        }

        void EnsureTray()
        {
            if (shelves != null) return;
            // Collect once, after stock replacement. Exclude personal property, attached
            // gear, station handles and case stock, even if the lids happen to be open.
            var stock = new List<TreatmentTool>();
            foreach (var item in FindObjectsByType<TreatmentTool>())
            {
                if (item.gameObject.scene != room.gameObject.scene || item.PersonalDevice ||
                    item.WearableGesture || item.StationGrip || item.Fitted || SlotOf(item) < 0 ||
                    InKit(item)) continue;
                stock.Add(item);
            }
            shelves = stock.ToArray();
        }

        static int SlotOf(TreatmentTool item)
        {
            for (int i = 0; i < SlotCount; i++) if (item.actionId == Actions[i]) return i;
            return -1;
        }

        bool InKit(TreatmentTool tool)
        {
            int slot = SlotOf(tool);
            if (slot < 0 || CaseSlots[slot] < 0) return false;
            for (int i = 0; i < 2; i++)
            {
                var kit = care.Kit(i);
                if (kit && kit.Item(CaseSlots[slot]) == tool) return true;
            }
            return false;
        }

        // A manually retrieved item comes to the tray only if carried to the bedside.
        // Keep the original object off its shelf while parked, never a second copy.
        void TrackStock(bool working)
        {
            if (!room.Assessment) return;
            if (carried && !carried.Held)
            {
                int slot = SlotOf(carried);
                if (working && slot >= 0 && !stored[slot] && care.AvailableTool(carried))
                {
                    stored[slot] = carried;
                    carried.gameObject.SetActive(false);
                }
                carried = null;
            }
            if (!working || !care.held || care.held == carried) return;
            var tool = care.held;
            if (!tool.PersonalDevice && !tool.Fitted && !tool.StationGrip && SlotOf(tool) >= 0 && !InKit(tool))
                carried = tool;
        }

        void EmptyTray()
        {
            carried = null;
            for (int slot = 0; slot < SlotCount; slot++)
            {
                if (stored[slot]) stored[slot].gameObject.SetActive(true);
                stored[slot] = null;
            }
        }

        public bool CanTake(int slot) => EligibleSlot(slot) && Source(slot);
        bool EligibleSlot(int slot) =>
            (uint)slot < SlotCount && Active && !care.held && !care.Checking &&
            !(room.Talk && room.Talk.OwnsInput);

        TreatmentTool Source(int slot)
        {
            if (stored[slot]) return stored[slot];
            // Fixed stock is within reach from the start of a guided attempt.
            if (!room.Assessment && shelves != null)
                foreach (var item in shelves)
                    if (item && item.actionId == Actions[slot] && care.AvailableTool(item)) return item;
            int pocket = CaseSlots[slot];
            if (pocket < 0) return null;
            for (int i = 0; i < 2; i++)
            {
                var kit = care.Kit(i);
                if (!kit || !kit.Available || !kit.Open || kit.Assigned) continue;
                if (room.Assessment && (!kit.Delivered ||
                    Vector3.ProjectOnPlane(kit.transform.position - eye.transform.position,
                        Vector3.up).sqrMagnitude > 4.5f * 4.5f)) continue;
                var item = kit.Item(pocket);
                if (care.AvailableTool(item)) return item;
            }
            return null;
        }

        public bool Take(int slot, Transform hand)
        {
            if (!hand || !EligibleSlot(slot)) return false;
            var tool = Source(slot);
            if (!tool) return false;
            bool parked = stored[slot] == tool;
            if (parked) tool.gameObject.SetActive(true);
            care.Grab(tool, hand);
            if (care.held != tool)
            {
                if (parked) tool.gameObject.SetActive(false);
                return false;
            }
            if (parked) stored[slot] = null;
            TrackStock(true);
            StopOverview();
            return true;
        }
    }
}
