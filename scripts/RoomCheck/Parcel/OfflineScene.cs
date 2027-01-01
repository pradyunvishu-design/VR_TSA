// Test-only stand-ins for scene lifecycle, hardware and physics. The two input dispatchers,
// ScenarioProp, ScenarioLayer, VisitPlan, installation hook and ParcelActivity are compiled verbatim.
using System;
using System.Collections.Generic;
using System.Linq;
using First180.Practice;
using Numerics = System.Numerics;

namespace UnityEngine
{
    public class DefaultExecutionOrder : Attribute { public DefaultExecutionOrder(int order) { } }
    public class RequireComponent : Attribute { public RequireComponent(Type type) { } }
    public class SerializeField : Attribute { }
    public class DisallowMultipleComponent : Attribute { }

    public class Object
    {
        public static implicit operator bool(Object value) => value != null;
        public static T FindAnyObjectByType<T>() where T : class => PracticeRoom.Current as T;
        public static T[] FindObjectsByType<T>() => Array.Empty<T>();
        public static void Destroy(Object obj) { }
        public static GameObject Instantiate(GameObject original, Transform parent, bool keepWorld)
        {
            var model = new GameObject(original.name, parent);
            foreach (var part in original.transform.children)
                new GameObject(part.name, model.transform).AddComponent<MeshRenderer>();
            return model;
        }
    }

    public class GameObject : Object
    {
        public string name;
        public GameObject scene => this;
        public GameObject[] GetRootGameObjects() => PracticeRoom.Current.roots;
        public Transform transform;
        readonly List<Component> components = new();
        bool active = true;
        public bool activeInHierarchy => active && (!transform.parent || transform.parent.gameObject.activeInHierarchy);
        public void SetActive(bool enabled) => active = enabled;

        public GameObject(string name, Transform parent = null)
        {
            this.name = name;
            transform = AddComponent<Transform>();
            transform.SetParent(parent, false);
        }
        public T AddComponent<T>() where T : Component
        {
            var part = Activator.CreateInstance<T>();
            part.gameObject = this;
            components.Add(part);
            return part;
        }
        public T GetComponent<T>() where T : class => components.OfType<T>().FirstOrDefault();
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public string name => gameObject.name;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T GetComponentInParent<T>() where T : class =>
            GetComponent<T>() ?? transform.parent?.GetComponentInParent<T>();
        public T[] GetComponentsInChildren<T>() where T : class =>
            transform.children.SelectMany(child => child.GetComponentsInChildren<T>())
                .Append(GetComponent<T>()).Where(item => item != null).ToArray();
    }

    public class MonoBehaviour : Component { public bool isActiveAndEnabled => gameObject.activeInHierarchy; }
    public class Transform : Component
    {
        public Transform parent;
        public readonly List<Transform> children = new();
        public Vector3 position, localPosition, localScale = new(1,1,1);
        public Quaternion localRotation = Quaternion.Euler(0,0,0);
        public Quaternion rotation => localRotation;
        public Vector3 TransformPoint(Vector3 point) => position + rotation * point;
        public Vector3 forward => new(0,0,1);
        public Vector3 right => new(1,0,0);
        public void SetParent(Transform owner, bool world)
        {
            parent?.children.Remove(this);
            parent = owner;
            owner?.children.Add(this);
        }
        public Transform Find(string path) => children.FirstOrDefault(item => item.name == path);
        public void SetPositionAndRotation(Vector3 at, Quaternion rotation) { position = at; localRotation = rotation; }
        public void Rotate(float x, float y, float z) { }
        public void RotateAround(Vector3 p, Vector3 dir, float angle) { }
        public Vector3 TransformDirection(Vector3 direction) => direction;
    }

