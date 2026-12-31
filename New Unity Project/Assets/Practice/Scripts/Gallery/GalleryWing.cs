using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    // Runtime-built exploration wing south of the additive gallery. Three south
    // perimeter wall segments are switched off to open a wide gateway into a
    // larger hall with five hands-on Field Posts. Logging a post only fills the
    // Field Guide (FieldWingProgress); it never touches training or exam credit.
    [DisallowMultipleComponent]
    public sealed class GalleryWing : MonoBehaviour
    {
        public const string RootName = "Field Skills Wing";
        public const float HalfWidth = 9f;
        public const float NorthZ = -9f;
        public const float SouthZ = -35f;
        public const float GatewayZ = -10.25f;
        public const float GatewayHalfWidth = 4.55f;
        public const float Ceiling = 5f;
        public static readonly Vector2 Beacon = new Vector2(0f, -24.5f);
        public static readonly Vector2[] PostPositions =
        {
            new Vector2(-6.5f, -14.5f),
            new Vector2(6.5f, -14.5f),
            new Vector2(-6.5f, -24.5f),
            new Vector2(6.5f, -24.5f),
            new Vector2(0f, -31f)
        };
        // TextMesh reads from its local -Z side. Each post faces the central
        // aisle (or the entrance for the last post).
        static readonly float[] PostYaws = { -90f, 90f, -90f, 90f, 180f };
        static readonly string[] RemovedWalls = { "Perimeter wall 16", "Perimeter wall 17", "Perimeter wall 18" };

        public static GalleryWing Active { get; private set; }
        public PracticeRoom Hub { get; private set; }
        public int PostsLogged => session ? session.wing.Logged : 0;
        public bool Complete => session && session.wing.Complete;
        public int CollidersInstalled { get; private set; }
        public int SignsInstalled { get; private set; }

        PracticeSession session;
        readonly List<Post> posts = new List<Post>();
        Transform crystal;
        Light beaconLight;
        Material crystalMaterial, brassGlow, mintGlow;
        int paintedMask = -1;

        sealed class Post
        {
            public int id;
            public Transform root;
            public Renderer marker;
            public Light lamp;
            public ScenarioProp prop;
        }

        sealed class Palette
        {
            public Material floor, wall, trim, wood, metal, glass, stone, leaf, brass, mint;
        }

        void Awake() { Active = this; }
        void OnDestroy() { if (Active == this) Active = null; }

        // Builds the wing inside the additive lobby scene before LobbyConnections
        // scans the gallery roots, so the new lettering joins the sign atlas.
        internal static GalleryWing Build(Scene lobby, PracticeRoom hub)
        {
            if (!lobby.IsValid() || !lobby.isLoaded || lobby.name != "FIRST180_Lobby") return null;
            if (Active) return Active;
            int removed = 0, trimmed = 0;
            Transform hall = null;
            foreach (var root in lobby.GetRootGameObjects())
            {
                if (root.name == "PULSE - TRAINING LOBBY") hall = root.transform;
                foreach (var t in root.GetComponentsInChildren<Transform>(true))
                {
                    for (int i = 0; i < RemovedWalls.Length; ++i)
                        if (t.name == RemovedWalls[i] && t.gameObject.activeSelf)
                        {
                            t.gameObject.SetActive(false);
                            removed++;
                        }
                    // The skirting and timber rail that followed the retired
                    // segments would otherwise still cross the open doorway.
                    if (t.name != "Wall base" && t.name != "Timber wall rail") continue;
                    var p = t.position;
                    if (!t.gameObject.activeSelf || p.z > -10f || Mathf.Abs(p.x) > 3.2f) continue;
                    t.gameObject.SetActive(false);
                    trimmed++;
                }
            }
            var wing = new GameObject(RootName);
            SceneManager.MoveGameObjectToScene(wing, lobby);
            var component = wing.AddComponent<GalleryWing>();
            component.Hub = hub;
            component.session = PracticeSession.Get();
            component.Create();
            component.OpenFinishes(hall);
            if (removed != RemovedWalls.Length)
                Debug.LogWarning("PULSE field wing opened with " + removed + " of " + RemovedWalls.Length + " south wall segments removed.");
            if (trimmed != 6)
                Debug.LogWarning("PULSE field wing opened with " + trimmed + " of 6 gateway skirting and rail segments retired.");
            return component;
        }

        // The shared gallery-finish shader can hide fragments inside a world
        // box. Opening that box over the doorway removes the old porcelain wall
        // and inscription without touching the imported mesh or its survey
        // renderer count, so the remainder of the gallery keeps its cladding.
        internal void OpenFinishes(Transform hall)
        {
            if (!hall) return;
            var finishes = hall.Find(GalleryDesign.Group);
            if (!finishes) return;
            var block = new MaterialPropertyBlock();
            block.SetVector("_WingClipMin", new Vector4(-4.35f, -1f, -12f, 0f));
            block.SetVector("_WingClipMax", new Vector4(4.35f, 5.02f, -9.3f, 0f));
            block.SetFloat("_WingClipOn", 1f);
            bool applied = false;
            foreach (var r in finishes.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (r.name != "Porcelain wall and timber ledger" && r.name != "Welcome and institute inscription") continue;
                var material = r.sharedMaterial;
                if (!material || !material.HasProperty("_WingClipOn") ||
                    !material.HasProperty("_WingClipMin") || !material.HasProperty("_WingClipMax"))
                {
                    Debug.LogWarning("PULSE field wing could not clip " + r.name + " for the gateway.");
                    continue;
                }
                r.SetPropertyBlock(block);
                applied = true;
            }
            if (!applied)
                Debug.LogWarning("PULSE field wing could not find the gallery finishes to open the gateway.");
        }

        void Create()
        {
            var p = new Palette
            {
                floor = Surface("Field wing floor", new Color(.67f, .65f, .61f), .22f),
                wall = Surface("Field wing wall", new Color(.83f, .81f, .76f), .12f),
                trim = Surface("Field wing trim", new Color(.08f, .2f, .23f), .35f),
                wood = Surface("Field wing oak", new Color(.43f, .28f, .16f), .3f),
                metal = Surface("Field wing metal", new Color(.45f, .5f, .52f), .65f),
                glass = Surface("Field wing glazing", new Color(.37f, .58f, .66f), .8f),
                stone = Surface("Field wing stone", new Color(.55f, .56f, .55f), .25f),
                leaf = Surface("Field wing planting", new Color(.18f, .42f, .3f), .1f),
                brass = Surface("Field wing brass", new Color(.93f, .68f, .34f), .5f),
                mint = Surface("Field wing mint", new Color(.24f, .88f, .77f), .5f)
            };
            brassGlow = Glow("Field post available", new Color(1f, .72f, .32f));
            mintGlow = Glow("Field post logged", new Color(.3f, 1f, .82f));
            crystalMaterial = Glow("Field guide beacon", new Color(1f, .72f, .32f));

            BuildShell(p);
            BuildGateway(p);
            BuildBeacon(p);
            for (int i = 0; i < FieldWingProgress.Count; ++i) BuildPost(i, p);
            BuildFurniture(p);
            int signs = 0, colliders = 0;
            foreach (var sign in GetComponentsInChildren<TextMesh>(true)) if (sign) signs++;
            foreach (var surface in GetComponentsInChildren<Collider>(true)) if (surface.enabled) colliders++;
            SignsInstalled = signs;
            CollidersInstalled = colliders;
            RefreshVisuals(true);
        }

        // ---------------------------------------------------------------- shell

        void BuildShell(Palette p)
        {
            // Floor top sits at y = 0, level with the gallery's inset floor.
            Cube("Field Wing Floor", transform, new Vector3(0f, -.05f, (NorthZ + SouthZ) * .5f),
                new Vector3(HalfWidth * 2f, .1f, NorthZ - SouthZ), p.floor, true);
            // Side and south walls.
            float length = NorthZ - SouthZ;
            float middle = (NorthZ + SouthZ) * .5f;
            Cube("Field Wing Wall", transform, new Vector3(-HalfWidth - .15f, Ceiling * .5f, middle),
                new Vector3(.3f, Ceiling, length + .3f), p.wall);
            Cube("Field Wing Wall", transform, new Vector3(HalfWidth + .15f, Ceiling * .5f, middle),
                new Vector3(.3f, Ceiling, length + .3f), p.wall);
            Cube("Field Wing Wall", transform, new Vector3(0f, Ceiling * .5f, SouthZ - .15f),
                new Vector3(HalfWidth * 2f + .6f, Ceiling, .3f), p.wall);
            // North returns close the corners between the curved gallery wall and
            // the new wing; the middle stays open as the gateway.
            Cube("Field Wing Wall", transform, new Vector3(-7.9f, Ceiling * .5f, NorthZ - .25f),
                new Vector3(3.0f, Ceiling, .5f), p.wall);
            Cube("Field Wing Wall", transform, new Vector3(7.9f, Ceiling * .5f, NorthZ - .25f),
                new Vector3(3.0f, Ceiling, .5f), p.wall);
            // Roof and dark skirting make the hall read as a finished room. Keep
            // the roof's north edge inside the wing so it does not overhang the gallery.
            float roofNorth = NorthZ - .25f, roofSouth = SouthZ - .4f;
            Cube("Field Wing Roof", transform, new Vector3(0f, Ceiling + .15f, (roofNorth + roofSouth) * .5f),
                new Vector3(HalfWidth * 2f + .6f, .3f, roofSouth - roofNorth), p.trim);
            foreach (float x in new[] { -HalfWidth + .06f, HalfWidth - .06f })
                Cube("Field Wing Skirting", transform, new Vector3(x, .11f, middle),
                    new Vector3(.12f, .22f, length), p.trim, false);
            Cube("Field Wing Skirting", transform, new Vector3(0f, .11f, SouthZ + .06f),
                new Vector3(HalfWidth * 2f, .22f, .12f), p.trim, false);
            // Ceiling beams and warm practical lights.
            for (int i = 0; i < 4; ++i)
            {
                float z = -13.5f - i * 6f;
                Cube("Field Wing Beam", transform, new Vector3(0f, Ceiling - .14f, z),
                    new Vector3(HalfWidth * 2f, .28f, .34f), p.wood, false);
                var lightGo = new GameObject("Field Wing Light");
                lightGo.transform.SetParent(transform, false);
                lightGo.transform.localPosition = new Vector3(i % 2 == 0 ? -2.2f : 2.2f, Ceiling - .45f, z - .2f);
                var light = lightGo.AddComponent<Light>();
                light.type = LightType.Point;
                light.color = new Color(1f, .93f, .82f);
                light.range = 15f;
                light.intensity = 2.1f;
                light.shadows = LightShadows.None;
            }
        }

        void BuildGateway(Palette p)
        {
            var frame = new GameObject("Field Wing Gateway").transform;
            frame.SetParent(transform, false);
            float z = GatewayZ;
            Cube("Field Wing Gateway Post", frame, new Vector3(-GatewayHalfWidth, 2.15f, z),
                new Vector3(.9f, 4.3f, .9f), p.trim);
            Cube("Field Wing Gateway Post", frame, new Vector3(GatewayHalfWidth, 2.15f, z),
                new Vector3(.9f, 4.3f, .9f), p.trim);
            Cube("Field Wing Gateway Lintel", frame, new Vector3(0f, 4.65f, z),
                new Vector3(GatewayHalfWidth * 2f + .9f, .7f, .9f), p.trim);
            for (int side = 0; side < 2; ++side)
                Cube("Field Wing Gateway Accent", frame,
                    new Vector3(side == 0 ? -GatewayHalfWidth : GatewayHalfWidth, .4f, z),
                    new Vector3(.98f, .8f, .98f), p.brass, false);
            // Carved lettering is readable walking both into and out of the wing.
            Sign("FIELD SKILLS WING", frame, new Vector3(0f, 4.65f, z + .47f), 180f, .105f, new Color(.96f, .8f, .48f));
            Sign("FIELD SKILLS WING", frame, new Vector3(0f, 4.65f, z - .47f), 0f, .105f, new Color(.96f, .8f, .48f));
            Sign("FIVE FIELD POSTS  /  EXPLORE AT YOUR OWN PACE", frame, new Vector3(0f, 4.42f, z + .48f), 180f, .045f, new Color(.86f, .92f, .9f));
            // The gallery's suspended welcome sign now hangs from the new lintel.
            float signTop = 3.59f, lintelBottom = 4.30f;
            foreach (float x in new[] { -2.5f, 2.5f })
                Cube("Field Wing Sign Hanger", frame,
                    new Vector3(x, (signTop + lintelBottom) * .5f, -9.96f),
                    new Vector3(.06f, lintelBottom - signTop + .04f, .06f), p.brass, false);
        }

        void BuildBeacon(Palette p)
        {
            var root = new GameObject("Field Guide Beacon").transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(Beacon.x, 0f, Beacon.y);
            Primitive("Beacon medallion", root, PrimitiveType.Cylinder, new Vector3(0f, .02f, 0f),
                new Vector3(4.4f, .02f, 4.4f), p.trim, false);
            Primitive("Beacon ring", root, PrimitiveType.Cylinder, new Vector3(0f, .045f, 0f),
                new Vector3(3.2f, .012f, 3.2f), p.glass, false);
            Cube("Beacon plinth", root, new Vector3(0f, .28f, 0f), new Vector3(1.5f, .56f, 1.5f), p.metal);
            Cube("Beacon shaft", root, new Vector3(0f, 1.45f, 0f), new Vector3(.72f, 1.8f, .72f), p.trim);
            Cube("Beacon collar", root, new Vector3(0f, 2.42f, 0f), new Vector3(.96f, .14f, .96f), p.brass, false);
            Cube("Beacon header", root, new Vector3(0f, 3.78f, 0f), new Vector3(3.1f, .92f, .14f), p.trim, false);
            var stone = Cube("Beacon crystal", root, new Vector3(0f, 2.8f, 0f),
                new Vector3(.5f, .5f, .5f), crystalMaterial, false);
            stone.transform.localRotation = Quaternion.Euler(38f, 45f, 0f);
            crystal = stone.transform;
            var lightGo = new GameObject("Beacon light");
            lightGo.transform.SetParent(root, false);
            lightGo.transform.localPosition = new Vector3(0f, 3.2f, 0f);
            beaconLight = lightGo.AddComponent<Light>();
            beaconLight.type = LightType.Point;
            beaconLight.range = 12f;
            beaconLight.intensity = 2f;
            beaconLight.shadows = LightShadows.None;
            beaconLight.color = new Color(1f, .72f, .32f);
            Sign("FIELD GUIDE", root, new Vector3(0f, 3.86f, -.085f), 0f, .075f, new Color(.96f, .8f, .48f));
            Sign("FIELD GUIDE", root, new Vector3(0f, 3.86f, .085f), 180f, .075f, new Color(.96f, .8f, .48f));
            Sign("Log all five posts", root, new Vector3(0f, 3.66f, -.085f), 0f, .048f, new Color(.86f, .92f, .9f));
            Sign("Log all five posts", root, new Vector3(0f, 3.66f, .085f), 180f, .048f, new Color(.86f, .92f, .9f));
            Sign("Complete the Field Guide", root, new Vector3(0f, 1.75f, -.37f), 0f, .045f, new Color(.86f, .92f, .9f));
            Sign("Complete the Field Guide", root, new Vector3(0f, 1.75f, .37f), 180f, .045f, new Color(.86f, .92f, .9f));
        }

        void BuildPost(int id, Palette p)
        {
            Vector2 spot = PostPositions[id];
            var root = new GameObject("Field Post " + (id + 1).ToString("00")).transform;
            root.SetParent(transform, false);
            root.localPosition = new Vector3(spot.x, 0f, spot.y);
            Primitive("Field post medallion", root, PrimitiveType.Cylinder, new Vector3(0f, .015f, 0f),
                new Vector3(1.9f, .015f, 1.9f), p.trim, false);
            var pedestal = Cube("Field post " + (id + 1).ToString("00"), root, new Vector3(0f, .5f, 0f),
                new Vector3(.86f, 1f, .86f), p.trim);
            Cube("Field post plinth", root, new Vector3(0f, 1.03f, 0f), new Vector3(1.02f, .08f, 1.02f), p.wood, false);
            var marker = Primitive("Field post marker", root, PrimitiveType.Sphere, new Vector3(0f, 1.32f, 0f),
                new Vector3(.38f, .38f, .38f), brassGlow, false);
            var markerRenderer = marker.GetComponent<Renderer>();
            markerRenderer.shadowCastingMode = ShadowCastingMode.Off;
            float yaw = PostYaws[id];
            // Labels sit above the marker and face the aisle.
            Sign("FIELD POST " + (id + 1).ToString("00"), root, Local(yaw, 0f, 2.05f, -.02f), yaw, .07f,
                new Color(.96f, .8f, .48f));
            Sign(FieldWingProgress.Title(id).ToUpperInvariant(), root, Local(yaw, 0f, 1.82f, -.02f), yaw, .05f,
                new Color(.86f, .92f, .9f));
            var prop = pedestal.AddComponent<ScenarioProp>();
            int captured = id;
            prop.Bind("Log field note " + (id + 1).ToString("00") + " / " + FieldWingProgress.Title(id),
                () => Collect(captured), 2.8f, () => session && !session.wing.Has(captured), () => Time.time);
            posts.Add(new Post { id = id, root = root, marker = markerRenderer, prop = prop });
        }

        void BuildFurniture(Palette p)
        {
            // Two benches against the south wall and planters in the corners.
            foreach (float x in new[] { -5.2f, 5.2f })
            {
                var bench = new GameObject("Field Wing Bench").transform;
                bench.SetParent(transform, false);
                bench.localPosition = new Vector3(x, 0f, -32.9f);
                Cube("Field Wing Bench seat", bench, new Vector3(0f, .48f, 0f), new Vector3(2.3f, .12f, .68f), p.wood);
                Cube("Field Wing Bench base", bench, new Vector3(0f, .21f, 0f), new Vector3(1.9f, .42f, .5f), p.trim);
                Cube("Field Wing Bench back", bench, new Vector3(0f, .86f, -.28f), new Vector3(2.3f, .62f, .1f), p.wood);
            }
            foreach (float x in new[] { -7.6f, 7.6f })
            {
                var planter = new GameObject("Field Wing Planter").transform;
                planter.SetParent(transform, false);
                planter.localPosition = new Vector3(x, 0f, -32.6f);
                Primitive("Field Wing Planter bowl", planter, PrimitiveType.Cylinder, new Vector3(0f, .34f, 0f),
                    new Vector3(1.1f, .34f, 1.1f), p.stone, true);
                Primitive("Field Wing Planter foliage", planter, PrimitiveType.Sphere, new Vector3(0f, 1.05f, 0f),
                    new Vector3(.95f, 1.05f, .95f), p.leaf, false);
            }
            // A slim stone console on each side wall with the exhibit names.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (HalfWidth - .38f);
                Cube("Field Wing Console", transform, new Vector3(x, .52f, -19.5f),
                    new Vector3(.62f, 1.04f, 3.2f), p.stone);
                Cube("Field Wing Console top", transform, new Vector3(x, 1.07f, -19.5f),
                    new Vector3(.72f, .07f, 3.35f), p.wood, false);
                Sign(side < 0 ? "SCENARIOS 01 - 03\nLEFT OF THE GALLERY" : "SCENARIOS 03 - 05\nRIGHT OF THE GALLERY",
                    transform, new Vector3(side * (HalfWidth - .74f), 2.25f, -19.5f), side < 0 ? 90f : -90f, .06f,
                    new Color(.86f, .92f, .9f));
            }
        }

        // -------------------------------------------------------------- runtime

        void Collect(int id)
        {
            if (!session || !session.CollectWingNote(id)) return;
            if (session.uiSounds) session.uiSounds.SelectSound();
            RefreshVisuals(true);
        }

        void Update()
        {
            if (!session) return;
            if (session.wing.Mask != paintedMask) RefreshVisuals(true);
            if (crystal && session && !session.reducedMotion)
                crystal.Rotate(0f, 22f * Time.deltaTime, 0f, Space.World);
        }

        internal void RefreshVisuals(bool force = false)
        {
            if (!session) return;
            int mask = session.wing.Mask;
            if (!force && mask == paintedMask) return;
            paintedMask = mask;
            for (int i = 0; i < posts.Count; ++i)
            {
                var post = posts[i];
                bool logged = session.wing.Has(post.id);
                if (post.marker) post.marker.sharedMaterial = logged ? mintGlow : brassGlow;
            }
            bool done = session.wing.Complete;
            if (crystalMaterial)
            {
                Color tone = done ? new Color(.3f, 1f, .82f) : new Color(1f, .72f, .32f);
                if (crystalMaterial.HasProperty("_EmissionColor")) crystalMaterial.SetColor("_EmissionColor", tone * 1.8f);
                if (crystalMaterial.HasProperty("_Color")) crystalMaterial.color = tone;
            }
            if (beaconLight)
            {
                beaconLight.color = done ? new Color(.3f, 1f, .82f) : new Color(1f, .72f, .32f);
                beaconLight.intensity = done ? 3.2f : 2f;
            }
        }

        internal ScenarioProp PostProp(int id) => (uint)id < posts.Count ? posts[(int)id].prop : null;
        internal Renderer PostMarker(int id) => (uint)id < posts.Count ? posts[(int)id].marker : null;
        internal Light BeaconLight => beaconLight;
        internal Transform Crystal => crystal;

        // ----------------------------------------------------------- primitives

        Vector3 Local(float yaw, float x, float y, float z) =>
            new Vector3(0f, 0f, 0f) + Quaternion.Euler(0f, yaw, 0f) * new Vector3(x, y, z);

        static Material Surface(string name, Color color, float gloss)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
            if (!shader) return null;
            var material = new Material(shader) { name = "PULSE | " + name, hideFlags = HideFlags.DontSave };
            if (material.HasProperty("_Color")) material.color = color;
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", gloss);
            return material;
        }

        static Material Glow(string name, Color color)
        {
            var shader = Shader.Find("Standard") ?? Shader.Find("Legacy Shaders/Diffuse");
            if (!shader) return null;
            var material = new Material(shader) { name = "PULSE | " + name, hideFlags = HideFlags.DontSave };
            if (material.HasProperty("_Color")) material.color = color;
            if (material.HasProperty("_Glossiness")) material.SetFloat("_Glossiness", .45f);
            if (material.HasProperty("_EmissionColor"))
            {
                material.EnableKeyword("_EMISSION");
                material.SetColor("_EmissionColor", color * 1.8f);
                material.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            }
            return material;
        }

        static GameObject Cube(string name, Transform parent, Vector3 position, Vector3 size, Material material, bool collider = true)
        {
            var go = GameObject.CreatePrimitive(PrimitiveType.Cube);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = size;
            Finish(go, material, collider);
            return go;
        }

        static GameObject Primitive(string name, Transform parent, PrimitiveType type, Vector3 position,
            Vector3 scale, Material material, bool collider)
        {
            var go = GameObject.CreatePrimitive(type);
            go.name = name;
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localScale = scale;
            Finish(go, material, collider);
            return go;
        }

        static void Finish(GameObject go, Material material, bool collider)
        {
            var renderer = go.GetComponent<MeshRenderer>();
            if (renderer)
            {
                if (material) renderer.sharedMaterial = material;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = true;
            }
            if (!collider)
            {
                var surface = go.GetComponent<Collider>();
                if (surface) { surface.enabled = false; Destroy(surface); }
            }
        }

        static TextMesh Sign(string text, Transform parent, Vector3 position, float yaw, float size, Color color)
        {
            var go = new GameObject("Sign · " + text.Replace('\n', ' '));
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            var mesh = go.AddComponent<TextMesh>();
            mesh.text = text;
            mesh.anchor = TextAnchor.MiddleCenter;
            mesh.alignment = TextAlignment.Center;
            mesh.characterSize = size;
            mesh.fontSize = 64;
            mesh.lineSpacing = .95f;
            mesh.color = color;
            var renderer = go.GetComponent<MeshRenderer>();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            return mesh;
        }
    }
}
