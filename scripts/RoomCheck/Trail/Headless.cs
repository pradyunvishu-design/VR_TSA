// Test doubles for running production room callbacks and input dispatch in .NET.
// Coordinates here assume an aligned import. Rays have injected hits, never native physics.
using System;
using System.Collections;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace UnityEngine
{
    public class SerializeField : Attribute { }
    public class DisallowMultipleComponent : Attribute { }
    public class RequireComponent : Attribute { public RequireComponent(Type type) { } }
    public class Object
    {
        public static implicit operator bool(Object o) => o != null;
        public static T FindAnyObjectByType<T>() where T : class => GameObject.Room as T;
        public static T[] FindObjectsByType<T>() => Array.Empty<T>();
        public static GameObject Instantiate(GameObject obj, Transform parent, bool local)
        {
            obj.transform.SetParent(parent, !local);
            return obj;
        }
        public static Transform Instantiate(Transform obj, Transform parent) =>
            new GameObject(obj.name, parent).transform;
        public static void Destroy(Object obj) { }
    }

    public class GameObject : Object
    {
        public static First180.Practice.PracticeRoom Room;
        public static GameObject Art;
        public GameObject scene => this;
        public string name => transform.name;
        public GameObject[] GetRootGameObjects() => new[] { Art };
        public bool activeSelf = true;
        public Transform transform;
        readonly List<Component> components = new();
        public GameObject(string label, Transform parent = null)
        {
            transform = new Transform { gameObject = this, name = label };
            transform.SetParent(parent, false);
        }
        public T AddComponent<T>() where T : Component
        {
            var part = Activator.CreateInstance<T>();
            part.gameObject = this;
            components.Add(part);
            return part;
        }
        public T Get<T>() where T : class => components.OfType<T>().FirstOrDefault();
        public void SetActive(bool active) => activeSelf = active;
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public string name;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.Get<T>();
        public T GetComponentInParent<T>() where T : class => GetComponent<T>() ?? transform.parent?.GetComponentInParent<T>();
        public T[] GetComponentsInChildren<T>() => Array.Empty<T>();
        public bool enabled = true;
        public bool isActiveAndEnabled => enabled && gameObject.activeSelf;
    }
    public class MonoBehaviour : Component { }
    public class Transform : Component, IEnumerable<Transform>
    {
        readonly List<Transform> children = new();
        public Transform parent;
        public Vector3 localPosition, localScale = new(1,1,1);
        public Vector3 position
        {
            get => localPosition + (parent?.position ?? default);
            set => localPosition = value - (parent?.position ?? default);
        }
        public Quaternion rotation, localRotation;
        public Vector3 forward => Vector3.forward;
        public Vector3 right => Vector3.right;
        public void SetParent(Transform next, bool keep)
        {
            var old = position;
            parent?.children.Remove(this);
            parent = next;
            parent?.children.Add(this);
            if (keep) position = old;
        }
        public Transform Find(string path)
        {
            var parts = path.Split('/', 2);
            var child = children.Find(item => item.name == parts[0]);
            return parts.Length == 1 ? child : child?.Find(parts[1]);
        }
        public Vector3 TransformPoint(Vector3 p) => position + new Vector3(p.x*localScale.x,p.y*localScale.y,p.z*localScale.z);
        public Vector3 TransformDirection(Vector3 p) => p;
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
        public void Rotate(float x, float y, float z) { }
        public void RotateAround(Vector3 p, Vector3 axis, float degrees) { }
        public IEnumerator<Transform> GetEnumerator() => children.GetEnumerator();
        IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    }

    public struct Vector2 { public float x, y; public static Vector2 zero => default; }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => default;
        public static Vector3 up => new(0,1,0);
        public static Vector3 down => new(0,-1,0);
        public static Vector3 right => new(1,0,0);
        public static Vector3 forward => new(0,0,1);
        public float sqrMagnitude => x*x + y*y + z*z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        public Vector3 normalized => this / magnitude;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x,a.y+b.y,a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
        public static Vector3 operator *(Vector3 a, float f) => new(a.x*f,a.y*f,a.z*f);
        public static Vector3 operator /(Vector3 a, float f) => a * (1f/f);
        public static Vector3 Lerp(Vector3 a, Vector3 b, float f) => a + (b-a)*f;
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 n) => v;
        public static Vector3 ClampMagnitude(Vector3 v, float max) => v;
        public static Vector3 Cross(Vector3 a, Vector3 b) => right;
    }
    public struct Quaternion
    {
        public static Quaternion identity => default;
        public float angle;
        public static Quaternion AngleAxis(float angle, Vector3 axis) => new() { angle = angle };
        public static Quaternion Euler(float x, float y, float z) => new() { angle = z };
        public static Quaternion Inverse(Quaternion q) => q;
        public static Quaternion LookRotation(Vector3 z, Vector3 y) => default;
        public static Quaternion operator *(Quaternion a, Quaternion b) => a;
    }
    public static class Mathf
    {
        public static float Max(float a, float b) => Math.Max(a,b);
        public static float Abs(float a) => Math.Abs(a);
        public static float Sign(float a) => Math.Sign(a);
        public static float Sin(float a) => MathF.Sin(a);
        public static float Sqrt(float a) => MathF.Sqrt(a);
        public static float Clamp(float a, float min, float max) => Math.Clamp(a,min,max);
        public static float Clamp01(float a) => Clamp(a,0,1);
        public static float Lerp(float a, float b, float t) => a + (b-a)*Clamp01(t);
        public static float SmoothStep(float a, float b, float t) => Lerp(a,b,t*t*(3-2*t));
    }
    public class Collider : Component { public bool isTrigger; }
    public class BoxCollider : Collider { public Vector3 size; }
    public enum QueryTriggerInteraction { Ignore, Collide }
    public struct Ray { public Ray(Vector3 origin, Vector3 forward) { } }
    public struct RaycastHit { public Collider collider; public float distance; public Vector3 point, normal; }
    public static class Physics
    {
        public static void SyncTransforms() { } // Injected hits use the current transform immediately.
        public static RaycastHit injected;
        public static Vector3 gravity => Vector3.down;
        public static bool Raycast(Ray ray, out RaycastHit hit, float range, int mask, QueryTriggerInteraction mode)
        {
            hit = injected;
            return hit.collider && hit.collider.enabled && hit.distance <= range &&
                (!hit.collider.isTrigger || mode == QueryTriggerInteraction.Collide);
        }
        public static bool Raycast(Vector3 start, Vector3 dir, out RaycastHit hit, float range, int mask,
            QueryTriggerInteraction mode) => Raycast(new Ray(start, dir), out hit, range, mask, mode);
        public static bool CheckCapsule(Vector3 start, Vector3 end, float r, int mask, QueryTriggerInteraction mode) => false;
    }
    public class Camera : Component { public static Camera main; public Ray ScreenPointToRay(Vector3 p) => default; }
    public class CharacterController : Component
    {
        public bool isGrounded = true;
        public float height;
        public Vector3 center;
        public void Move(Vector3 delta) { }
    }
    public class Shader : Object { public bool isSupported = true; public int renderQueue = 4120; }
    public class Material : Object { public int renderQueue; public Shader shader; public Color color; public Material(Shader shader) { this.shader = shader; } }
    public struct Color { public Color(float r, float g, float b) { } }
    public class MeshRenderer : Component
    {
        public Material sharedMaterial;
        public Rendering.ShadowCastingMode shadowCastingMode;
        public Rendering.LightProbeUsage lightProbeUsage;
        public Rendering.ReflectionProbeUsage reflectionProbeUsage;
    }
    public class LineRenderer : MeshRenderer
    {
        public int positionCount, sortingOrder;
        public float startWidth, endWidth;
        public Color startColor, endColor;
        public void SetPosition(int i, Vector3 p) { }
    }
    public static class Resources
    {
        public static GameObject Pack;
        public static T Load<T>(string path) where T : class => path switch
        {
            "NorthRidge/RidgeInstruments" => Pack as T,
            "NorthRidge/RidgeInstruments Finish" => new Material(new Shader()) as T,
            _ => null
        };
    }
    public static class Debug { public static void LogWarning(string s, Object obj) { } }
    public static class Time { public static float deltaTime => 1f/60; }
    public sealed class DefaultExecutionOrder : System.Attribute { public DefaultExecutionOrder(int value) { } }
    public static class Application { public static bool isFocused => true; }
    public enum KeyCode { I,K,R,C,T,Escape, Tab, LeftArrow, RightArrow, A, D, W, UpArrow, S, DownArrow, Q, E, F, LeftShift, RightShift }
    public enum CursorLockMode { None, Locked }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public static class SubsystemManager { public static void GetSubsystems<T>(List<T> items) { } }
}