    public struct Vector2 { public float x, y; public static Vector2 zero => default; }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x=x; this.y=y; this.z=z; }
        public static Vector3 up => new(0,1,0);
        public static Vector3 down => new(0,-1,0);
        public static Vector3 back => new(0,0,-1);
        public float sqrMagnitude => x*x + y*y + z*z;
        public static Vector3 operator +(Vector3 a, Vector3 b) => new(a.x+b.x, a.y+b.y, a.z+b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new(a.x-b.x, a.y-b.y, a.z-b.z);
        public static Vector3 operator *(Vector3 a, float f) => new(a.x*f, a.y*f, a.z*f);
        public static Vector3 ClampMagnitude(Vector3 v, float f) => v;
        public static Vector3 ProjectOnPlane(Vector3 v, Vector3 axis) => v;
        public static Vector3 Cross(Vector3 a, Vector3 b) => default;
        public Vector3 normalized => this;
    }
    public struct Quaternion
    {
        Numerics.Quaternion rotation;
        public static Quaternion identity => new() { rotation = Numerics.Quaternion.Identity };
        public static Quaternion Euler(float x, float y, float z)
        {
            const float rad = MathF.PI / 180;
            return new Quaternion { rotation = Numerics.Quaternion.CreateFromYawPitchRoll(y*rad,x*rad,z*rad) };
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) =>
            new Quaternion { rotation = a.rotation * b.rotation };
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            var p = Numerics.Vector3.Transform(new Numerics.Vector3(v.x,v.y,v.z), q.rotation);
            return new Vector3(p.X,p.Y,p.Z);
        }
    }
    public static class Mathf
    {
        public const float PI = MathF.PI;
        public static float Sign(float x) => MathF.Sign(x);
        public static float Abs(float x) => Math.Abs(x);
        public static float Exp(float x) => MathF.Exp(x);
        public static float Sin(float x) => MathF.Sin(x);
        public static float Max(float a, float b) => Math.Max(a,b);
        public static float Clamp(float value,float min,float max) => Math.Clamp(value,min,max);
        public static float Clamp01(float value) => Clamp(value,0,1);
        public static float Lerp(float a,float b,float t) => a + (b-a)*Clamp01(t);
        public static float SmoothStep(float a,float b,float t)
        {
            t = Clamp01(t);
            return Lerp(a,b,t*t*(3-2*t));
        }
        public static float MoveTowards(float value,float goal,float step) => value + Clamp(goal-value,-step,step);
    }

    public class Collider : Component { }
    public class BoxCollider : Collider { public bool isTrigger; public Vector3 size; }
    public struct Ray { public Ray(Vector3 origin, Vector3 direction) { } }
    public struct RaycastHit { public Collider collider; public float distance; public Vector3 point, normal; }
    public enum QueryTriggerInteraction { Ignore, Collide }
    public static class Physics
    {
        public static void SyncTransforms() { } // Injected hits use the current transform immediately.
        public static Vector3 gravity = Vector3.down * 9.81f;
        public static RaycastHit next;
        public static bool Raycast(Ray ray, out RaycastHit hit, float reach, int mask, QueryTriggerInteraction query)
        {
            hit = next;
            return query == QueryTriggerInteraction.Collide && hit.collider && hit.collider.gameObject.activeInHierarchy;
        }
        public static bool Raycast(Vector3 at,Vector3 dir,out RaycastHit hit,float reach,int mask,QueryTriggerInteraction query)
            => Raycast(new Ray(at,dir),out hit,reach,mask,query);
        public static bool CheckCapsule(Vector3 a, Vector3 b, float r, int mask, QueryTriggerInteraction query) => false;
    }
    public class Camera : Component { public static Camera main; public Ray ScreenPointToRay(Vector3 p) => default; }
    public class CharacterController : Component
    {
        public bool isGrounded = true, enabled;
        public Vector3 center;
        public float height;
        public void Move(Vector3 delta) { }
    }
    public static class Resources
    {
        public static GameObject model;
        public static T Load<T>(string key) where T : class => key == "ParcelDispatch/RiversideFile" ? model as T : null;
    }
    public struct Bounds { public Vector3 center; }
    public class MeshRenderer : Component
    {
        public Bounds bounds;
        public Material sharedMaterial;
        public Rendering.ShadowCastingMode shadowCastingMode;
        public Rendering.ReflectionProbeUsage reflectionProbeUsage;
        public Rendering.LightProbeUsage lightProbeUsage;
    }
    public class Shader : Object { public bool isSupported = true; public int renderQueue = 4120; }
    public struct Color { public Color(float r, float g, float b) { } }
    public class Material : Object { public int renderQueue; public Material(Shader shader) { } public Color color; }
    public class LineRenderer : Component
    {
        public int positionCount, sortingOrder;
        public float startWidth,endWidth;
        public Color startColor,endColor;
        public Material sharedMaterial;
        public void SetPosition(int i,Vector3 v) { }
    }
    public static class Time { public static float deltaTime = .016f; }
    public static class Application { public static bool isFocused = true; }
    public enum CursorLockMode { Locked, None }
    public static class Cursor { public static CursorLockMode lockState; public static bool visible; }
    public enum KeyCode { I,K,R,C,T,Escape, A,D,W,S,UpArrow,DownArrow,LeftArrow,RightArrow,Tab,E,F,Q,LeftShift,RightShift }
    public static class SubsystemManager { public static void GetSubsystems<T>(List<T> systems) { } }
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
    public class XRInputSubsystem { public void TrySetTrackingOriginMode(TrackingOriginModeFlags mode) { } }
    public static class XRSettings { public static bool isDeviceActive; }
    public static class CommonUsages
    {
        public const int primary2DAxisClick=15;
        public const int triggerButton=1,gripButton=2,menuButton=3,primaryButton=4,secondaryButton=5;
        public static Vector3 devicePosition;
        public static Quaternion deviceRotation;
        public static Vector2 primary2DAxis;
    }
    public class InputDevice
    {
        public bool pressed,gripped,stick;
        public bool TryGetFeatureValue(int key,out bool value) { value = key == CommonUsages.triggerButton && pressed ||
            key == CommonUsages.gripButton && gripped || key==CommonUsages.primary2DAxisClick && stick; return true; }
        public bool TryGetFeatureValue<T>(T key,out T value) where T : struct { value = default; return false; }
    }
    public static class InputDevices
    {
        public static readonly InputDevice[] nodes = { new(), new(), new() };
        public static InputDevice GetDeviceAtXRNode(XRNode node) => nodes[(int)node];
    }
}

