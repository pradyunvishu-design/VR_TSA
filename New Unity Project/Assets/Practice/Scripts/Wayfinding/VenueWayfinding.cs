using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // Optional finishes for the existing room fixtures. The original lettering, colliders and
    // interactables retain their parents. Nothing here owns input, lighting or a per-frame callback.
    public static class VenueWayfinding
    {
        const string Group = "Wayfinding";
        const string Sources = "Wayfinding/Wayfinding";
        const int Door = 0, Cart = 1, Map = 2, Register = 3, FirstLedge = 4;

        static readonly string[] Ledges =
        {
            "Coffee pickup ledge", "Family lunch counter", "Collection desk", "Service parts desk", "Ridge map table"
        };

        // The FBX shows the modules side by side. These offsets reverse that authoring layout.
        static readonly (string name, Vector3 origin)[] Parts =
        {
            ("Gallery return", Vector3.zero),
            ("Response cart finish", new Vector3(3, 0, 0)),
            ("Ridge map frame", new Vector3(-3, 0, 0)),
            ("Refuge ledger", new Vector3(-5, 0, 0)),
            ("Reading coffee", new Vector3(-4, 0, 4)),
            ("Relay counter", new Vector3(-2, 0, 4)),
            ("Collection desk", new Vector3(0, 0, 4)),
            ("Workshop drawers", new Vector3(2, 0, 4)),
            ("Trail supplies", new Vector3(4, 0, 4))
        };

        public static void Apply(PracticeRoom room)
        {
            if (!room || (uint)room.scenarioId >= (uint)Ledges.Length) return;
            var scene = room.gameObject.scene;
            if (!scene.IsValid() || !scene.isLoaded) return;
            Transform art = null, shell = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Location art") art = root.transform;
                if (root.name.StartsWith("Environment / ", System.StringComparison.Ordinal)) shell = root.transform;
            }
            if (!Fits(art, Vector3.zero, Vector3.one) || art.Find(Group)) return;
            var finishRoot = art.Find("Venue finishes");
            if (!finishRoot || !finishRoot.gameObject.activeInHierarchy) return;
            if (!Load(out var parts, out var material, out var problem))
            {
                Debug.LogWarning(problem, room);
                return;
            }

            Transform group = null;
            int id = room.scenarioId;
            void Show(int index, Vector3 position, string suffix = "")
            {
                if (!group)
                {
                    group = new GameObject(Group).transform;
                    group.SetParent(art, false);
                }
                var part = parts[index];
                var item = new GameObject(Parts[index].name + suffix);
                item.transform.SetParent(group, false);
                item.transform.SetLocalPositionAndRotation(position + part.offset, part.rotation);
                item.transform.localScale = part.scale;
                item.AddComponent<MeshFilter>().sharedMesh = part.mesh;
                var renderer = item.AddComponent<MeshRenderer>();
                renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            // Skip any individual fixture which no longer has its surveyed footprint.
            var door = shell ? shell.Find("Return portal") : null;
            var doorCentre = new Vector3(id == 0 ? 8.04f : 8f, 1.3f, -5f);
            if (Visible(door, doorCentre, new Vector3(1.8f, 2.6f, .16f)))
                Show(Door, door.position - Vector3.up * 1.3f);

            void DressCart(string path, Vector3 at, string suffix)
            {
                var cart = art.Find(path);
                if (Fits(cart, at, Vector3.one) &&
                    Visible(cart.Find("Instrument worktop"), at + .85f * Vector3.up, new Vector3(2.62f, .09f, 2.05f)) &&
                    Visible(cart.Find("Enamel drawer housing"), at + .55f * Vector3.up, new Vector3(2.51f, .49f, 1.99f)))
                    Show(Cart, cart.position, suffix);
            }
            DressCart("Response cart", new Vector3(-5.35f, 0, -3.35f), " north");
            DressCart("South concourse/South response station/Response cart", new Vector3(-2.95f, 0, -18f), " south");

            var ledge = room.transform.Find(Ledges[id]);
            var counter = new Vector3(-8f, 0, -16.1f);
            if (Fits(ledge, counter, Vector3.one) &&
                Visible(ledge.Find("Worktop"), counter + .91f * Vector3.up, new Vector3(.68f, .065f, 1.32f)))
                Show(FirstLedge + id, ledge.position);
            if (id != 4) return;

            var board = room.transform.Find("Ridge lookout | trail map station");
            var ridge = new Vector3(4f, 0, 3.4f);
            if (Fits(board, ridge, Vector3.one) &&
                Visible(board.Find("Printed panel"), ridge + new Vector3(0, 1.42f, -.032f), new Vector3(1.45f, .71f, .014f)) &&
                Visible(board.Find("Map shelf"), ridge + new Vector3(0, .99f, -.17f), new Vector3(1.36f, .055f, .32f)))
                Show(Map, board.position);

            var register = room.transform.Find("Refuge trail register");
            var hut = new Vector3(-6.89f, 0, -.20f);
            if (Fits(register, hut, Vector3.one) &&
                Visible(register.Find("Reading shelf"), hut + new Vector3(0, .94f, -.04f), new Vector3(.79f, .055f, .46f)) &&
                Visible(register.Find("Register back"), hut + new Vector3(0, 1.1f, .16f), new Vector3(.82f, .35f, .065f)))
                Show(Register, register.position);
        }

        static bool Fits(Transform node, Vector3 at, Vector3 size) =>
            node && node.gameObject.activeInHierarchy && (node.position - at).sqrMagnitude < .000004f &&
            Quaternion.Angle(node.rotation, Quaternion.identity) < .1f && (node.lossyScale - size).sqrMagnitude < .000004f;

        static bool Visible(Transform node, Vector3 at, Vector3 size) => Fits(node, at, size) &&
            node.TryGetComponent<MeshRenderer>(out var renderer) && renderer.enabled;

        public static bool ValidatePack(out string problem) => Load(out _, out _, out problem);

        struct Part
        {
            internal Mesh mesh;
            internal Vector3 offset, scale;
            internal Quaternion rotation;
        }

        static bool Load(out Part[] parts, out Material material, out string problem)
        {
            parts = null;
            var source = Resources.Load<GameObject>(Sources);
            material = Resources.Load<Material>(Sources + " Finish");
            problem = "PULSE wayfinding material or artwork is missing. The original fixtures remain available.";
            if (!source || !material || !material.shader || !material.shader.isSupported ||
                !Texture(material, "_Print", "Wayfinding Print") || !Texture(material, "_Grain", "Surface Grain"))
                return false;
            problem = "PULSE wayfinding survey has changed. The original fixtures remain available.";
            var zero = source.transform.Find("Survey Origin");
            var east = source.transform.Find("Survey East");
            var up = source.transform.Find("Survey Sky");
            var north = source.transform.Find("Survey North");
            if (!zero || !east || !up || !north || source.GetComponentsInChildren<MeshFilter>(true).Length != Parts.Length)
                return false;
            Vector3 x = east.position - zero.position, y = up.position - zero.position, z = north.position - zero.position;
            if (!Axes(x, y, z)) return false;
            Vector3 Metres(Vector3 p) => new Vector3(Vector3.Dot(p, x) / x.sqrMagnitude,
                Vector3.Dot(p, y) / y.sqrMagnitude, Vector3.Dot(p, z) / z.sqrMagnitude);

            parts = new Part[Parts.Length];
            for (int i = 0; i < parts.Length; i++)
            {
                var node = source.transform.Find(Parts[i].name);
                if (!node || !node.TryGetComponent<MeshFilter>(out var filter) ||
                    !filter.sharedMesh || filter.sharedMesh.subMeshCount != 1) return false;
                // Convert the imported mesh's own axes, including a possible X mirror, once at setup.
                Vector3 right = Metres(node.TransformVector(Vector3.right));
                Vector3 sky = Metres(node.TransformVector(Vector3.up));
                Vector3 front = Metres(node.TransformVector(Vector3.forward));
                if (!Axes(right, sky, front)) return false;
                float sign = Vector3.Dot(Vector3.Cross(sky, front), right) < 0 ? -1 : 1;
                parts[i] = new Part
                {
                    mesh = filter.sharedMesh,
                    offset = Metres(node.position - zero.position) - Parts[i].origin,
                    rotation = Quaternion.LookRotation(front, sky),
                    scale = new Vector3(sign * right.magnitude, sky.magnitude, front.magnitude)
                };
                if (!Envelope(i, parts[i])) return false;
            }
            problem = string.Empty;
            return true;
        }

        static bool Texture(Material material, string key, string name) =>
            material.HasProperty(key) && material.GetTexture(key) is Texture2D map && map && map.name == name &&
            map.width == map.height && map.mipmapCount > 1;

        static bool Axes(Vector3 x, Vector3 y, Vector3 z) =>
            x.sqrMagnitude > 1e-8f && y.sqrMagnitude > 1e-8f && z.sqrMagnitude > 1e-8f &&
            Mathf.Abs(Vector3.Dot(x.normalized, y.normalized)) < .0001f &&
            Mathf.Abs(Vector3.Dot(y.normalized, z.normalized)) < .0001f &&
            Mathf.Abs(Vector3.Dot(z.normalized, x.normalized)) < .0001f;

        static bool Envelope(int i, Part part)
        {
            var bounds = part.mesh.bounds;
            var expected = i switch
            {
                Door => new Bounds(new Vector3(0, 1.291f, 0), new Vector3(1.638f, 2.55f, .217f)),
                Cart => new Bounds(new Vector3(0, .452f, 0), new Vector3(2.643f, .832f, 2.069f)),
                Map => new Bounds(new Vector3(0, .95f, -.07925f), new Vector3(1.587f, 1.896f, .5195f)),
                Register => new Bounds(new Vector3(0, .6615f, -.037f), new Vector3(.834f, 1.322f, .481f)),
                _ => new Bounds(new Vector3(0, .45925f, 0), new Vector3(.688f, .9145f, 1.328f))
            };
            var actual = new Bounds(part.offset + part.rotation * Vector3.Scale(bounds.center, part.scale), Vector3.zero);
            for (int k = 0; k < 8; k++)
            {
                var sign = new Vector3((k & 1) == 0 ? -1 : 1, (k & 2) == 0 ? -1 : 1, (k & 4) == 0 ? -1 : 1);
                var p = bounds.center + Vector3.Scale(bounds.extents, sign);
                actual.Encapsulate(part.offset + part.rotation * Vector3.Scale(p, part.scale));
            }
            return (actual.center - expected.center).sqrMagnitude < .000009f &&
                   (actual.size - expected.size).sqrMagnitude < .000009f;
        }
    }
}
