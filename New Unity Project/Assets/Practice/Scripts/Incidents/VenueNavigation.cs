using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    /// <summary>Projects actual active room colliders into the shared walking map.</summary>
    internal sealed class VenueNavigation
    {
        readonly WalkSurface surface = new WalkSurface();
        internal WalkSurface Surface => surface;
        readonly List<GroundPoint> path = new List<GroundPoint>(32);

        internal VenueNavigation(PracticeRoom room)
        {
            foreach (var root in room.gameObject.scene.GetRootGameObjects())
            {
                if (!root.activeInHierarchy) continue;
                foreach (var shape in root.GetComponentsInChildren<Collider>()) Consider(shape);
            }
        }

        void Consider(Collider shape)
        {
            if (!shape.enabled || shape.isTrigger || shape is CharacterController) return;
            var box = shape.bounds;
            if (box.max.y < .25f || box.min.y > 1.90f) return;
            if (shape.GetComponentInParent<PracticePatient>() || shape.GetComponentInParent<CrowdBystander>() ||
                shape.GetComponentInParent<TreatmentTool>() || shape.GetComponentInParent<PracticePlayer>() ||
                shape.GetComponentInParent<SpatialPanel>() || shape.GetComponentInParent<RookInstructor>()) return;
            if (shape is BoxCollider cube)
            {
                Vector3 a = cube.transform.TransformVector(Vector3.right * (cube.size.x * .5f));
                Vector3 b = cube.transform.TransformVector(Vector3.forward * (cube.size.z * .5f));
                if (Mathf.Abs(a.y) < .001f && Mathf.Abs(b.y) < .001f && a.sqrMagnitude > .000001f)
                {
                    Vector3 side = a.normalized;
                    surface.AddObstacle(box.center.x, box.center.z, a.magnitude, b.magnitude, side.x, side.z);
                    return;
                }
            }
            surface.AddObstacle(box.center.x, box.center.z, box.extents.x, box.extents.z);
        }

        static GroundPoint Point(Vector3 vector) => new GroundPoint(vector.x, vector.z);
        internal bool Standing(Vector3 vector) => surface.Clear(Point(vector));
        internal bool Straight(Vector3 a, Vector3 b) => surface.Line(Point(a), Point(b));

        internal bool Route(Vector3 from, Vector3 to, List<Vector3> results)
        {
            results.Clear();
            if (!surface.Route(Point(from), Point(to), path)) return false;
            foreach (var item in path) results.Add(new Vector3(item.x, from.y, item.z));
            return true;
        }

        internal bool TryApproach(Vector3 from, Vector3 center, Vector3 preferred, float radius, List<Vector3> results)
        {
            if (preferred.sqrMagnitude <= .0001f) preferred = (from - center);
            preferred.y = 0f;
            if (preferred.sqrMagnitude <= .0001f) preferred = Vector3.right;
            preferred.Normalize();
            for (int turn = 0; turn < 12; ++turn)
            {
                float angle = ((turn + 1) / 2) * (turn % 2 == 0 ? 30f : -30f);
                Vector3 to = center + Quaternion.AngleAxis(angle, Vector3.up) * preferred * radius;
                to.y = from.y;
                if (Standing(to) && Route(from, to, results)) return true;
            }
            results.Clear();
            return false;
        }
    }
}
