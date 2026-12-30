// Stand-ins for engine objects and the shared room in the offline check only.
// Production ScenarioLayer, ScenarioProp, PracticeRoom.Layers and Café code run unchanged.
using System;
using System.Collections.Generic;
using UnityEngine;
using Numerics = System.Numerics;

namespace UnityEngine
{
    class SerializeField : Attribute { }
    class DisallowMultipleComponent : Attribute { }

    public class Object
    {
        public static implicit operator bool(Object obj) => obj != null;
        protected static Transform Instantiate(Transform original, Transform parent, bool world)
        {
            var copy = new GameObject(original.gameObject.name + "(Clone)").transform;
            copy.SetParent(parent, world);
            return copy;
        }
    }

    public class GameObject : Object
    {
        readonly Dictionary<Type,Component> components = new();
        public readonly Transform transform;
        public string name;
        public bool activeSelf = true;
        public void SetActive(bool value) => activeSelf = value;
        public GameObject(string label)
        {
            name = label;
            transform = new Transform { gameObject = this };
        }
        public T AddComponent<T>() where T : Component
        {
            var part = Activator.CreateInstance<T>();
            part.gameObject = this;
            components.Add(typeof(T), part);
            return part;
        }
        public T Get<T>() where T : Component => components.TryGetValue(typeof(T), out var x) ? (T)x : null;
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.Get<T>();
        public T GetComponentInChildren<T>() where T : Component => GetComponent<T>();
        public T GetComponentInParent<T>() where T : Component => GetComponent<T>();
    }
    public class Transform : Component
    {
        readonly Dictionary<string,Transform> children = new();
        public Vector3 position, localScale = new(1,1,1);
        public Quaternion rotation;
        public void SetParent(Transform parent, bool world) => parent.children.Add(gameObject.name, this);
        public Transform Find(string name) => children.GetValueOrDefault(name);
        public void SetPositionAndRotation(Vector3 point, Quaternion angle) { position = point; rotation = angle; }
    }
    public class MonoBehaviour : Component
    {
        public bool enabled = true;
        public bool isActiveAndEnabled => enabled && gameObject.activeSelf;
    }
    public class Camera : MonoBehaviour { public static Camera main => null; }
    public class Collider : MonoBehaviour { }
    public class BoxCollider : Collider { public bool isTrigger; public Vector3 center, size; }
    public class MeshRenderer : Component { public (Vector3 min, Vector3 max) bounds; }
    public struct Quaternion
    {
        Numerics.Quaternion q;
        public static Quaternion Euler(float x, float y, float z) =>
            new() { q = Numerics.Quaternion.CreateFromYawPitchRoll(y*MathF.PI/180,x*MathF.PI/180,z*MathF.PI/180) };
        public static Vector3 operator *(Quaternion angle, Vector3 point) =>
            new() { data = Numerics.Vector3.Transform(point.data, angle.q) };
    }
    public struct Vector3
    {
        internal Numerics.Vector3 data;
        public Vector3(float x, float y, float z) => data = new(x,y,z);
        public float x => data.X;
        public float y { get => data.Y; set => data.Y = value; }
        public float z { get => data.Z; set => data.Z = value; }
        public float sqrMagnitude => data.LengthSquared();
        public static Vector3 zero => default;
        public static Vector3 up => new(0,1,0);
        public static Vector3 down => new(0,-1,0);
        public static Vector3 forward => new(0,0,1);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new() { data = a.data+b.data };
        public static Vector3 operator -(Vector3 a, Vector3 b) => new() { data = a.data-b.data };
        public static Vector3 operator *(Vector3 a, float b) => new() { data = a.data*b };
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t) => new() { data = Numerics.Vector3.Lerp(a.data,b.data,t) };
        public static bool operator ==(Vector3 a, Vector3 b) => (a-b).sqrMagnitude < 1e-10f;
        public static bool operator !=(Vector3 a, Vector3 b) => !(a == b);
        public override bool Equals(object obj) => obj is Vector3 v && data == v.data;
        public override int GetHashCode() => data.GetHashCode();
    }
    public static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Max(float a,float b) => MathF.Max(a,b);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Clamp(float a,float low,float high) => Math.Clamp(a,low,high);
        public static float Clamp01(float t) => Clamp(t,0,1);
        public static float Lerp(float a,float b,float t) => a+(b-a)*Clamp01(t);
        public static float SmoothStep(float a,float b,float t)
        {
            t = Clamp01(t);
            return Lerp(a,b,t*t*(3-2*t));
        }
    }
}

namespace First180.Practice
{
    public class PracticeSession
    {
        static readonly PracticeSession current = new();
        public static PracticeSession Get() => current;
        public bool loading;
    }
    public partial class PracticeRoom : MonoBehaviour
    {
        public int scenarioId;
        public bool Paused, EmergencyActive;
        public object result;
        public VisitPlan Visit;
        public PulseCastActor[] patients;
        public CastStage CastStage = new();
        public void StartVisit() => InstallLayer();
    }
    public class CastStage : UnityEngine.Object
    {
        public readonly Dictionary<int,PulseCastActor> actors = new();
        public PulseCastActor BySlot(int slot) => actors.GetValueOrDefault(slot);
    }
    public enum VenueActivity { Idle, Listening, Working, Drinking }
    public class PulseCastActor : MonoBehaviour
    {
        public bool IsTalking;
        public VenueActivity Activity;
        public Vector3 Facing = new(1,0,0);
        public Transform Anchor => transform;
        public Transform Head => transform;
        public Transform focus;
        public void LookAt(Transform target, float seconds) => focus = target;
        public void Act(VenueActivity act, float seconds, Transform target = null) { Activity = act; focus = target; }
    }
    public class ScenarioRoutine : MonoBehaviour
    {
        public Transform ActiveProp;
        public bool HasCollectedProp, PeerHasCollectedProp;
    }
    class CafeServiceArt
    {
        Transform contents;
        public static bool available = true;
        public static CafeServiceArt Mount(Transform root) => available ? new() { contents = root } : null;
        public Transform Pivot(string label, Vector3 point)
        {
            var t = new GameObject(label).transform;
            t.SetParent(contents, false);
            t.position = point;
            return t;
        }
    }
}
