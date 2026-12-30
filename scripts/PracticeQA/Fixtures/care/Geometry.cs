// Managed transforms for procedure input traces. No Unity skinning or device runtime.
// Metres, unit scales, y-up, positive local z. Use System.Numerics for rotation math.
using System;
using System.Collections.Generic;
using System.Linq;
using V = System.Numerics.Vector3;
using Q = System.Numerics.Quaternion;
using Matrix = System.Numerics.Matrix4x4;

namespace UnityEngine
{
    public struct Vector3
    {
        public float x;
        public float y;
        public float z;
        public static bool operator ==(Vector3 a, Vector3 b) => (a-b).sqrMagnitude<1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a==b);
        public override bool Equals(object obj) => obj is Vector3 p && p.v.Equals(v);
        public override int GetHashCode() => v.GetHashCode();
        public void Normalize() { this=normalized; }
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 forward => new(0,0,1);
        public static Vector3 back => new(0,0,-1);
        public static Vector3 right => new(1,0,0);
        public static Vector3 left => new(-1,0,0);
        public static Vector3 up => new(0,1,0);
        public static Vector3 down => new(0,-1,0);
        public static Vector3 zero => default;
        internal V v => new(x, y, z);
        internal static Vector3 From(V a) => new(a.X, a.Y, a.Z);
        public float magnitude => v.Length();
        public float sqrMagnitude => v.LengthSquared();
        public Vector3 normalized => magnitude > .00001f ? this / magnitude : zero;
        public static Vector3 operator *(Vector3 a, float f) => From(a.v * f);
        public static Vector3 operator *(float f, Vector3 a) => a * f;
        public static Vector3 operator /(Vector3 a, float f) => From(a.v / f);
        public static Vector3 operator +(Vector3 a, Vector3 b) => From(a.v + b.v);
        public static Vector3 operator -(Vector3 a, Vector3 b) => From(a.v - b.v);
        public static Vector3 operator -(Vector3 a) => From(-a.v);
        public static float Dot(Vector3 a, Vector3 b) => V.Dot(a.v, b.v);
        public static Vector3 Cross(Vector3 a, Vector3 b) => From(V.Cross(a.v,b.v));
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v - n * Dot(n, v) / n.sqrMagnitude;
        public static float Distance(Vector3 a, Vector3 b) => (a-b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => From(V.Lerp(a.v, b.v, Mathf.Clamp01(t)));
    }
    public readonly struct Quaternion
    {
        public readonly float x;
        public readonly float y;
        public readonly float z;
        public readonly float w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        internal Q q => new(x,y,z,w);
        static Quaternion From(Q a) => new(a.X,a.Y,a.Z,a.W);
        public static Quaternion identity => new(0,0,0,1);
        public static Quaternion AngleAxis(float angle, Vector3 axis) =>
            From(Q.CreateFromAxisAngle(axis.normalized.v,angle*Mathf.Deg2Rad));
        public static Quaternion Inverse(Quaternion a) => From(Q.Inverse(a.q));
        public static Quaternion operator *(Quaternion a, Quaternion b) => From(a.q*b.q);
        public static Vector3 operator *(Quaternion a, Vector3 v) => Vector3.From(V.Transform(v.v, a.q));
        public static Quaternion Slerp(Quaternion a, Quaternion b, float t) =>
            From(Q.Slerp(a.q,b.q,Mathf.Clamp01(t)));
        public static Quaternion Euler(float x, float y, float z) =>
            From(Q.CreateFromYawPitchRoll(y * Mathf.Deg2Rad,x * Mathf.Deg2Rad,z * Mathf.Deg2Rad));
        public static Quaternion LookRotation(Vector3 f, Vector3 up)
        {
            f = f.normalized;
            var r = Vector3.Cross(up, f).normalized;
            var u = Vector3.Cross(f,r);
            return From(Q.CreateFromRotationMatrix(new Matrix(
                r.x,r.y,r.z,0, u.x,u.y,u.z,0, f.x,f.y,f.z,0, 0,0,0,1)));
        }
    }
    public static class Mathf
    {
        public const float Deg2Rad = MathF.PI/180f, Rad2Deg = 180f/MathF.PI;
        public static float Atan2(float a,float b) => MathF.Atan2(a,b);
        public static float Abs(float v) => MathF.Abs(v);
        public static float Exp(float v) => MathF.Exp(v);
        public static float Max(float a, float b) => MathF.Max(a,b);
        public static float Min(float a, float b) => MathF.Min(a,b);
        public static float Clamp(float a, float lo, float hi) => Math.Clamp(a,lo,hi);
        public static float Clamp01(float a) => Math.Clamp(a,0,1);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static int CeilToInt(float a) => (int)MathF.Ceiling(a);
        public static int RoundToInt(float a) => (int)MathF.Round(a);
    }
    public readonly struct Ray
    {
        public readonly Vector3 origin;
        public readonly Vector3 direction;
        public Ray(Vector3 origin, Vector3 direction) { this.origin = origin; this.direction = direction; }
    }
    public readonly struct RaycastHit
    {
        public readonly Collider collider;
        public readonly float distance;
        public RaycastHit(Collider collider,float distance=0) { this.collider = collider; this.distance=distance; }
    }
    public enum QueryTriggerInteraction { Ignore, Collide }
    public static class Physics
    {
        public const int DefaultRaycastLayers = 0;
        public static Collider barrier;

