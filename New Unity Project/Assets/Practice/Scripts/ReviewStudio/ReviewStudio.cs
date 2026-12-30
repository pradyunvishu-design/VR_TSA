using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    /// <summary>Optional debrief scenery. The caller owns the player, UI, placement and lifetime.</summary>
    public static class ReviewStudio
    {
        public const string Group = "Review studio";
        public const string Screen = "Adjustable display";
        public const float Width = 1.82f, Height = 1.06f, SurfaceZ = 1.562f, CanvasGap = .012f;
        public const float MinCenter = 1.10f, MaxCenter = 1.75f, DefaultCenter = 1.61f;

        const string Folder = "ReviewStudio/";
        const string Room = "ReviewAlcove", Display = "ReviewDisplay";
        const string ActiveFace = "Active rectangle";
        static readonly string[] RoomParts =
        {
            "Limestone shell", "Oak ceiling", "Instrument wall", "Window frame",
            "Courtyard", "Ginkgo canopy", "Reading nook", "Studio entrance"
        };
        static readonly string[] DisplayParts = { "Display housing", ActiveFace };

        /// <summary>
        /// Create at parent-local identity. The direct child named Screen moves vertically.
        /// Attach the Canvas to Screen, facing -Z, at local (0, 0, -CanvasGap).
        /// Returns null on an incomplete pack, leaving the caller's display available.
        /// </summary>
        public static Transform Create(Transform parent)
        {
            if (!parent) return null;
            if (!Load(out var room, out var display, out var finish, out var problem))
            {
                Debug.LogWarning(problem, parent);
                return null;
            }

            // Calibrate while inactive at the origin so distant hub offsets never affect the fit.
            var studio = new GameObject(Group);
            studio.SetActive(false);
            var screen = new GameObject(Screen).transform;
            screen.SetParent(studio.transform, false);
            if (!Mount(room, studio.transform, finish) || !Mount(display, screen, finish))
            {
                if (Application.isPlaying) Object.Destroy(studio);
                else Object.DestroyImmediate(studio);
                Debug.LogWarning("PULSE review studio could not align its imported axes.", parent);
                return null;
            }
            screen.localPosition = new Vector3(0, DefaultCenter, SurfaceZ);
            studio.transform.SetParent(parent, false);
            studio.SetActive(true);
            return studio.transform;
        }

        public static bool ValidatePack(out string problem) => Load(out _, out _, out _, out problem);

        static bool Load(out GameObject room, out GameObject display, out Material finish, out string problem)
        {
            room = Resources.Load<GameObject>(Folder + Room);
            display = Resources.Load<GameObject>(Folder + Display);
            finish = Resources.Load<Material>(Folder + Room + " Finish");
            if (!finish || !finish.shader || finish.shader.name != "PULSE/Places/Daylit surfaces" ||
                (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !finish.shader.isSupported) ||
                !TexturePresent(finish, "_Bounce", Room + " Bounce") ||
                !TexturePresent(finish, "_Print", Room + " Print") ||
                !TexturePresent(finish, "_Grain", "Surface Grain"))
                problem = "PULSE review studio needs its shared daylight material and three textures.";
            else if (!Valid(room, RoomParts))
                problem = "PULSE review room geometry or alignment markers are missing.";
            else if (!Valid(display, DisplayParts))
                problem = "PULSE display housing is incomplete or its surface has moved.";
            else
            {
                problem = string.Empty;
                return true;
            }
            return false;
        }

        static bool TexturePresent(Material material, string slot, string key) =>
            material.HasProperty(slot) && material.GetTexture(slot) is Texture2D sheet && sheet &&
            sheet.name == key && sheet.width == sheet.height && sheet.mipmapCount > 1;

        static bool Valid(GameObject source, string[] expected)
        {
            if (!source || source.GetComponentInChildren<Collider>(true) ||
                source.GetComponentInChildren<Camera>(true) || source.GetComponentInChildren<Light>(true) ||
                source.GetComponentInChildren<Animator>(true) ||
                !Survey(source, out var origin, out var east, out var up, out var north)) return false;
            var parts = source.GetComponentsInChildren<Renderer>(true);
            if (parts.Length != expected.Length) return false;
            foreach (string label in expected)
            {
                MeshFilter filter = null;
                foreach (var renderer in parts)
                    if (renderer.name == label && renderer is MeshRenderer && renderer.enabled)
                    {
                        filter = renderer.GetComponent<MeshFilter>();
                        break;
                    }
                if (!filter || !filter.sharedMesh) return false;
                var mesh = filter.sharedMesh;
                // A player build can omit an all-zero UV2 channel on an uncharted object.
                bool charted = label == "Limestone shell" || label == "Instrument wall" ||
                    label == "Window frame" || label == "Courtyard" || label == "Reading nook" ||
                    label == "Studio entrance";
                if (mesh.subMeshCount != 1 || !mesh.HasVertexAttribute(VertexAttribute.Color) ||
                    !mesh.HasVertexAttribute(VertexAttribute.Normal) ||
                    !mesh.HasVertexAttribute(VertexAttribute.TexCoord0) ||
                    (charted && !mesh.HasVertexAttribute(VertexAttribute.TexCoord1))) return false;
                if (label != ActiveFace) continue;

                // Read bounds without requesting a CPU-readable copy of the imported mesh.
                var bounds = mesh.bounds;
                var center = filter.transform.TransformPoint(bounds.center);
                if ((center - origin.position).sqrMagnitude > east.sqrMagnitude * 1e-6f) return false;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? -1 : 1, (i & 2) == 0 ? -1 : 1, (i & 4) == 0 ? -1 : 1);
                    var p = filter.transform.TransformPoint(bounds.center + Vector3.Scale(corner, bounds.extents)) - origin.position;
                    float x = Vector3.Dot(p, east) / east.sqrMagnitude;
                    float y = Vector3.Dot(p, up) / up.sqrMagnitude;
                    float z = Vector3.Dot(p, north) / north.sqrMagnitude;
                    if (Mathf.Abs(Mathf.Abs(x) - Width * .5f) > .001f ||
                        Mathf.Abs(Mathf.Abs(y) - Height * .5f) > .001f || Mathf.Abs(z) > .001f) return false;
                }
            }
            return true;
        }

        static bool Survey(GameObject source, out Transform zero, out Vector3 east, out Vector3 up, out Vector3 north)
        {
            zero = null;
            east = up = north = Vector3.zero;
            Transform x = null, y = null, z = null;
            foreach (var node in source.GetComponentsInChildren<Transform>(true))
                switch (node.name)
                {
                    case "Survey Origin": zero = node; break;
                    case "Survey East": x = node; break;
                    case "Survey Sky": y = node; break;
                    case "Survey North": z = node; break;
                }
            if (!zero || !x || !y || !z) return false;
            east = x.position - zero.position;
            up = y.position - zero.position;
            north = z.position - zero.position;
            return east.sqrMagnitude > 1e-8f && up.sqrMagnitude > 1e-8f && north.sqrMagnitude > 1e-8f &&
                   Mathf.Abs(Vector3.Dot(east.normalized, up.normalized)) < .0001f &&
                   Mathf.Abs(Vector3.Dot(up.normalized, north.normalized)) < .0001f &&
                   Mathf.Abs(Vector3.Dot(north.normalized, east.normalized)) < .0001f;
        }

        static bool Mount(GameObject source, Transform anchor, Material finish)
        {
            // Only this child receives FBX axis and scale compensation. The screen and Canvas
            // always have an ordinary, right-reading, one-metre local coordinate system.
            var correction = new GameObject(source.name + " basis").transform;
            correction.SetParent(anchor, false);
            var model = Object.Instantiate(source, correction, false);
            model.name = source.name;
            if (!Survey(model, out var zero, out var x, out var y, out var z)) return false;
            var basis = Quaternion.Inverse(Quaternion.LookRotation(z, y));
            float sign = (basis * x).x < 0 ? -1 : 1;
            model.transform.localRotation = basis * model.transform.localRotation;
            model.transform.localPosition -= correction.InverseTransformPoint(zero.position);
            correction.localScale = new Vector3(sign / x.magnitude, 1 / y.magnitude, 1 / z.magnitude);
            if (!Survey(model, out zero, out x, out y, out z) ||
                zero.position.sqrMagnitude > 1e-6f || (x - Vector3.right).sqrMagnitude > 1e-6f ||
                (y - Vector3.up).sqrMagnitude > 1e-6f || (z - Vector3.forward).sqrMagnitude > 1e-6f)
                return false;
            foreach (var part in model.GetComponentsInChildren<MeshRenderer>(true))
            {
                part.sharedMaterial = finish;
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.receiveShadows = false;
                part.lightProbeUsage = LightProbeUsage.Off;
                part.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            return true;
        }
    }
}
