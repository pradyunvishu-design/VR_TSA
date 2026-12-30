using UnityEngine;
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine.SceneManagement;
#endif

namespace First180.Practice
{
    /// <summary>Seat only the surveyed, independent dining decorations on scene copies.</summary>
    public static partial class FixtureFit
    {
        // Fallback for scenes entered without the Play Mode reload callback. Players receive
        // the baked placement and need neither the survey nor a renderer scan at runtime.
        [System.Diagnostics.Conditional("UNITY_EDITOR")]
        public static void Apply(PracticeRoom room)
        {
#if UNITY_EDITOR
            if (room && Application.IsPlaying(room.gameObject))
                Fit(room.gameObject.scene, room);
#endif
        }

#if UNITY_EDITOR
        public static void PrepareSceneCopy(Scene scene)
        {
            if (BuildPipeline.isBuildingPlayer || EditorApplication.isPlayingOrWillChangePlaymode)
                Fit(scene, null);
        }

        const string Art = "Assets/Practice/Art/Interiors/";
        const string Hall = "Dining architecture and furnishings";
        const string South = "South concourse";
        const string West = "West long table";
        const string East = "East cross table";

        readonly struct Pin
        {
            public readonly string kind;
            public readonly Vector3 at, scale;
            public readonly float yaw;
            public Pin(string kind, float x, float y, float z, float yaw, float sx, float sy, float sz)
            {
                this.kind = kind;
                at = new Vector3(x, y, z);
                scale = new Vector3(sx, sy, sz);
                this.yaw = yaw;
            }
        }

        readonly struct Setting
        {
            public readonly string group;
            public readonly Pin food, dish, table;
            public readonly float height;

            public Setting(string group, float height, Pin food, Pin dish, Pin table = default)
            {
                this.group = group;
                this.height = height;
                this.food = food;
                this.dish = dish;
                this.table = table;
            }
        }

        static void Fit(Scene scene, PracticeRoom caller)
        {
            if (!scene.IsValid()) return;
            int id;
            switch (scene.path)
            {
                case "Assets/Practice/Scenes/Cafe_Anaphylaxis.unity": id = 0; break;
                case "Assets/Practice/Scenes/Dining_ObstructedAirways.unity": id = 1; break;
                default: return;
            }

            Transform art = null;
            PracticeRoom room = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                if (root.name == "Location art")
                {
                    if (art) return;
                    art = root.transform;
                }
                if (root.TryGetComponent<PracticeRoom>(out var found))
                {
                    if (room) return;
                    room = found;
                }
            }
            if (!art || !room || room.scenarioId != id || (caller && caller != room)) return;

            var dining = Unique(art, Hall);
            var concourse = Unique(art, South);
            var west = Unique(dining, West);
            var east = Unique(dining, East);
            foreach (var setting in id == 0 ? Cafe : Relay)
            {
                var group = setting.group switch
                {
                    Hall => dining,
                    South => concourse,
                    West => west,
                    East => east,
                    _ => null
                };
                if (!group) continue;
                var food = Find(group, setting.food);
                if (!food) continue;
                var dish = Find(group, setting.dish);
                if (!dish) continue;
                bool nested = setting.dish.kind == "bowl";
                if (nested && (setting.food.kind != "salad" || !Find(group, setting.table, true))) continue;

                // This food model contains its own brown dish. Hide only its separate
                // redundant white renderer. Keep both hierarchies and all table colliders.
                Vector3 p = food.transform.position;
                p.y = setting.height;
                food.transform.position = p;
                if (nested) dish.enabled = false;
            }
        }

        static Transform Unique(Transform group, string name)
        {
            if (!group) return null;
            Transform result = null;
            foreach (Transform child in group)
            {
                if (child.name != name) continue;
                if (result) return null;
                result = child;
            }
            return result;
        }

        static MeshRenderer Find(Transform group, Pin pin, bool table = false)
        {
            if (string.IsNullOrEmpty(pin.kind)) return null;
            Transform leaf = null;
            foreach (Transform child in group)
            {
                if (child.name != pin.kind || (child.position - pin.at).sqrMagnitude > .001f * .001f)
                    continue;
                if (leaf) return null; // ambiguous even if only one copy has the expected components
                leaf = child;
            }
            if (!leaf) return null;
            if (group.name == South && pin.kind != "Tray slide")
            {
                if (leaf.childCount != 1) return null;
                var clone = leaf.GetChild(0);
                if (clone.name != pin.kind + "(Clone)" || clone.childCount != 1) return null;
                leaf = clone.GetChild(0);
                if (leaf.name != "default") return null;
            }
            // Never apply twice or fight another placement system. A fitted object is
            // at least 8 mm from its surveyed pose. Match only within 0.2 mm.
            if (leaf.childCount != 0 || !leaf.gameObject.activeInHierarchy ||
                (leaf.position - pin.at).sqrMagnitude > .0002f * .0002f ||
                (leaf.lossyScale - pin.scale).sqrMagnitude > .0002f * .0002f ||
                Quaternion.Angle(leaf.rotation, Quaternion.Euler(0, pin.yaw, 0)) > .07f ||
                GameObjectUtility.GetStaticEditorFlags(leaf.gameObject) != StaticEditorFlags.BatchingStatic)
                return null;
            for (var ancestor = leaf.parent; ancestor; ancestor = ancestor.parent)
            {
                bool tableRoot = table && pin.kind == "table" && ancestor == leaf.parent.parent;
                if (ancestor.GetComponents<Component>().Length != (tableRoot ? 2 : 1)) return null;
                if (tableRoot && !SupportBox(ancestor, new Vector3(0, .395f, 0),
                    new Vector3(1.0816903f, .79f, 2.034607f))) return null;
            }

            // The existing stainless counter has its own collider. It is read only.
            bool counter = table && pin.kind == "Stainless pass";
            if (leaf.GetComponents<Component>().Length != (counter ? 4 : 3) ||
                (counter && !SupportBox(leaf, Vector3.zero, Vector3.one)) ||
                !leaf.TryGetComponent<MeshRenderer>(out var renderer) || renderer.isPartOfStaticBatch ||
                !leaf.TryGetComponent<MeshFilter>(out var filter) || !filter.sharedMesh) return null;

            Mesh mesh = filter.sharedMesh;
            var bounds = mesh.bounds;
            Vector3 size = Dimensions(pin.kind);
            bool primitive = table && pin.kind != "table";
            var center = primitive ? Vector3.zero : new Vector3(0f, .5f * size.y, 0f);
            if ((bounds.size - size).sqrMagnitude > .0004f * .0004f ||
                (bounds.center - center).sqrMagnitude > .0004f * .0004f) return null;
            if (primitive) return mesh.name == "Cube" ? renderer : null;
            var path = Art + (table ? "Furniture/" : "Food/") + pin.kind + ".obj";
            if (AssetDatabase.GetAssetPath(mesh) != path) return null;
            if (!table && (!renderer.enabled || !renderer.sharedMaterial ||
                AssetDatabase.GetAssetPath(renderer.sharedMaterial) != Art + "Materials/Food palette.mat"))
                return null;
            return renderer;
        }

        static bool SupportBox(Transform tr, Vector3 center, Vector3 size) =>
            tr.TryGetComponent<BoxCollider>(out var box) && box.enabled && !box.isTrigger &&
            (box.center - center).sqrMagnitude <= .0002f * .0002f &&
            (box.size - size).sqrMagnitude <= .0002f * .0002f;
#endif
    }
}
