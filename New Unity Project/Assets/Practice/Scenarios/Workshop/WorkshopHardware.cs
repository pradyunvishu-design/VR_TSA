using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    // One unanimated FBX, in the same metre and vertex-colour convention as Places.
    internal sealed class WorkshopHardware
    {
        public Transform Hinge { get; private set; }
        public Transform Contact { get; private set; }
        public GameObject Pilot { get; private set; }

        public static WorkshopHardware Mount(Transform contents)
        {
            var asset = Resources.Load<GameObject>("PulseWorkshop/WorkshopHardware");
            var finish = Resources.Load<Material>("PulseWorkshop/WorkshopFinish");
            if (!asset || !finish || !finish.shader || !finish.shader.isSupported) return null;

            var frame = new GameObject("Workshop import frame").transform;
            frame.SetParent(contents, false);
            var model = Object.Instantiate(asset, frame, false).transform;
            var bed = model.Find("Pin bed");
            var bracket = model.Find("Ridge bracket");
            var housing = model.Find("Contact case");
            var arm = model.Find("Contact arm");
            var pilot = model.Find("Pilot strip");
            var renderers = model.GetComponentsInChildren<MeshRenderer>();
            if (!bed || !bracket || !housing || !arm || !pilot || renderers.Length != 5 || !Align(frame, model))
            {
                frame.gameObject.SetActive(false);
                Object.Destroy(frame.gameObject);
                return null;
            }
            foreach (var part in renderers)
            {
                part.sharedMaterial = finish;
                part.shadowCastingMode = ShadowCastingMode.Off;
                part.lightProbeUsage = LightProbeUsage.Off;
                part.reflectionProbeUsage = ReflectionProbeUsage.Off;
            }

            // Transfer the corrected meshes at the origin before placing the two assemblies.
            Transform MountPart(string label, Transform mesh)
            {
                var pivot = new GameObject(label).transform;
                pivot.SetParent(contents, false);
                mesh.SetParent(pivot, true);
                return pivot;
            }

            var bench = MountPart("North Ridge | checking fixture", bed);
            var hinge = MountPart("Bracket pivot", bracket);
            var guard = MountPart("Drill guard | contact indicator", housing);
            pilot.SetParent(guard, true);
            var contact = MountPart("Indicator pivot", arm);
            Object.Destroy(frame.gameObject);

            hinge.SetParent(bench, false);
            hinge.localPosition = new Vector3(0f, .043f, .072f);
            // Face the east side of the island, between the drawing and the existing vice.
            bench.localPosition = new Vector3(.31f, .981f, -17.83f);
            bench.localRotation = Quaternion.Euler(0f, -90f, 0f);
            contact.SetParent(guard, false);
            contact.localPosition = new Vector3(-.066f, .030f, -.084f);
            // Front of the east upright, above and clear of the existing isolator and pickup.
            guard.localPosition = new Vector3(4.58f, 1.70f, 4.065f);
            return new WorkshopHardware { Hinge = hinge, Contact = contact, Pilot = pilot.gameObject };
        }

        // Validate the imported unit and handedness before detaching any of its batches.
        static bool Align(Transform frame, Transform model)
        {
            var origin = model.Find("Survey Origin");
            var east = model.Find("Survey East");
            var sky = model.Find("Survey Sky");
            var north = model.Find("Survey North");
            if (!origin || !east || !sky || !north) return false;

            Vector3 Axis(Transform point) => frame.InverseTransformVector(point.position - origin.position);
            var x = Axis(east);
            var y = Axis(sky);
            var z = Axis(north);
            if (x.magnitude < .0001f || y.magnitude < .0001f || z.magnitude < .0001f) return false;
            var correction = Quaternion.Inverse(Quaternion.LookRotation(z, y));
            model.localRotation = correction * model.localRotation;
            model.localPosition -= frame.InverseTransformPoint(origin.position);
            float sign = (correction * x).x < 0f ? -1f : 1f;
            frame.localScale = new Vector3(sign / x.magnitude, 1f / y.magnitude, 1f / z.magnitude);

            bool Matches(Transform point, Vector3 axis) =>
                Vector3.Distance(frame.parent.InverseTransformPoint(point.position), axis) < .001f;
            return Matches(east, Vector3.right) && Matches(sky, Vector3.up) && Matches(north, Vector3.forward);
        }
    }
}