namespace UnityEngine.Rendering
{
    public enum ShadowCastingMode { Off }
    public enum LightProbeUsage { Off }
    public enum ReflectionProbeUsage { Off }
}

namespace UnityEngine.XR
{
    public enum XRNode { Head, LeftHand, RightHand }
    public enum TrackingOriginModeFlags { Floor }
    public static class XRSettings { public static bool isDeviceActive; }
    public class XRInputSubsystem { public void TrySetTrackingOriginMode(TrackingOriginModeFlags mode) { } }
    public static class CommonUsages
    {
        public const int primary2DAxisClick=15;
        public static readonly Vector3 devicePosition = Vector3.zero;
        public static readonly Quaternion deviceRotation = default;
        public const int secondaryButton = 2, menuButton = 3,
            primaryButton = 4, primary2DAxis = 5, triggerButton = 6, gripButton = 7;
    }
    public static class InputDevices
    {
        public static InputDevice GetDeviceAtXRNode(XRNode node) => new InputDevice { node = node };
    }
    public struct InputDevice
    {
        public XRNode node;
        public static bool left, right;
        public bool TryGetFeatureValue(Vector3 key, out Vector3 value) { value = default; return false; }
        public bool TryGetFeatureValue(Quaternion key, out Quaternion value) { value = default; return false; }
        public void TryGetFeatureValue<T>(int key, out T value)
        {
            value = default;
            if (key == CommonUsages.triggerButton) value = (T)(object)(node == XRNode.LeftHand ? left : right);
        }
    }
}

