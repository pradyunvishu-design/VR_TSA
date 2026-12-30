using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    /// <summary>Optional architectural finishes for the existing additive gallery.</summary>
    public static class GalleryDesign
    {
        public const string Group = "Gallery finishes";
        const string LobbyRoot = "PULSE - TRAINING LOBBY";
        const string Model = "GalleryArt/Gallery";

        public static void Apply(Scene lobby)
        {
            if (!lobby.IsValid() || !lobby.isLoaded || lobby.name != "FIRST180_Lobby") return;
            Transform hall = null;
            foreach (var root in lobby.GetRootGameObjects())
                if (root.name == LobbyRoot) { hall = root.transform; break; }
            if (!hall || hall.Find(Group) || !MatchesSurvey(hall)) return;

            var model = Resources.Load<GameObject>(Model);
            var surface = Resources.Load<Material>(Model + " Finish");
            if (!model || !surface || !surface.shader ||
                (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !surface.shader.isSupported) ||
                !surface.GetTexture("_Print") || !surface.GetTexture("_Grain") || !surface.GetTexture("_Bounce") ||
                model.GetComponentInChildren<Collider>(true))
            {
                Debug.LogWarning("PULSE gallery finishes unavailable. Keeping the original lobby.", hall);
                return;
            }

            // Fit the decorative child while inactive. Never change a scene renderer or collider.
            var layer = new GameObject(Group);
            layer.SetActive(false);
            layer.transform.SetParent(hall, false);
            var art = Object.Instantiate(model, layer.transform, false);
            art.name = model.name;
            // Importers may insert an extra wrapper even with Preserve Hierarchy enabled.
            var nodes = new Dictionary<string,Transform>();
            foreach (var node in art.GetComponentsInChildren<Transform>(true)) nodes[node.name] = node;
            if (!Align(layer.transform, art.transform, nodes) || !Bind(art, surface, nodes))
            {
                Object.Destroy(layer);
                Debug.LogWarning("PULSE gallery art failed its import checks. Keeping the original lobby.", hall);
                return;
            }
            layer.SetActive(true);
        }

        // If an author moves the original tree, windows or floor, do not fit the old cladding.
        static bool MatchesSurvey(Transform hall)
        {
            bool At(Transform marker, Vector3 center) => marker && marker.gameObject.activeInHierarchy &&
                (hall.InverseTransformPoint(marker.position) - center).sqrMagnitude < .000004f;
            var floor = hall.Find("01 - Circular Gallery Architecture/Inset Floor");
            var tree = hall.Find("02 - Living Response Tree/Tree Well");
            var bays = hall.Find("03 - Scenario Exhibitions");
            var plaque = hall.Find("05 - Clinical wayfinding/Simulation centre plaque");
            if (!At(floor, new Vector3(0, -.055f, 4)) || !At(tree, new Vector3(0, .16f, 3.75f)) ||
                !At(plaque, new Vector3(0, .57f, 1.01f)) || !bays || ScenarioCatalog.All.Length != 5)
                return false;
            for (int i = 0; i < 5; i++)
            {
                var bay = bays.Find($"{i+1:00} - {ScenarioCatalog.All[i].title.ToUpperInvariant()}");
                var rotation = Quaternion.Euler(0, 29 * (i - 2), 0);
                var center = new Vector3(0, 0, 4) + rotation * (Vector3.forward * 11.8f);
                if (!At(bay, center) || Quaternion.Angle(bay.rotation, hall.rotation * rotation) > .1f ||
                    !At(bay.Find("Glass Face"), center + rotation * new Vector3(0, 2.75f, -.18f))) return false;
            }
            return true;
        }

        // Account for axis conversion and metre scaling on each platform's FBX importer.
        static bool Align(Transform layer, Transform model, Dictionary<string,Transform> nodes)
        {
            if (!nodes.TryGetValue("Survey Origin", out var zero) || !nodes.TryGetValue("Survey East", out var east) ||
                !nodes.TryGetValue("Survey Sky", out var sky) || !nodes.TryGetValue("Survey North", out var north)) return false;

            Vector3 Axis(Transform point) => layer.InverseTransformVector(point.position - zero.position);
            var x = Axis(east);
            var y = Axis(sky);
            var z = Axis(north);
            if (x.sqrMagnitude < 1e-8f || y.sqrMagnitude < 1e-8f || z.sqrMagnitude < 1e-8f ||
                Mathf.Abs(Vector3.Dot(y.normalized, z.normalized)) > .001f) return false;
            var basis = Quaternion.Inverse(Quaternion.LookRotation(z, y));
            model.localRotation = basis * model.localRotation;
            model.localPosition -= layer.InverseTransformPoint(zero.position);
            float sign = (basis * x).x < 0 ? -1 : 1;
            layer.localScale = new Vector3(sign / x.magnitude, 1 / y.magnitude, 1 / z.magnitude);

            bool At(Transform point, Vector3 target) =>
                (layer.parent.InverseTransformPoint(point.position) - target).sqrMagnitude < .000001f;
            return At(zero, Vector3.zero) && At(east, Vector3.right) && At(sky, Vector3.up) && At(north, Vector3.forward);
        }

        static bool Bind(GameObject art, Material surface, Dictionary<string,Transform> nodes)
        {
            if (!nodes.ContainsKey("Limestone paving") || !nodes.ContainsKey("Oculus daylight") ||
                !nodes.ContainsKey("Garden ledge") || !nodes.ContainsKey("Clinical station hardware")) return false;
            for (int i = 1; i <= 5; i++)
                if (!nodes.ContainsKey($"Exhibit {i:00} trim")) return false;

            var renderers = art.GetComponentsInChildren<MeshRenderer>(true);
            foreach (var renderer in renderers)
            {
                if (!renderer.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return false;
                renderer.sharedMaterial = surface;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            return renderers.Length > 0;
        }
    }
}
