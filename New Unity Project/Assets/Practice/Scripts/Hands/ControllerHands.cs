using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    // Kept on the rig. Only allocate glove renderers once, when a controller is actually tracked.
    internal sealed class ControllerHands
    {
        readonly ResponderHand[] visuals = new ResponderHand[2];
        readonly bool[] resolved = new bool[2];
        readonly bool[] waitForRelease = new bool[2];
        readonly bool[] visible = new bool[2];

        public bool HasTracking(int index) => visible[index];
        public ResponderHand this[int index] => visible[index] ? visuals[index] : null;

        public bool Track(int index, InputDevice device, Transform grip, bool squeezed, bool pressed)
        {
            if (!device.isValid || (device.TryGetFeatureValue(CommonUsages.isTracked, out bool tracked) && !tracked) ||
                !device.TryGetFeatureValue(CommonUsages.devicePosition, out Vector3 position) ||
                !device.TryGetFeatureValue(CommonUsages.deviceRotation, out Quaternion rotation))
            {
                Hide(index, grip);
                return false;
            }
            if (waitForRelease[index] && (squeezed || pressed)) return false;
            grip.SetLocalPositionAndRotation(position, rotation);
            if (!visible[index])
            {
                grip.gameObject.SetActive(true);
                visible[index] = true;
            }
            if (!resolved[index])
            {
                resolved[index] = true;
                visuals[index] = ResponderHand.Mount(grip, index == 0);
            }
            waitForRelease[index] = false;
            return true;
        }

        public void Hide(int index, Transform grip)
        {
            if (visible[index]) waitForRelease[index] = true;
            visible[index] = false;
            if (grip && grip.gameObject.activeSelf) grip.gameObject.SetActive(false);
        }

        public void Pose(int index, InputDevice device, TreatmentTool held, bool grip, bool trigger,
            bool pointing, string gesture = null)
        {
            var hand = this[index];
            if (!hand || !hand.Valid) return;
            if (!device.TryGetFeatureValue(CommonUsages.grip, out float gripAmount)) gripAmount = grip ? 1 : 0;
            if (!device.TryGetFeatureValue(CommonUsages.trigger, out float triggerAmount)) triggerAmount = trigger ? 1 : 0;
            string form = held ? held.StationGrip ? "pinch" : held.actionId : gesture;
            hand.Pose(gripAmount, triggerAmount, form, string.IsNullOrEmpty(form) && pointing, Time.deltaTime);
        }
    }
}
