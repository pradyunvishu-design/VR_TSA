using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        // These keys only change the shape of an empty hand. No cart object
        // moves and the examination, stance, rhythm and contact gates remain.
        static readonly (string id, string label)[] Poses =
        {
            ("backblows","Back blow"), ("loosen","Band release"),
            ("rub","Rub"), ("thrusts","Abdominal thrust")
        };
        readonly TreatmentTool[] handActions = new TreatmentTool[Poses.Length];
        internal static int HandActionCount => Poses.Length;
        internal static string HandLabel(int i) => Poses[i].label;

        bool HandsFree()
        {
            BindTargets();
            if (!room || room.Suspended || !room.EmergencyActive || room.encounter == null ||
                room.encounter.Finished || room.SelectingPatient || room.SelectingCondition ||
                room.Talk && room.Talk.OwnsInput || held || !Portable()) return false;
            foreach (var kit in kits) if (kit && kit.Hand >= 0) return false;
            return true;
        }

        internal bool TakeHandAction(int index, Transform hand)
        {
            if ((uint)index >= (uint)Poses.Length || !hand || !HandsFree()) return false;
            var tool = handActions[index];
            if (!tool)
            {
                var pose = Poses[index];
                var key = new GameObject(pose.label);
                key.transform.SetParent(transform, false);
                tool = key.AddComponent<TreatmentTool>();
                tool.actionId = pose.id;
                tool.holdSeconds = IsAirway(pose.id) ? 3f : 2f;
                tool.WearableGesture = true;
                tool.Prepare();
                handActions[index] = tool;
            }
            else tool.gameObject.SetActive(true);
            if (tool.Gesture && tool.Art) Grab(tool, hand);
            if (held == tool) return true;
            tool.gameObject.SetActive(false);
            status = "Hand pose unavailable. Check the response station.";
            return false;
        }
    }
}
