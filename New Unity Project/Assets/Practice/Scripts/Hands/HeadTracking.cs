using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    // Each rig has a single origin. A device-space origin has no floor, so both
    // hands must receive exactly the same calibrated offset as the headset.
    internal sealed class HeadTracking
    {
        readonly List<XRInputSubsystem> systems=new List<XRInputSubsystem>(2);
        XRInputSubsystem source;
        TrackingOriginModeFlags mode;
        bool saved,recenter;
        void Changed(XRInputSubsystem subsystem) { if (subsystem==source) recenter=true; }
        void Disconnect()
        {
            if (source!=null) source.trackingOriginUpdated-=Changed;
            source=null;
            RequestedFloor=false;
            recenter=true;
        }
        Vector3 headRest,bodyRest;
        Quaternion rotationRest;
        float heightRest;
        public Vector3 Offset { get; private set; }
        public bool RequestedFloor { get; private set; }
        internal bool Calibrated => saved;

        internal static bool Complete(InputTrackingState mask)
        {
            const InputTrackingState pose=InputTrackingState.Rotation | InputTrackingState.Position;
            return (mask & pose)==pose;
        }

        internal static bool ReadPose(InputDevice device,out Vector3 position,out Quaternion rotation)
        {
            position=default;
            rotation=default;
            if (!device.isValid || device.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked) && !tracked ||
                device.TryGetFeatureValue(CommonUsages.trackingState,out InputTrackingState flags) && !Complete(flags) ||
                !device.TryGetFeatureValue(CommonUsages.devicePosition,out position) ||
                !device.TryGetFeatureValue(CommonUsages.deviceRotation,out rotation)) return false;
            return Sane(position,rotation);
        }

        internal static bool Sane(Vector3 position,Quaternion rotation)
        {
            float q=rotation.x*rotation.x+rotation.y*rotation.y+rotation.z*rotation.z+rotation.w*rotation.w;
            return q>.96f && q<1.04f && float.IsFinite(position.x) && float.IsFinite(position.y) && float.IsFinite(position.z);
        }

        bool SelectOrigin(out TrackingOriginModeFlags actual)
        {
            actual=TrackingOriginModeFlags.Unknown;
            if (source==null || !source.running)
            {
                Disconnect();
                systems.Clear();
                SubsystemManager.GetSubsystems(systems);
                foreach(var candidate in systems)
                {
                    if (!candidate.running) continue;
                    source=candidate;
                    source.trackingOriginUpdated+=Changed;
                    RequestedFloor=candidate.TrySetTrackingOriginMode(TrackingOriginModeFlags.Floor);
                    break;
                }
            }
            if (source==null) return false;
            // Even a successful request may be applied asynchronously.
            actual=source.GetTrackingOriginMode();
            return actual==TrackingOriginModeFlags.Floor || actual==TrackingOriginModeFlags.Device;
        }

        internal bool Follow(Transform head,CharacterController body,float deviceHeight,out bool changed)
        {
            changed=false;
            if (!head || !body || !SelectOrigin(out var actual)) return false;
            var headset=InputDevices.GetDeviceAtXRNode(XRNode.Head);
            if (!ReadPose(headset,out var position,out var rotation)) return false;
            if (!saved)
            {
                headRest=head.localPosition;
                rotationRest=head.localRotation;
                heightRest=body.height;
                bodyRest=body.center;
            }
            bool reset=recenter || mode!=actual;
            var y=actual==TrackingOriginModeFlags.Device ? deviceHeight : 0f;
            if (!float.IsFinite(y) || y<0 || y>2.2f) return false;
            changed=saved && (reset || Offset.y!=y);
            var previous=head.localPosition;
            // Align the session entry with the existing spawn. A provider restart
            // preserves the previous horizontal view without moving the player.
            float x=!saved ? -position.x : reset ? previous.x-position.x : Offset.x;
            float z=!saved ? -position.z : reset ? previous.z-position.z : Offset.z;
            Offset=new Vector3(x,y,z);
            mode=actual;
            recenter=false;
            saved=true;
            head.SetLocalPositionAndRotation(position+Offset,rotation);
            return true;
        }

        internal void Restore(Transform head,CharacterController body)
        {
            if (saved)
            {
                if (head) head.SetLocalPositionAndRotation(headRest,rotationRest);
                if (body) { body.height=heightRest; body.center=bodyRest; }
            }
            saved=RequestedFloor=false;
            Offset=default;
            mode=TrackingOriginModeFlags.Unknown;
            Disconnect();
            systems.Clear();
        }
    }
}