        // The desktop pickup ray uses isolated trigger proxies for the tiny
        // managed scene. Unity's actual world masks and bounds need Play Mode.
        public static bool Raycast(Ray ray,out RaycastHit hit,float range,int layers,QueryTriggerInteraction interaction)
        {
            hit=default;
            if (barrier) { hit=new(barrier,.01f);return true; }
            foreach (var shape in Object.FindObjectsByType<Collider>())
            {
                if (!shape.enabled || !shape.gameObject.activeInHierarchy) continue;
                var to=shape.transform.position-ray.origin;
                var along=Vector3.Dot(to,ray.direction);
                if (along<0 || along>range || (to-ray.direction*along).sqrMagnitude>.055f*.055f) continue;
                hit=new(shape,along);
                range=along;
            }
            return hit.collider;
        }
        public static bool Linecast(Vector3 a,Vector3 b,out RaycastHit hit,int layers,QueryTriggerInteraction interaction)
        {hit=new(barrier);return barrier;}
        public static bool Raycast(Vector3 from, Vector3 delta, out RaycastHit hit, float range,
            int layers, QueryTriggerInteraction interaction) { hit = new(barrier); return barrier; }
    }
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string value) {} }
    public class Object
    {
        public static implicit operator bool(Object obj) => obj != null;
        public static List<Object> scene = new();
        public static T[] FindObjectsByType<T>() where T:Object => scene.OfType<T>().ToArray();
    }
    public interface IAwake { void InitForTest(); }
    public class GameObject : Object
    {
        public bool activeInHierarchy = true;
        public readonly string name;
        public readonly Transform transform;
        public GameObject() {}
        public GameObject(string name)
        {
            this.name=name;
            transform=new Transform { gameObject=this };
        }
        public T AddComponent<T>() where T:MonoBehaviour, new()
        {
            var c = new T { name=name, transform=transform };
            transform.parts.Add(c);
            if (c is IAwake t) t.InitForTest();
            return c;
        }
        public void SetActive(bool active) => activeInHierarchy = active;
    }
    public class Transform : Object
    {
        public GameObject gameObject = new();
        public Transform parent;
        public Vector3 localPosition;
        public Quaternion localRotation = Quaternion.identity;
        public List<Object> parts = new();
        public T GetComponent<T>() where T:Object => parts.OfType<T>().FirstOrDefault();
        public T GetComponentInChildren<T>(bool includeInactive) where T:Object => GetComponent<T>();
        public bool IsChildOf(Transform t)=>t==this || parent && parent.IsChildOf(t);
        public void SetParent(Transform p, bool world)
        {
            var pos = position; var rot = rotation;
            parent = p;
            if (world) { position = pos; rotation = rot; }
        }
        public Vector3 position
        {
            get => parent ? parent.TransformPoint(localPosition) : localPosition;
            set => localPosition = parent ? parent.InverseTransformPoint(value) : value;
        }
        public Quaternion rotation
        {
            get => parent ? parent.rotation * localRotation : localRotation;
            set => localRotation = parent ? Quaternion.Inverse(parent.rotation) * value : value;
        }
        public Vector3 TransformPoint(Vector3 p) => position + rotation * p;
        public Vector3 InverseTransformPoint(Vector3 p) => Quaternion.Inverse(rotation) * (p - position);
        public Vector3 forward => rotation * Vector3.forward;
        public Vector3 up => rotation * Vector3.up;
        public Vector3 right => rotation * Vector3.right;
        public void SetPositionAndRotation(Vector3 p, Quaternion r) { position=p;rotation=r; }
        public void SetLocalPositionAndRotation(Vector3 p, Quaternion r) { localPosition = p; localRotation = r; }
    }
    public class MonoBehaviour : Object
    {
        public string name;
        public Transform transform = new();
        public GameObject gameObject => transform.gameObject;
        public bool isActiveAndEnabled => gameObject.activeInHierarchy;
        public T GetComponent<T>() where T:Object => transform.GetComponent<T>();
        public T GetComponentInParent<T>() where T:Object => GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool active) => transform.parts.OfType<T>().ToArray();
    }
    public class Collider : MonoBehaviour { public bool enabled = true; }
    public enum KeyCode { R }
    public class Camera : MonoBehaviour
    {
        public static Camera main;
        public bool stereoEnabled;
        public float fieldOfView;
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var v = transform.InverseTransformPoint(p);
            return new(.5f + .5f*v.x/v.z, .5f + .5f*v.y/v.z, v.z);
        }
    }
}
namespace UnityEngine.XR
{
    public enum XRNode { LeftHand, RightHand }
    public readonly struct Haptics
    {
        public readonly bool supportsImpulse;
        public readonly uint numChannels;
        public Haptics(bool supportsImpulse, uint numChannels) { this.supportsImpulse = supportsImpulse; this.numChannels = numChannels; }
    }
    public class InputDevice
    {
        public bool isValid = true;
        public bool TryGetHapticCapabilities(out Haptics caps) { caps = new(true,1); return true; }
        public int pulses;
        public void SendHapticImpulse(uint channel, float intensity, float seconds)
        {
            if (channel != 0 || intensity<0 || intensity > .65f || seconds < .015f || seconds > .16f)
                throw new Exception("Haptic bounds");
            pulses++;
        }
    }
    public static class InputDevices
    {
        public static InputDevice[] pair = { new(), new() };
        public static InputDevice GetDeviceAtXRNode(XRNode side) => pair[(int)side];
    }
}