namespace First180.Practice
{
    public static class PracticeInput
    {
        public static bool click, press;
        public static bool Down(KeyCode key) => key == KeyCode.E && press;
        public static bool Held(KeyCode key) => false;
        public static bool MouseHeld(int index) => false;
        public static bool MouseDown(int index) => click;
        public static Vector3 Pointer, Look;
    }
    public class PracticeSession
    {
        internal readonly PracticeOptions options=new();
        public bool soloController,landingPreview,Presenting;
        internal int readyHands,talkHands,wristHand;
        static readonly PracticeSession session = new();
        public static PracticeSession Get() => session;
        public bool loading, testMode, dashboard;
    }
    public class VenueWeather : Component
    {
        public int samples;
        public float speed;
        public void SetSpeed(float value) { speed = value; samples++; }
    }
    public enum VenueActivity { Idle, Reading }
    public class PulseCastActor : Component
    {
        public Transform LeftHand, focus;
        public VenueActivity Activity;
        public void LookAt(Transform target, float seconds) => focus = target;
    }
    public class PulseCastStage : Component
    {
        public readonly PulseCastActor[] actors = new PulseCastActor[12];
        public PulseCastActor BySlot(int slot) => actors[slot];
    }
    public partial class PracticeRoom : MonoBehaviour
    {
        public int scenarioId = 4;
        public bool Paused, EmergencyActive, overPanel;
        public object result;
        public PracticePatient[] patients;
        public VisitPlan Visit;
        public PulseCastStage CastStage;
        public void Setup() => InstallLayer();
        public void TogglePause() => Paused = !Paused;
        public bool PointerOverUI(Vector3 p) => overPanel;
        public void Inspect(int id) => throw new Exception("Unexpected inspection");
        public void InspectBystander(CrowdBystander actor) => throw new Exception("Unexpected inspection");
    }
    public class PracticePatient : Component { public int patientId; }
    public class CrowdBystander : Component { }
    public class TreatmentManager : Component
    {
        public bool Assisted => false;
        public TreatmentTool held;
        public void Release() => held = null;
        public void Grab(TreatmentTool tool, Transform hand) => held = tool;
        public void Use(TreatmentTarget target, bool trigger, float dt) { }
    }
    public class TreatmentTool : Component { public bool Held; public Transform Contact => transform; }
    public class TreatmentTarget : Component { }
    public class PracticePortal : Component
    {
        public const float SelectionRange = 12f;
        public string label;
        public bool CanSelect(float d) => false;
        public void Use() => throw new Exception("Unexpected portal selection");
    }
    public class SpatialPanel : Component
    {
        public void RefreshPanel(bool update) { }
        // No clinical tool carousel is present in the pre-incident prop fixture.
        public bool BrowseSupplies(int hand, Transform pointer, Vector2 axis, bool busy) => false;
        public void Recenter() { }
        public bool OwnsSurface(Collider hit) => false;
    }
    public class SpatialButton : Component
    {
        public void SetHover(int index, bool value) { }
        public void Invoke() => throw new Exception("Unexpected button");
    }
}
