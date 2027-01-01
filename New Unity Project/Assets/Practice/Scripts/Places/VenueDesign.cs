using System;
using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    /// <summary>Applies the art pass to the existing practice scene, once per visit.</summary>
    public static class VenueDesign
    {
        const string Group = "Venue finishes";
        const string Bay = "PULSE simulation enclosure";
        const string Concourse = "South concourse";
        const string Dining = "Dining architecture and furnishings";
        const string Fitting = "Fitting benches | vice and hand tools";
        const string Drilling = "Guarded drilling cell | machine isolation";
        const string Refuge = "North Ridge winter refuge";
        static readonly (string model, float pitch, float yaw, float intensity, Color color)[] Profiles =
        {
            ("Switchback", 32f, -111f, .70f, new Color(1f, .94f, .84f)),
            ("RelayHall", 54f, -56f, .73f, new Color(.98f, .98f, 1f)),
            ("ParcelExchange", 38.3f, -157.1f, .72f, new Color(.99f, .96f, .91f)),
            ("Fabrication", 25.2f, -61.3f, .79f, new Color(1f, .94f, .82f)),
            ("NorthRidge", 32.25f, -43.1f, .86f, new Color(1f, .94f, .84f))
        };

        // Keep the original scene fully playable if imported into a project without the art pack.
        // In particular, don't touch lobby objects, response tools, collisions or navigation.
        public static void Apply(PracticeRoom room)
        {
            if (!room || room.scenarioId < 0 || room.scenarioId >= Profiles.Length) return;
            int id = room.scenarioId;
            Transform art = null, shell = null;
            Light daylight = null;
            foreach (var root in room.gameObject.scene.GetRootGameObjects())
            {
                if (root.name == "Location art") art = root.transform;
                else if (root.name.StartsWith("Environment / ", StringComparison.Ordinal)) shell = root.transform;
                else if (root.name == "Daylight") daylight = root.GetComponent<Light>();
            }
            if (!art || !shell || art.Find(Group)) return;
            var hall = art.Find(Dining);
            var bay = art.Find(Bay);
            var refuge = art.Find(Refuge);
            var south = art.Find(Concourse);
            if (!south || (id <= 1 && !hall)) return;
            if (id == 4 ? !refuge : !bay) return;
            if (id == 2 && !bay.Find("Road rescue hall")) return;
            if (id == 3 && (!art.Find(Fitting) || !art.Find(Drilling))) return;

            var profile = Profiles[id];
            if (!Install(art, profile.model)) return;
            Clad(shell, "Floor", "Left wall", "Right wall", "Rear wall");
            if (bay) Clad(bay, "West", "East", "Entry", "Rear", "Ceiling");
            if (id == 2 || id == 3)
            {
                // Glazing moves to the side of the dispatch / inspection rooms in these two bays.
                Clad(bay, "Observation station");
                var sign = bay.Find("Equipment identification");
                if (sign)
                    foreach (Transform part in sign)
                    {
                        if (part.name != "Suspension") continue;
                        float end = id == 2 ? 6.82f : 6.607f - .157f * Mathf.Abs(part.position.x);
                        float length = end - 3.24f;
                        var position = part.localPosition;
                        position.y = .28f + length * .5f;
                        part.localPosition = position;
                        part.localScale = new Vector3(.028f, length, .028f);
                    }
            }
            Clad(south, "Concourse floor", "Seating strip", "Floor joint", "Threshold inlay",
                "Lower wall panel", "Protective wall rail", "Beam", "Fixture frame", "Light diffuser",
                "Sign suspension", "Hall name reverse");
            if (id <= 1)
                Clad(hall, "Ceiling", "Ceiling joist", "Pendant drop", "lampSquareCeiling",
                    "Left dado", "Chair rail", "Low window wall", "High window wall", "Window sill",
                    "Window head", "Window glass", "Window jamb", "Transom");
            var finishes = art.Find(Group);
            switch (id)
            {
                case 0: Switchback(hall, south); break;
                case 1: RelayHall(hall, south); break;
                case 2: ParcelExchange(art, bay, south); break;
                case 3: Fabrication(art, south); break;
                case 4:
                    NorthRidge(refuge, south);
                    finishes.gameObject.AddComponent<VenueWeather>().Bind(room, refuge);
                    break;
            }
            if (id != 0) finishes.gameObject.AddComponent<VenueMotion>().Bind(room);
            // The imported artwork may require a mirror or a unit conversion. The measured
            // world-space furniture footprints belong to the original, unscaled scene root.
            VenueSeats.AddBoundaries(id, art);
            if (daylight)
            {
                daylight.transform.rotation = Quaternion.Euler(profile.pitch, profile.yaw, 0f);
                daylight.intensity = profile.intensity;
                daylight.color = profile.color;
                daylight.shadowStrength = .76f;
            }
        }

        internal static bool Install(Transform art, string venue, string groupName = Group)
        {
            var model = Resources.Load<GameObject>("Places/" + venue);
            var surface = Resources.Load<Material>("Places/" + venue + " Finish");
            var glass = Resources.Load<Material>("Places/Window Glass");
            if (!model || !surface || !glass || !surface.shader.isSupported || !glass.shader.isSupported)
            {
                Debug.LogWarning($"PULSE: missing venue finish for {venue}. Keeping the original scenery.", art);
                return false;
            }
            var root = new GameObject(groupName).transform;
            root.SetParent(art, false);
            var instance = UnityEngine.Object.Instantiate(model, root, false);
            if (!Align(root, instance.transform))
            {
                root.gameObject.SetActive(false);
                UnityEngine.Object.Destroy(root.gameObject);
                Debug.LogWarning($"PULSE: incomplete venue survey for {venue}. Keeping the original scenery.", art);
                return false;
            }
            foreach (var renderer in root.GetComponentsInChildren<MeshRenderer>(true))
            {
                bool isGlass = renderer.name.StartsWith("Glass ", StringComparison.Ordinal);
                renderer.sharedMaterial = isGlass ? glass : surface;
                // The Blender meshes carry baked daylight, ambient contacts and luminaire pools.
                // Only moving objects and retained furnishings need realtime shadows.
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = !isGlass;
                renderer.lightProbeUsage = LightProbeUsage.Off;
                renderer.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }
            return true;
        }

        // Four one-metre survey points make the pack independent of the FBX axis-conversion setting.
        // Refuse malformed art before covering even a single original renderer.
        static bool Align(Transform root, Transform instance)
        {
            Transform zero = null, east = null, sky = null, north = null;
            foreach (var node in instance.GetComponentsInChildren<Transform>(true))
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
            Vector3 Relative(Transform point) => root.InverseTransformVector(point.position - zero.position);
            var x = Relative(east);
            var y = Relative(sky);
            var z = Relative(north);
            if (x.magnitude < .0001f || y.magnitude < .0001f || z.magnitude < .0001f) return false;
            var correction = Quaternion.Inverse(Quaternion.LookRotation(z, y));
            instance.localRotation = correction * instance.localRotation;
            instance.localPosition -= root.InverseTransformPoint(zero.position);
            float parity = (correction * x).x < 0 ? -1f : 1f;
            root.localScale = new Vector3(parity / x.magnitude, 1f / y.magnitude, 1f / z.magnitude);
            return Vector3.Distance(root.parent.InverseTransformPoint(east.position), Vector3.right) < .001f &&
                Vector3.Distance(root.parent.InverseTransformPoint(sky.position), Vector3.up) < .001f &&
                Vector3.Distance(root.parent.InverseTransformPoint(north.position), Vector3.forward) < .001f;
        }

        // Only the named scenic renderers have an exact visual counterpart in the new model.
        // Keep the original transforms active, including their collision shapes and references.
        static void Clad(Transform parent, params string[] names)
        {
            foreach (Transform child in parent)
            {
                if (Array.IndexOf(names, child.name) < 0) continue;
                foreach (var renderer in child.GetComponentsInChildren<MeshRenderer>(true))
                    renderer.enabled = false;
            }
        }

        static void Switchback(Transform hall, Transform south)
        {
            Clad(hall, "Espresso wall", "Oak screen", "SWITCHBACK", "COFFEE  /  WINDOW SEATS",
                "Switchback counter inlay", "Oak service plinth", "Fluted fascia", "Panel rib",
                "Limestone countertop", "kitchenCoffeeMachine", "pottedPlant", "plantSmall1",
                "tableRound", "chairRounded");
            Clad(south, "Oak acoustic slat", "Pastry counter", "Stone counter top", "kitchenCoffeeMachine",
                "BAKERY", "BAKERY panel", "READING ROOM", "READING ROOM panel", "Bookcase back",
                "Bookcase cheek", "Library shelf", "Book", "Reading island", "Reading island rim",
                "Periodical", "Open reading copy", "Book gutter", "plantSmall1", "benchCushion",
                "tableRound", "chairRounded", "chairModernCushion");
        }

        static void RelayHall(Transform hall, Transform south)
        {
            Clad(hall, "Servery backdrop", "Continuous canopy", "RELAY HALL", "Serving hatch",
                "Tile backsplash", "Pickup counter", "Stainless pass", "Tray rail",
                "01   /   HOT PLATES", "02   /   SALAD", "pottedPlant", "benchCushion");
            foreach (Transform cluster in hall)
                if (cluster.name == "West long table" || cluster.name == "East cross table")
                    Clad(cluster, "table", "bench");
            Clad(south, "SOUTH COMMONS", "SOUTH COMMONS panel", "Water station", "Water station worktop",
                "Dispenser", "Dispensing tap", "Servery wall tile", "Grill service window", "Pass counter",
                "Tray slide", "GARDEN GRILL", "GARDEN GRILL panel", "bench", "table", "benchCushion",
                "tableRound", "pottedPlant");
        }

        static void ParcelExchange(Transform art, Transform bay, Transform south)
        {
            Clad(bay, "Road rescue hall");
            Clad(art, "Riverside freight spur | shoulder", "Port authority | distant silos and sheds",
                "Work zone | barrier taper");
            Clad(south, "PARCEL EXCHANGE", "PARCEL EXCHANGE panel", "PARCEL DISPATCH",
                "PARCEL DISPATCH panel", "Roll-up door surround", "Shutter", "Shutter joint",
                "DOCK  03 panel", "DOCK  03", "DOCK  04 panel", "DOCK  04", "Dock guard",
                "Dock floor marking", "Freight pallet", "Sorting pallet", "Lane divider",
                "Storage rack upright", "Pallet rack tier", "Outbound scale", "box", "cone");
        }

        static void Fabrication(Transform art, Transform south)
        {
            // Retain the authored Poly Haven drill presses, vises, service wrench, stools and chests.
            Clad(art, "Fabrication annex | clerestory structure");
            Clad(art.Find(Fitting), "Bench front apron", "Laminated hardwood top", "Lower shelf",
                "Welded box leg", "Shadow board", "Peg rail mounting hole", "TOOL ROOM", "Enamel sign");
            Clad(art.Find(Drilling), "Bench front apron", "Laminated hardwood top", "Lower shelf",
                "Welded box leg", "Cell boundary", "D-04", "Electrical isolator", "Enamel sign",
                "Front guard post", "Guard mesh horizontal", "Guard upper rail", "Lockout switch",
                "Operator mat", "Rear finger guard", "Rear guard post", "Rear hazard rail");
            Clad(south, "ASSEMBLY", "ASSEMBLY panel", "ASSEMBLY FLOOR", "ASSEMBLY FLOOR panel",
                "Assembly cart", "Assembly surface", "Bench base", "Hanging tool", "Inspection drawing",
                "Machine stand", "Machine table", "Perforated toolboard", "TOOL CRIB", "TOOL CRIB panel",
                "Tool shadow board", "Workbench top", "adjustable_wrench");
            // The two south chests were facing into the wall. Their box colliders are centred.
            foreach (Transform item in south)
                if (item.name == "metal_tool_chest" && item.localPosition.z < -25f)
                    item.localRotation = Quaternion.Euler(0, 180f, 0);
        }

        static void NorthRidge(Transform refuge, Transform south)
        {
            // Leave the stepped deck, shelter bounds, wind mix, light, tools and snow emitters intact.
            Clad(refuge, "Timber rescue shelter", "Snow-covered Kenney firs and glacial boulders",
                "Snowpack and forked foot trail", "Sawtooth skyline", "Refuge gable sign");
            Clad(south, "Waypost", "Waypost blaze", "Boundary rope", "Lookout rail post",
                "Lookout rail", "Lower rail", "Junction post", "REFUGE", "REFUGE panel",
                "OVERLOOK", "OVERLOOK panel", "NORTH RIDGE LOOKOUT", "NORTH RIDGE LOOKOUT panel", "bench");
        }
    }
}
