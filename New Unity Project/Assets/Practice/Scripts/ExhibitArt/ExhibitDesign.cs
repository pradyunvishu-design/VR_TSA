using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    /// <summary>Mount the two optional gallery instruments under caller-owned station origins.</summary>
    public static class ExhibitDesign
    {
        const string Path = "ExhibitArt/";

        // Both stations face local -Z. The controller owns the Canvas, colliders and live kit.
        public static bool InstallProgress(Transform station) =>
            Install(station, "ProgressConsole", "Progress display", 2);

        public static bool InstallEquipment(Transform station) =>
            Install(station, "EquipmentCounter", "Equipment display", 3);

        static bool Install(Transform station, string modelName, string screen, int meshCount)
        {
            if (!station) return false;
            var existing = station.Find(modelName + " housing");
            if (existing) return existing.gameObject.activeSelf;
            var source = Resources.Load<GameObject>(Path + modelName);
            var material = Resources.Load<Material>(Path + "Exhibit Finish");
            if (!source || !material || !material.shader || !material.shader.isSupported ||
                !material.GetTexture("_Grain") || !material.GetTexture("_Print") || !material.GetTexture("_Bounce") ||
                source.GetComponentInChildren<Collider>(true)) return false;

            var group = new GameObject(modelName + " housing");
            group.SetActive(false);
            group.transform.SetParent(station, false);
            var instance = Object.Instantiate(source, group.transform, false);
            instance.name = modelName;
            if (!Fit(group.transform, instance.transform) || !Finish(instance, material, screen, meshCount))
            {
                // Leave the caller's station intact, including all active controls.
                Object.Destroy(group);
                return false;
            }
            group.SetActive(true);
            return true;
        }

        static bool Finish(GameObject instance, Material material, string screen, int expected)
        {
            var parts = instance.GetComponentsInChildren<MeshRenderer>(true);
            if (parts.Length != expected) return false;
            bool faceFound = false;
            foreach (var part in parts)
            {
                if (!part.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return false;
                faceFound |= part.name == screen;
                part.sharedMaterial = material;
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.receiveShadows = true;
                part.lightProbeUsage = LightProbeUsage.Off;
                part.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            return faceFound;
        }

        // Reconstruct the one-metre basis without scaling the interactive station or its children.
        static bool Fit(Transform group, Transform model)
        {
            Transform zero = null, east = null, sky = null, north = null;
            foreach (var node in model.GetComponentsInChildren<Transform>(true))
            {
                switch (node.name)
                {
                    case "Survey Origin": zero = node; break;
                    case "Survey East": east = node; break;
                    case "Survey Sky": sky = node; break;
                    case "Survey North": north = node; break;
                }
            }
            if (!zero || !east || !sky || !north) return false;
            Vector3 Axis(Transform t) => group.InverseTransformVector(t.position - zero.position);
            var x = Axis(east);
            var y = Axis(sky);
            var z = Axis(north);
            if (x.sqrMagnitude < 1e-8f || y.sqrMagnitude < 1e-8f || z.sqrMagnitude < 1e-8f ||
                Mathf.Abs(Vector3.Dot(y.normalized, z.normalized)) > .001f) return false;

            var basis = Quaternion.Inverse(Quaternion.LookRotation(z, y));
            float sign = (basis * x).x < 0 ? -1 : 1;
            model.localRotation = basis * model.localRotation;
            model.localPosition -= group.InverseTransformPoint(zero.position);
            group.localScale = new Vector3(sign / x.magnitude, 1 / y.magnitude, 1 / z.magnitude);

            bool At(Transform marker, Vector3 expected) =>
                (group.parent.InverseTransformPoint(marker.position) - expected).sqrMagnitude < .000001f;
            return At(zero, Vector3.zero) && At(east, Vector3.right) && At(sky, Vector3.up) && At(north, Vector3.forward);
        }
    }
}
