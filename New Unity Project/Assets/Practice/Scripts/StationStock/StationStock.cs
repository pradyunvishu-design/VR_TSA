using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace First180.Practice
{
    /// <summary>
    /// Optional certification overlay for the two existing carts. The room still owns
    /// personal devices, training, the portable cases, contact tests and the workshop.
    /// </summary>
    public static class StationStock
    {
        const string Shelf = "Assessment supplies";
        const string South = "South concourse/South response station";
        const string PlateSuffix = " tray label";

        // Metres in the cart footprint. The worktop is at .895. A negative Z edge
        // faces yaw zero. The four keys occupy one shallow strip on the positive Z edge.
        static readonly (string id, string label, float x, float z, float yaw)[] Slots =
        {
            ("rub",        "Rub\ngesture",        -1.050f,  .805f, 180f),
            ("loosen",     "Band\nrelease",        -.645f,  .805f, 180f),
            ("thrusts",    "Abdominal\nthrust",    -.240f,  .805f, 180f),
            ("backblows",  "Back\nblow",            .165f,  .805f, 180f),
            ("water",      "Water\nbottle",        -.690f, -.710f,   0f),
            ("call",       "Simulation\nphone",    -.230f, -.710f,   0f),
            ("protect",    "Dry\ngauze",            .230f, -.710f,   0f),
            ("shelter",    "Dry\nlayers",           .690f, -.710f,   0f),
            ("safety",     "Protective\ngloves",  -1.015f,  .237f,  90f),
            ("monitor",    "Observation\ncard",   -1.015f, -.237f,  90f),
            ("pressure",   "Pressure\ndressing",   1.015f, -.095f, -90f),
            ("tourniquet", "Tourniquet\ntrainer",  1.015f, -.495f, -90f)
        };

        // Call once after InstallCases, FitPersonalGear and PrepareWorkshop. No update
        // loop, scene edits, new art, or changes to treatment eligibility.
        public static bool Install(PracticeRoom room, TreatmentManager care)
        {
            if (!Application.isPlaying || !room || !room.Assessment || (uint)room.scenarioId >= 5u ||
                !care || care.gameObject != room.gameObject || room.EmergencyActive || care.held) return false;
            // Keep the original personal-device fallback if the wearer or model failed.
            if (room.scenarioId == 0 && (!care.HasPersonalDevice || !care.PersonalTrainer ||
                !care.PersonalTrainer.Art)) return false;

            Transform art = null, equipment = null;
            foreach (var root in room.gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "Location art") art = root.transform;
                if (root.name == "Interactive response equipment") equipment = root.transform;
            }
            if (!art || !equipment) return false;
            var north = art.Find("Response cart");
            var south = art.Find(South + "/Response cart");
            if (!north || !south) return false;
            var a = north.Find(Shelf);
            var b = south.Find(Shelf);
            if (a || b) return a && b && a.gameObject.activeInHierarchy && b.gameObject.activeInHierarchy;

            var sites = new[]
            {
                new Site(north, equipment),
                new Site(south, art.Find(South + "/South response equipment"))
            };
            bool installed = false;
            try
            {
                var font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                if (!font) return false;
                for (int i = 0; i < sites.Length; i++)
                    if (!sites[i].Ready(care.Kit(i))) return false;
                foreach (var site in sites) if (!site.Build(font)) return false;
                // Activate both complete overlays before hiding any original. An
                // inactive shelf cannot be hit by controller, mouse or scene scans.
                foreach (var site in sites) if (!site.Show()) return false;
                foreach (var site in sites) site.HideOriginal();
                installed = true;
                return true;
            }
            catch (Exception error) when (error is UnityException or ArgumentException)
            {
                // Some import and built-in resource failures throw instead of
                // returning null. Preserve the rest of the room's startup.
                Debug.LogWarning("PULSE stock asset unavailable. " + error.Message, room);
                return false;
            }
            finally
            {
                if (!installed) foreach (var site in sites) site.Abort();
            }
        }

        sealed class Site
        {
            readonly Transform cart, gear;
            readonly List<GameObject> plates = new List<GameObject>();
            readonly TreatmentTool[] tools = new TreatmentTool[Slots.Length];
            Mesh shape;
            Material enamel, lettering;
            GameObject staged;
            bool hidden;

            public Site(Transform cart, Transform gear)
            {
                this.cart = cart;
                this.gear = gear;
            }

            public bool Ready(ResponseKit kit)
            {
                if (!gear || !gear.gameObject.activeInHierarchy || !cart.gameObject.activeInHierarchy ||
                    !kit || kit.transform.parent != cart || !kit.Handle || !kit.CanSend) return false;
                var top = cart.Find("Instrument worktop");
                if (!top || !top.gameObject.activeInHierarchy || cart.lossyScale != Vector3.one ||
                    top.localPosition != Vector3.up * .85f || top.localRotation != Quaternion.identity ||
                    top.localScale != new Vector3(2.62f, .09f, 2.05f) ||
                    kit.transform.localPosition != new Vector3(.85f, .897f, .65f) ||
                    Quaternion.Angle(kit.transform.localRotation, Quaternion.Euler(0,180,0)) > .1f) return false;

                int signs = 0;
                var items = new HashSet<string>();
                foreach (Transform child in gear)
                {
                    if (child.TryGetComponent<TreatmentTool>(out var tool))
                    {
                        if (tool.Held || tool.Fitted || tool.PersonalDevice || tool.StationGrip) return false;
                        if (!items.Add(tool.actionId)) return false;
                        if (tool.actionId is "epinephrine" or "preserve")
                        {
                            if (child.gameObject.activeSelf) return false;
                        }
                        else if (!Array.Exists(Slots, slot => slot.id == tool.actionId)) return false;
                    }
                    else if (child.name == "Equipment label" && child.TryGetComponent<TextMesh>(out _) &&
                        child.TryGetComponent<MeshRenderer>(out var type))
                    {
                        lettering = type.sharedMaterial;
                        if (!lettering) return false;
                        signs++;
                    }
                    else return false;
                }
                foreach (Transform child in cart)
                {
                    if (!child.name.EndsWith(PlateSuffix, StringComparison.Ordinal)) continue;
                    if (!child.TryGetComponent<MeshFilter>(out var filter) ||
                        !child.TryGetComponent<MeshRenderer>(out var renderer)) return false;
                    shape = filter.sharedMesh;
                    enamel = renderer.sharedMaterial;
                    if (!shape || !enamel) return false;
                    if (child.gameObject.activeSelf) plates.Add(child.gameObject);
                }
                return items.Contains("safety") && items.Contains("call") && items.Contains("monitor") &&
                    signs == items.Count && plates.Count == items.Count;
            }

            public bool Build(Font font)
            {
                staged = new GameObject(Shelf);
                staged.SetActive(false);
                staged.transform.SetParent(cart, false);
                var text = new TextMesh[Slots.Length];
                var strip = Part("Practice gestures", Vector3.zero, Quaternion.identity);
                for (int i = 0; i < Slots.Length; i++)
                {
                    var (id, label, x, z, yaw) = Slots[i];
                    var turn = Quaternion.Euler(0, yaw, 0);
                    var edge = turn * Vector3.back;
                    var point = new Vector3(x, .98f, z);
                    var handle = Part(label.Replace('\n', ' '), point, turn);
                    var box = handle.gameObject.AddComponent<BoxCollider>();
                    box.isTrigger = true;
                    var tool = handle.gameObject.AddComponent<TreatmentTool>();
                    tool.actionId = id;
                    tool.holdSeconds = id == "pressure" ? 4 : id is "backblows" or "thrusts" ? 3 : 2;
                    tool.Prepare();
                    if (!tool.Art) return false;
                    tools[i] = tool;
                    bool gesture = tool.Gesture;
                    if (gesture && !handle.gameObject.AddComponent<StationGesture>().Bind(tool)) return false;
                    // Include both the object and its name in a single ray hit. Keep the
                    // graphic on the cart when the object is taken or fitted to a patient.
                    box.center = gesture ? new Vector3(0,-.036f,0) : new Vector3(0,-.012f,-.070f);
                    box.size = gesture ? new Vector3(.368f,.092f,.195f) : new Vector3(.325f,.140f,.380f);
                    var position = new Vector3(x, gesture ? .940f : .916f, z) + (gesture ? 0f : .194f)*edge;
                    var face = turn * Quaternion.Euler(gesture ? 64f : 75f, 0, 0);
                    var parent = gesture ? strip : staged.transform;
                    var plate = Part("Enamel", position, face, parent);
                    plate.localScale = gesture ? new Vector3(.358f,.174f,.008f) : new Vector3(.316f,.112f,.008f);
                    plate.gameObject.AddComponent<MeshFilter>().sharedMesh = shape;
                    var surface = plate.gameObject.AddComponent<MeshRenderer>();
                    surface.sharedMaterial = enamel;
                    surface.shadowCastingMode = ShadowCastingMode.Off;
                    var sign = Part("Stock label", position + face * Vector3.back * .006f, face, parent);
                    var caption = sign.gameObject.AddComponent<TextMesh>();
                    caption.font = font;
                    caption.anchor = TextAnchor.MiddleCenter;
                    caption.alignment = TextAlignment.Center;
                    caption.fontSize = 48;
                    caption.characterSize = gesture ? .011f : .008f;
                    caption.color = Color.white;
                    caption.text = label;
                    var renderer = caption.GetComponent<MeshRenderer>();
                    renderer.sharedMaterial = lettering;
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    text[i] = caption;
                }
                staged.AddComponent<WorldSignAtlas>().signs = text;
                return true;
            }

            Transform Part(string name, Vector3 position, Quaternion rotation, Transform parent = null)
            {
                var part = new GameObject(name).transform;
                part.SetParent(parent ? parent : staged.transform, false);
                part.SetLocalPositionAndRotation(position, rotation);
                return part;
            }

            public bool Show()
            {
                staged.SetActive(true);
                foreach (var tool in tools)
                    if (!tool.Accessible || !tool.TryGetComponent<BoxCollider>(out var box) || !box.enabled)
                        return false;
                return true;
            }

            public void HideOriginal()
            {
                hidden = true;
                gear.gameObject.SetActive(false);
                foreach (var plate in plates) plate.SetActive(false);
            }

            public void Abort()
            {
                if (staged)
                {
                    staged.SetActive(false);
                    Object.Destroy(staged);
                }
                if (!hidden) return;
                gear.gameObject.SetActive(true);
                foreach (var plate in plates) plate.SetActive(true);
            }
        }
    }
}