namespace First180.Practice
{
    using UnityEngine;
    public partial class PracticeRoom : MonoBehaviour
    {
        public static PracticeRoom Current;
        public GameObject[] roots;
        public int scenarioId = 2;
        public VisitPlan Visit;
        public bool Paused, EmergencyActive;
        public object result;
        public PracticePatient[] patients;
        public PulseCastStage CastStage;
        public void Mount() => InstallLayer();
        public bool PointerOverUI(Vector3 pointer) => false;
        public void TogglePause() => Paused = !Paused;
        public void Inspect(int id) => throw new Exception("Unexpected patient action");
        public void InspectBystander(CrowdBystander witness) => throw new Exception("Unexpected bystander action");
    }
    public class PracticeSession
    {
        internal readonly PracticeOptions options=new();
        public bool soloController,landingPreview,Presenting;
        internal int readyHands,talkHands,wristHand;
        static readonly PracticeSession instance = new();
        public static PracticeSession Get() => instance;
        public bool loading, dashboard, testMode;
    }
    public enum VenueActivity { Idle, Working }
    public class PulseCastActor : Component
    {
        public bool Seated = true, IsTalking;
        public VenueActivity Activity;
        public int glances;
        public void LookAt(Transform target,float duration) => glances++;
    }
    public class PulseCastStage : Component
    {
        public PulseCastActor clerk;
        public PulseCastActor BySlot(int slot) => slot >= 13 && slot <= 15 ? clerk : null;
    }
    public class PracticePatient : Component { public int patientId; }
    public class CrowdBystander : Component { }
    public static class PracticeInput
    {
        public static bool click, pressE;
        public static Vector3 Pointer => default;
        public static Vector2 Look => default;
        public static bool Down(KeyCode key) => key == KeyCode.E && pressE;
        public static bool Held(KeyCode key) => false;
        public static bool MouseHeld(int index) => false;
        public static bool MouseDown(int index) => index == 0 && click;
    }
    public class TreatmentTarget : Component { }
    public class TreatmentTool : Component { public bool Held; public Transform Contact => transform; }
    public class TreatmentManager : Component
    {
        public bool hasSupport,holding,supportPressed;
        public int gestures;
        public bool Assisted => false;
        public bool UsingSupport()=>hasSupport;
        public void Tracked(int index, Transform held, Transform other, bool trigger, bool assist, float dt, Transform pointer=null)
        { gestures++;holding=trigger;supportPressed=assist; }
        public TreatmentTool held;
        public void Release() => held = null;
        public void Grab(TreatmentTool tool, Transform hand) => held = tool;
        public void Use(TreatmentTarget target,bool trigger,float delta) { }
    }
    public class SpatialPanel : Component
    {
        // No clinical tool carousel is present in the pre-incident prop fixture.
        public bool BrowseSupplies(int hand, Transform pointer, Vector2 axis, bool busy) => false;
        public void Recenter() { }
        public void RefreshPanel(bool force) { }
        public bool OwnsSurface(Collider hit) => false;
    }
    public class SpatialButton : Component
    {
        public void SetHover(int index, bool on) { }
        public Action onSelect;
        public void Invoke() => (onSelect??throw new Exception("Unexpected button"))();
    }
    public class PracticePortal : Component
    {
        public const float SelectionRange = 8;
        public string label;
        public bool CanSelect(float distance) => true;
        public void Use() => throw new Exception("Unexpected portal");
    }
}
