// Test-only façade for the exact calls used by FixtureFit. Values come from the original scene
// transforms and OBJ bounds. This intentionally has no renderer, batching engine or scene loader.
using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine.SceneManagement;

namespace UnityEngine
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x,float y,float z) { this.x=x; this.y=y; this.z=z; }
        public static Vector3 zero => default;
        public static Vector3 one => new(1,1,1);
        public float sqrMagnitude => x*x+y*y+z*z;
        public static Vector3 operator -(Vector3 a,Vector3 b) => new(a.x-b.x,a.y-b.y,a.z-b.z);
    }
    public readonly struct Quaternion
    {
        public readonly float angle;
        public Quaternion(float angle) { this.angle=angle; }
        // Surveyed leaves and their hosts rotate around vertical only.
        public static Quaternion Euler(float x,float y,float z) => new(y);
        public static float Angle(Quaternion a,Quaternion b) => Math.Abs(MathF.IEEERemainder(a.angle-b.angle,360));
    }
    public class Object
    {
        public string path;
        public static implicit operator bool(Object o) => o!=null;
    }
    public static class Application
    {
        public static bool started;
        public static bool IsPlaying(GameObject go) => started;
    }
    public class GameObject : Object
    {
        public Scene scene;
        public string name;
        public bool activeInHierarchy=true;
        public StaticEditorFlags flags;
        public List<Component> slots=new();
        public Transform transform => (Transform)slots[0];
        public T Add<T>(T x) where T:Component { x.gameObject=this;slots.Add(x);return x; }
        public bool TryGetComponent<T>(out T x) where T:Component
        {
            x=slots.OfType<T>().FirstOrDefault();
            return x;
        }
    }
    public class Component : Object
    {
        public GameObject gameObject;
        public Transform transform => gameObject.transform;
        public bool TryGetComponent<T>(out T x) where T:Component => gameObject.TryGetComponent(out x);
        public T[] GetComponents<T>() => gameObject.slots.OfType<T>().ToArray();
    }
    public class Transform : Component
    {
        public string name => gameObject.name;
        public Transform parent;
        public List<Transform> children=new();
        public int childCount => children.Count;
        public Transform GetChild(int index) => children[index];
        public List<Transform>.Enumerator GetEnumerator() => children.GetEnumerator();
        public Vector3 start,lossyScale;
        public Quaternion rotation;
        public int writes;
        Vector3 changed;
        public Vector3 position { get => writes==0 ? start : changed; set { changed=value;writes++; } }
    }
    public class Mesh : Object
    {
        public string name;
        public (Vector3 center,Vector3 size) bounds;
    }
    public class MeshFilter : Component { public Mesh sharedMesh; }
    public class MeshRenderer : Component
    {
        public bool visible=true,isPartOfStaticBatch;
        public Object sharedMaterial;
        public int writes;
        public bool enabled { get => visible; set { visible=value;writes++; } }
    }
    public class BoxCollider : Component
    {
        public Vector3 center,size;
        public bool enabled=true,isTrigger;
    }
}

namespace UnityEngine.SceneManagement
{
    public class Scene
    {
        public string path;
        public List<GameObject> roots=new();
        public GameObject[] GetRootGameObjects() => roots.ToArray();
        public bool IsValid() => true;
    }
}

namespace UnityEditor
{
    public static class BuildPipeline { public static bool isBuildingPlayer; }
    public static class EditorApplication { public static bool isPlayingOrWillChangePlaymode; }
    public enum StaticEditorFlags { BatchingStatic=4 }
    public static class GameObjectUtility
    {
        public static StaticEditorFlags GetStaticEditorFlags(UnityEngine.GameObject go) => go.flags;
    }
    public static class AssetDatabase { public static string GetAssetPath(UnityEngine.Object o) => o.path; }
}
namespace UnityEditor.Build.Reporting { public class BuildReport {} }
namespace UnityEditor.Build
{
    public sealed class BuildCallbackVersionAttribute : Attribute { public BuildCallbackVersionAttribute(int v) {} }
    public interface IProcessSceneWithReport
    {
        int callbackOrder { get; }
        void OnProcessScene(Scene scene,Reporting.BuildReport report);
    }
}
namespace First180.Practice
{
    public class PracticeRoom : UnityEngine.Component { public int scenarioId; }
}
