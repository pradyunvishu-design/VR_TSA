using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // The service FBX and the venue use the same survey axes and shared finish atlas.
    // Keep motion pivots in world metres outside the FBX's import rotation.
    internal sealed class CafeServiceArt
    {
        readonly Transform contents;
        readonly Dictionary<string, Transform> parts = new Dictionary<string, Transform>();

        CafeServiceArt(Transform contents, Transform model)
        {
            this.contents = contents;
            foreach (var node in model.GetComponentsInChildren<Transform>(true))
                parts[node.name] = node;
        }

        internal static CafeServiceArt Mount(Transform contents)
        {
            Transform finishes = null;
            foreach (var root in contents.gameObject.scene.GetRootGameObjects())
                if (root.name == "Location art") finishes = root.transform.Find("Venue finishes");
            if (!finishes || !finishes.gameObject.activeInHierarchy || finishes.childCount == 0) return null;

            var survey = finishes.GetChild(0);
            var prefab = Resources.Load<GameObject>("SwitchbackService");
            var surface = Resources.Load<Material>("Places/Switchback Finish");
            if (!prefab || !surface) return null;

            var frame = new GameObject("Service survey").transform;
            frame.SetParent(contents, false);
            frame.SetPositionAndRotation(finishes.position, finishes.rotation);
            frame.localScale = finishes.lossyScale;
            var model = Object.Instantiate(prefab, frame, false).transform;
            model.SetLocalPositionAndRotation(survey.localPosition, survey.localRotation);
            model.localScale = survey.localScale;

            var art = new CafeServiceArt(contents, model);
            if (!art.Fits())
            {
                frame.gameObject.SetActive(false);
                Debug.LogWarning("PULSE skipped café details. Check the service model and survey.", contents);
                return null;
            }

            foreach (var renderer in model.GetComponentsInChildren<MeshRenderer>())
            {
                renderer.sharedMaterial = surface;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            // The auxiliary ledge is built by ScenarioRoutine, not by the architecture.
            if (!contents.parent.Find("Coffee pickup ledge"))
                art.parts["Ledge lunch"].gameObject.SetActive(false);
            return art;
        }

        bool Fits()
        {
            bool At(string name, Vector3 expected) =>
                parts.TryGetValue(name, out var node) && Vector3.Distance(node.position, expected) < .001f;
            foreach (var name in new[] { "Order key", "Order ticket", "Cup print", "Extraction",
                         "Crema", "Coffee splash", "Scattered drops", "Ledge lunch" })
                if (!parts.ContainsKey(name)) return false;

            return At("Survey Origin", Vector3.zero) && At("Survey East", Vector3.right) &&
                At("Survey Sky", Vector3.up) && At("Survey North", Vector3.forward);
        }

        internal Transform Pivot(string name, Vector3 position)
        {
            var pivot = new GameObject(name).transform;
            pivot.SetParent(contents, false);
            parts[name].SetParent(pivot, true);
            pivot.position = position;
            return pivot;
        }
    }
}
