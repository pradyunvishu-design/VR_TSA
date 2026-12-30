// Metre references remove FBX unit and axis conventions without touching any shared mesh.
using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    internal sealed class PersonalModel
    {
        readonly Dictionary<string, MeshFilter> meshes = new Dictionary<string, MeshFilter>();
        readonly Dictionary<string, Vector3> marks = new Dictionary<string, Vector3>();
        Matrix4x4 inverse;
        Material surface;

        internal bool Includes(string mesh) => meshes.ContainsKey(mesh);
        internal bool Marked(string name) => marks.ContainsKey(name);
        internal Vector3 Point(string key) => inverse.MultiplyPoint3x4(marks[key]);

        internal static Transform Child(Transform parent, string name, Vector3 position)
        {
            var node = new GameObject(name).transform;
            node.gameObject.layer = parent.gameObject.layer;
            node.SetParent(parent, false);
            node.localPosition = position;
            return node;
        }

        internal void Attach(string name, Transform parent, Vector3 reference)
        {
            MeshFilter source = meshes[name];
            Matrix4x4 m = inverse * source.transform.localToWorldMatrix;
            var node = Child(parent, name, (Vector3)m.GetColumn(3) - reference);
            Vector3 x = m.GetColumn(0), y = m.GetColumn(1), z = m.GetColumn(2);
            node.localRotation = Quaternion.LookRotation(z, y);
            node.localScale = new Vector3(m.determinant < 0 ? -x.magnitude : x.magnitude, y.magnitude, z.magnitude);
            node.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = node.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = surface;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.motionVectorGenerationMode = MotionVectorGenerationMode.ForceNoMotion;
        }

        internal static bool Load(string name, out PersonalModel result)
        {
            result = null;
            var source = Resources.Load<GameObject>("PersonalKit/" + name);
            var finish = Resources.Load<Material>("FieldKit/FieldSurface");
            if (!source || !finish || !finish.mainTexture || !finish.shader ||
                finish.shader.name != "PULSE/Field equipment" ||
                (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !finish.shader.isSupported)) return false;
            var model = new PersonalModel { surface = finish };
            foreach (var node in source.GetComponentsInChildren<Transform>(true))
                model.marks[node.name] = node.position;
            if (!model.Marked("Origin") || !model.Marked("Right") ||
                !model.Marked("Up") || !model.Marked("Forward")) return false;
            Vector3 origin = model.marks["Origin"];
            Matrix4x4 frame = Matrix4x4.identity;
            frame.SetColumn(0, model.marks["Right"] - origin);
            frame.SetColumn(1, model.marks["Up"] - origin);
            frame.SetColumn(2, model.marks["Forward"] - origin);
            frame.SetColumn(3, new Vector4(origin.x, origin.y, origin.z, 1));
            if (!float.IsFinite(frame.determinant) || Mathf.Abs(frame.determinant) < 1e-12f) return false;
            model.inverse = frame.inverse;
            foreach (var part in source.GetComponentsInChildren<MeshFilter>(true))
            {
                if (!part.sharedMesh || part.sharedMesh.vertexCount == 0 || part.sharedMesh.subMeshCount != 1 ||
                    model.meshes.ContainsKey(part.name)) return false;
                float determinant = (model.inverse * part.transform.localToWorldMatrix).determinant;
                if (!float.IsFinite(determinant) || Mathf.Abs(determinant) < 1e-12f) return false;
                model.meshes.Add(part.name, part);
            }
            result = model;
            return true;
        }
    }
}
