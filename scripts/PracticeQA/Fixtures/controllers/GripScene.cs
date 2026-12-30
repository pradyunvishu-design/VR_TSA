// Managed scene double. No device, Unity transform, hand deformation or XR runtime.
using System;
using System.Linq;
using System.Collections.Generic;

namespace UnityEngine
{
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string value) { } }
    public class Object { public static implicit operator bool(Object item) => item != null; }
    public sealed record Vector3(float x, float y, float z)
    {
        public static Vector3 operator +(Vector3 a,Vector3 b) => b==null ? a : new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public float sqrMagnitude=>x*x+y*y+z*z;
        public static Vector3 forward => new(0,0,1);
        public static Vector3 zero => new(0,0,0);
        public static Vector3 operator *(Vector3 a, float s) => new(a.x*s, a.y*s, a.z*s);
    }
    public sealed record Quaternion(float x, float y, float z, float w)
    {
        public static Quaternion identity => new(0,0,0,1);
    }
    public class GameObject : Object
    {
        public GameObject(string name=""){}
        public Transform transform=>new();
        public bool activeSelf = true;
        public bool activeInHierarchy => activeSelf;
        public void SetActive(bool active) => activeSelf = active;
    }
    public class Transform : Object
    {
        public GameObject gameObject = new();
        public Transform parent;
        public List<Object> components = new();
        public T GetComponentInChildren<T>(bool includeInactive) where T: Object => GetComponent<T>();
        public T GetComponent<T>() where T: Object => components.OfType<T>().FirstOrDefault();
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public void SetLocalPositionAndRotation(Vector3 p, Quaternion q) { localPosition = p; localRotation = q; }
        public void SetParent(Transform p, bool keep) { if (keep) throw new Exception("Unmodelled operation"); parent = p; }
    }
    public class MonoBehaviour : Object
    {
        public string name;
        public Transform transform = new();
        public GameObject gameObject => transform.gameObject;
        public T[] GetComponentsInChildren<T>(bool inactive) => transform.components.OfType<T>().ToArray();
    }
    public class Camera : Object { public float fieldOfView=70f; }
    public class CharacterController : Object
    {
        public float height=1.8f;
        public Vector3 center=new(0,.9f,0);
    }
    public static class SubsystemManager
    {
        public static readonly List<XR.XRInputSubsystem> providers=new();
        public static void GetSubsystems(List<XR.XRInputSubsystem> systems) => systems.AddRange(providers);
    }
    public class Collider : Object { public bool enabled = true; }
    public static class Time { public static float deltaTime = 1/90f; }
}
namespace UnityEngine.XR
{
    public enum XRNode { Head }
    public enum TrackingOriginModeFlags { Unknown,Device,Floor,Unbounded }
    public class XRInputSubsystem
    {
        public bool running=true, accepts;
        public event Action<XRInputSubsystem> trackingOriginUpdated;
        public void Recenter()=>trackingOriginUpdated?.Invoke(this);
        public bool Watching=>trackingOriginUpdated!=null;
        public int calls;
        public TrackingOriginModeFlags actual;
        public TrackingOriginModeFlags GetTrackingOriginMode()=>actual;
        public bool TrySetTrackingOriginMode(TrackingOriginModeFlags desired)
        {
            ++calls;
            if (desired!=TrackingOriginModeFlags.Floor) throw new Exception("Wrong mode requested");
            return accepts;
        }
    }
    public static class InputDevices
    {
        public static InputDevice head=new();
        public static InputDevice GetDeviceAtXRNode(XRNode node)=>head;
    }
    [Flags] public enum InputTrackingState { None=0, Position=1,Rotation=2,Velocity=4 }
    public enum Usage { Tracked, Position, Rotation, Grip, Trigger, State }
    public static class CommonUsages
    {
        public const Usage trackingState=Usage.State,isTracked = Usage.Tracked, devicePosition = Usage.Position, deviceRotation = Usage.Rotation,
            grip = Usage.Grip, trigger = Usage.Trigger;
    }
    public sealed class InputDevice
    {
        public bool isValid = true, tracked = true, hasFlag = true, pos = true, rot = true, analog = true;
        public bool hasMask=true;
        public InputTrackingState flags=InputTrackingState.Position|InputTrackingState.Rotation;
        public bool TryGetFeatureValue(Usage kind,out InputTrackingState value)
        {value=flags; return hasMask && kind==Usage.State;}
        public Vector3 position=Vector3.zero;
        public Quaternion rotation = Quaternion.identity;
        public float grip = .62f, trigger = .17f;
        public bool TryGetFeatureValue(Usage kind, out Vector3 value) { value = position; return pos && kind == Usage.Position; }
        public bool TryGetFeatureValue(Usage kind, out Quaternion value) { value = rotation; return rot && kind == Usage.Rotation; }
        public bool TryGetFeatureValue(Usage kind, out bool value) { value = tracked; return hasFlag && kind == Usage.Tracked; }
        public bool TryGetFeatureValue(Usage kind, out float value)
        {
            value = kind == Usage.Grip ? grip : trigger;
            return analog;
        }
    }
}
namespace First180.Practice
{
    using UnityEngine;
    public class ResponderHand : MonoBehaviour
    {
        public static int mounted;
        public static bool unavailable;
        public bool Valid = true, left, pointing;
        public float grip, trigger;
        public string form;
        public Transform ToolAnchor = new(), Palm = new();
        public static ResponderHand Mount(Transform parent, bool isLeft)
        {
            if (unavailable) return null;
            var hand = new ResponderHand {left = isLeft};
            ++mounted;
            parent.components.Add(hand);
            return hand;
        }
        public void Pose(float g, float t, string id, bool point, float dt)
        {
            grip = g; trigger = t; form = id; pointing = point;
        }
    }
    public class FieldInstrument : MonoBehaviour
    {
        public static bool unavailable;
        public bool held;
        public Transform ContactPoint = new();
        public static FieldInstrument Mount(TreatmentTool tool) => unavailable ? null : new();
        public void SetHeld(bool value) => held = value;
    }
}
