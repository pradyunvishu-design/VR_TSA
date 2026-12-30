// Visual grip tracking is tested separately. Scene tests inject tracked trigger and pose samples.
using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    internal static class EquipmentDouble
    {
        internal static bool TryLid(this TreatmentManager care, int side, Transform hand, bool grip, bool down) => false;
        internal static void InterruptGrip(this TreatmentManager care, int index) { }
    }

    internal sealed class ControllerHands
    {
        public static int lostIndex = -1;
        public bool HasTracking(int index) => index != lostIndex;
        public bool Track(int index, InputDevice device, Transform hand, bool grip, bool trigger)
        {
            bool tracked = HasTracking(index);
            hand.gameObject.SetActive(tracked);
            return tracked;
        }
        public void Hide(int index, Transform grip) { if (grip) grip.gameObject.SetActive(false); }
        public void Pose(int index, InputDevice device, TreatmentTool held, bool grip, bool trigger,
                         bool pointing, string gesture = null) { }
    }
}
