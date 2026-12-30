// Offline stand-ins only. The project compile check separately uses the real Unity assemblies.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace UnityEngine
{
    public class SerializeField : Attribute { }
    public class DisallowMultipleComponent : Attribute { }
    public class Object
    {
        public static implicit operator bool(Object value) => value != null;
    }

    public class GameObject : Object
    {
        public readonly Transform transform;
        public bool active = true;
        readonly Dictionary<Type, Component> components = new();
        public GameObject(string name) => transform = new Transform { gameObject = this };
        public void SetActive(bool value) => active = value;
        public T AddComponent<T>() where T : Component
        {
            var component = Activator.CreateInstance<T>();
            component.gameObject = this;
            components.Add(typeof(T), component);
            return component;
        }
        public T Get<T>() where T : Component => components.GetValueOrDefault(typeof(T)) as T;
    }

    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : Component => gameObject.Get<T>();
        public T GetComponentInParent<T>() where T : Component => GetComponent<T>();
    }

    public class MonoBehaviour : Component
    {
        public bool enabled = true;
        public bool isActiveAndEnabled => enabled && gameObject.active;
    }

    public class Camera : Component { public static Camera main => null; }
    public class Collider : Component { public bool enabled = true; }
    public class BoxCollider : Collider { public bool isTrigger; public Vector3 center, size; }
    public class Transform : Component
    {
        public Quaternion localRotation;
        public Vector3 position;
        public Transform tool;
        public Transform Find(string name) => name == "Fitting tool" ? tool : null;
        public void SetParent(Transform parent, bool preserve) { }
    }
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
    }
    public struct Quaternion
    {
        public float pitch, roll;
        public static Quaternion Euler(float x, float y, float z) => new() { pitch = x, roll = z };
    }
    public static class Mathf
    {
        public static float Clamp(float v, float min, float max) => Math.Clamp(v, min, max);
        public static float Clamp01(float v) => Math.Clamp(v, 0, 1);
        public static float SmoothStep(float a, float b, float t) => a + (b - a)*t*t*(3 - 2*t);
    }
    public static class Debug { public static void LogWarning(string message, Object context) { } }
    public enum KeyCode { E }
}

namespace First180.Practice
{
    public class PracticeSession
    {
        static readonly PracticeSession instance = new();
        public static PracticeSession Get() => instance;
        public bool loading;
    }
    public partial class PracticeRoom : MonoBehaviour
    {
        public VisitPlan Visit;
        public int scenarioId = 3;
        public bool Paused, EmergencyActive;
        public CaseResult result;
        public GameObject[] patients;
        public PulseCastStage CastStage;
        public void Install() => InstallLayer();
    }
    public class ScenarioRoutine : MonoBehaviour
    {
        public bool HasCollectedProp;
        public Transform ActiveProp;
    }
    public class PulseCastStage : MonoBehaviour
    {
        public PulseCastActor BySlot(int slot) => slot == 11 ? GetComponent<PulseCastActor>() : null;
    }
    public enum VenueActivity { Idle, Working, Talking }
    public class PulseCastActor : MonoBehaviour
    {
        public VenueActivity Activity;
        public bool IsTalking, Seated;
        public Transform Anchor => transform;
        public Transform attention;
        public float seconds;
        public void Act(VenueActivity value, float duration) { Activity = value; seconds = duration; }
        public void EndActivity() => Activity = VenueActivity.Idle;
        public void LookAt(Transform item, float duration) => attention = item;
    }

    public class WorkshopHardware
    {
        public readonly Transform Hinge = new GameObject("Hinge").transform;
        public readonly Transform Contact = new GameObject("Contact").transform;
        public readonly GameObject Pilot = new("Pilot");
        public static WorkshopHardware example;
        public static WorkshopHardware Mount(Transform contents) => example;
    }
    public class TreatmentManager : UnityEngine.Object { public bool held; }
    public static class PracticeInput
    {
        public static bool pressed;
        public static bool Down(KeyCode key) => pressed && key == KeyCode.E;
    }
}
