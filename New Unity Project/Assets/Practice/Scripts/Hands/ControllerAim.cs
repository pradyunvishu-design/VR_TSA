using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem.XR;
#endif

namespace First180.Practice
{
    // An OpenXR aim pose is a ray. The grip pose remains the physical wrist.
    // Each provider reports both relative to the same tracking origin.
    internal sealed class ControllerAim
    {
#if ENABLE_INPUT_SYSTEM
        XRController source;
        PoseControl control;
        Transform aim;
        bool native;

        bool Sample(int index,Vector3 offset,Vector3 hand,out Vector3 position,out Quaternion rotation)
        {
            position=default;
            rotation=default;
            XRController device=index==0 ? XRController.leftHand : XRController.rightHand;
            if (device!=source)
            {
                source=device;
                control=source?.TryGetChildControl("pointer") as PoseControl ??
                    source?.TryGetChildControl("aimPose") as PoseControl;
            }
            if (device==null || !device.added || !device.enabled || control==null) return false;
            var pose=control.ReadValue();
            if (!pose.isTracked || !HeadTracking.Complete(pose.trackingState) ||
                !HeadTracking.Sane(pose.position,pose.rotation)) return false;
            position=pose.position+offset;
            rotation=pose.rotation;
            // Reject a stale pose from a different device or reference space.
            return (position-hand).sqrMagnitude<=.35f*.35f;
        }
#endif

        internal Transform Resolve(int index,Transform grip,Vector3 offset,bool busy)
        {
#if ENABLE_INPUT_SYSTEM
            var previous=source;
            bool valid=Sample(index,offset,grip.localPosition,out var p,out var q);
            // Never redirect a held action to a different ray without a fresh press.
            if (busy && native && (!valid || previous!=source)) return null;
            if (!busy) native=valid;
            if (native)
            {
                if (!aim) aim=new GameObject(index==0?"Left pointer":"Right pointer").transform;
                if (aim.parent!=grip.parent) aim.SetParent(grip.parent,false);
                aim.SetLocalPositionAndRotation(p,q);
                return aim;
            }
#endif
            return grip;
        }

        internal void Reset()
        {
#if ENABLE_INPUT_SYSTEM
            source=null;
            control=null;
            native=false;
#endif
        }
    }
}
