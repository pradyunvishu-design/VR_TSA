using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // The pieces share Relay Hall's vertex colours, grain and printed enamel.
    internal sealed class DiningModels
    {
        readonly Dictionary<string, MeshFilter> pieces = new Dictionary<string, MeshFilter>();
        readonly Material finish;
        readonly Transform contents;
        readonly Vector3 origin, units;
        readonly Quaternion basis;

        internal static DiningModels Load(Transform contents)
        {
            var model = Resources.Load<GameObject>("RelayLunchService");
            var finish = Resources.Load<Material>("Places/RelayHall Finish");
            if (!model || !finish || !finish.shader.isSupported) return null;
            Transform zero = null;
            foreach (var part in model.GetComponentsInChildren<Transform>(true))
                if (part.name == "Survey Origin") zero = part;
            if (!zero || !zero.parent) return null;
            var root = zero.parent;
            var east = root.Find("Survey East");
            var sky = root.Find("Survey Sky");
            var north = root.Find("Survey North");
            if (!east || !sky || !north) return null;
            var x = east.localPosition - zero.localPosition;
            var y = sky.localPosition - zero.localPosition;
            var z = north.localPosition - zero.localPosition;
            if (Mathf.Min(x.magnitude, y.magnitude, z.magnitude) < .0001f) return null;

            var library = new DiningModels(contents, finish, zero.localPosition, x, y, z);
            foreach (var part in model.GetComponentsInChildren<MeshFilter>(true))
                if (part.sharedMesh && part.transform.parent == root) library.pieces[part.name] = part;
            foreach (string name in new[] { "Market roll", "Garden roll", "Clementine", "Sandwich sleeve", "Enamel tray", "Order rail",
                         "Hot queue", "Cold queue", "Grill queue" })
                if (!library.pieces.ContainsKey(name)) return null;
            return library;
        }

        DiningModels(Transform contents, Material finish, Vector3 origin, Vector3 x, Vector3 y, Vector3 z)
        {
            this.contents = contents;
            this.finish = finish;
            this.origin = origin;
            basis = Quaternion.Inverse(Quaternion.LookRotation(z, y));
            // Convert FBX units and parity once. Keep each control on its own unscaled pivot.
            units = new Vector3(Mathf.Sign((basis * x).x) / x.magnitude, 1f / y.magnitude, 1f / z.magnitude);
        }

        internal Transform Place(string name, Vector3 position, float yaw = 0f, float size = 1f)
        {
            var source = pieces[name];
            var pivot = new GameObject(name).transform;
            pivot.SetParent(contents, false);
            pivot.SetPositionAndRotation(position, Quaternion.Euler(0f, yaw, 0f));
            var surface = new GameObject("Finish").transform;
            surface.SetParent(pivot, false);
            // The exporter uses identical local axes on all meshes and all survey points.
            surface.localPosition = Vector3.Scale(units, basis * (source.transform.localPosition - origin)) * size;
            surface.localRotation = basis * source.transform.localRotation;
            surface.localScale = Vector3.Scale(units, source.transform.localScale) * size;
            surface.gameObject.AddComponent<MeshFilter>().sharedMesh = source.sharedMesh;
            var renderer = surface.gameObject.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = finish;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.lightProbeUsage = LightProbeUsage.Off;
            renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            return pivot;
        }
    }
}
