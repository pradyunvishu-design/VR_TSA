// Only for check.py, outside Unity Assets. Vector3 and Mathf come from the installed engine.
// Stub native scene objects, renderers, joint positions and the post-raycast selection inputs.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace First180.Practice
{
    public class MonoBehaviour
    {
        public static implicit operator bool(MonoBehaviour item) => item != null;
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public string name => gameObject.name;
        public bool enabled = true;
        public bool isActiveAndEnabled => enabled;
        public T GetComponent<T>() where T : class => gameObject.parts.OfType<T>().FirstOrDefault();
        public T GetComponentInParent<T>() where T : class => GetComponent<T>();
        public T[] GetComponentsInChildren<T>() => gameObject.parts.OfType<T>().ToArray();
    }

    public class GameObject
    {
        public readonly List<MonoBehaviour> parts = new List<MonoBehaviour>();
        public string name;
        public Transform transform;
        public GameObject scene => this;
        public GameObject[] roots = Array.Empty<GameObject>();
        public GameObject[] GetRootGameObjects() => roots;
        public GameObject(string name)
        {
            this.name = name;
            transform = AddComponent<Transform>();
        }
        public T AddComponent<T>() where T : MonoBehaviour, new()
        {
            var part = new T { gameObject = this };
            parts.Add(part);
            return part;
        }
        public T GetComponentInChildren<T>() => parts.OfType<T>().FirstOrDefault();
    }

    public struct Quaternion
    {
        public float angle;
        public static Quaternion AngleAxis(float value, Vector3 axis) => new Quaternion { angle = value };
    }

    public class Transform : MonoBehaviour
    {
        public readonly List<Transform> children = new List<Transform>();
        public Vector3 position, right = Vector3.right;
        public Quaternion rotation;
        public void SetParent(Transform parent, bool world) => parent.children.Add(this);
        public Transform Find(string key) => children.Find(child => child.name == key);
        public Vector3 TransformPoint(float x, float y, float z) => position + new Vector3(x,y,z);
        public void SetPositionAndRotation(Vector3 p, Quaternion q) { position = p; rotation = q; }
    }

    public class Camera : MonoBehaviour { public static Camera main => null; }
    public class Collider : MonoBehaviour { }
    public class BoxCollider : Collider { public bool isTrigger; public Vector3 size, center; }
    public class Renderer : MonoBehaviour { public Bounds bounds; }
    public class MeshRenderer : Renderer { }
    public class VenueMotion : MonoBehaviour { }
    public class Care : MonoBehaviour { public bool held; }
    public enum KeyCode { E }
    public static class PracticeInput
    {
        public static bool pressed;
        public static bool Down(KeyCode key) => pressed && key == KeyCode.E;
    }

    public class PracticeSession
    {
        static readonly PracticeSession instance = new PracticeSession();
        public static PracticeSession Get() => instance;
        public bool loading;
    }

    public partial class PracticeRoom : MonoBehaviour
    {
        public VisitPlan Visit;
        public bool Paused, EmergencyActive;
        public object result;
        public MonoBehaviour[] patients = Array.Empty<MonoBehaviour>();
        public PulseCastStage CastStage;
        public readonly List<string> audio = new List<string>();
        public void EmitLocalCue(string id, Vector3 point) => audio.Add(id);
    }

    public enum VenueActivity { Idle, Listening, Working }
    public class PulseCastActor : MonoBehaviour
    {
        public bool Seated, IsTalking;
        public CastMember Member;
        public Vector3 Facing = Vector3.forward;
        public VenueActivity Activity;
        public Transform Anchor => transform;
        public Transform Head => transform;
        public Transform subject;
        public void LookAt(Transform target, float duration) => subject = target;
        public void Act(VenueActivity role, float duration, Transform target) { Activity = role; subject = target; }
    }

    public class PulseCastStage : MonoBehaviour
    {
        public PulseCastActor[] people = new PulseCastActor[17];
        public PulseCastActor BySlot(int index) => people[index];
    }

    public class ScenarioRoutine : MonoBehaviour
    {
        public Transform ActiveProp;
        public bool HasCollectedProp, PeerHasCollectedProp;
    }

    class DiningModels
    {
        Transform parent;
        public static DiningModels Load(Transform contents) => new DiningModels { parent = contents };
        public Transform Place(string name, Vector3 position, float yaw = 0f, float size = 1f)
        {
            var at = new GameObject(name).transform;
            at.SetParent(parent, false);
            at.position = position;
            if (yaw == 180f) at.right = -Vector3.right;
            return at;
        }
    }
}
