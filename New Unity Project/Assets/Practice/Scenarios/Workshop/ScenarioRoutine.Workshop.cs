using UnityEngine;

namespace First180.Practice
{
    public sealed partial class ScenarioRoutine
    {
        Transform hookBoard, drillGuard, bayNumber, isolationNotice, cellStatus, gauge;
        bool checkEast, atDoors;

        void BindWorkshop()
        {
            checkEast = (room.Visit.crowdSeed & 1) != 0;
            Transform finishes = null;
            foreach (var root in room.gameObject.scene.GetRootGameObjects())
                if (root.name == "Location art") finishes = root.transform.Find("Venue finishes");
            if (!finishes || !finishes.gameObject.activeInHierarchy || finishes.childCount == 0) return;
            var model = finishes.GetChild(0);

            // The FBX batches have a common survey origin. A child at the gauge wrist
            // follows the actual moving probe, including when the scene is paused.
            Transform Aim(string batch, string label, Vector3 at)
            {
                var part = model.Find(batch);
                if (!part) return null;
                var point = new GameObject(label).transform;
                point.SetParent(part, false);
                point.position = at;
                return point;
            }

            hookBoard = Aim("Bench and tool issue", "Tool rack", new Vector3(-3.173f, 1.91f, 5.193f));
            drillGuard = Aim("North drilling cell", "D04 guard", new Vector3(2.159f, 1.46f, 4.026f));
            bayNumber = Aim("Fabrication loading doors", "Bay number", new Vector3(3.771f, 2.195f, 8.569f));
            isolationNotice = Aim("Fabrication loading doors", "Isolation notice", new Vector3(-4.494f, 2.189f, 8.607f));
            cellStatus = Aim("Inspection lab", "Cell status", new Vector3(9.561f, 1.551f, 1.979f));
            gauge = Aim("Robot probe", "Gauge wrist", new Vector3(11.468f, 1.816f, -.846f));
        }

        partial void InspectWorkshop(Witness w, float dt)
        {
            if (forCare || !w.face || w.face.IsTalking || w.face.Activity != VenueActivity.Idle) return;
            bool technician = w.slot == 3;
            Transform target;
            if (technician)
            {
                // Walk one side of the inspection on each circuit without touching
                // the shared random sequence or the time spent at either end.
                if (atDoors != w.turn)
                {
                    atDoors = w.turn;
                    if (atDoors) checkEast = !checkEast;
                }
                target = atDoors ? (checkEast ? bayNumber : isolationNotice) : (checkEast ? drillGuard : hookBoard);
            }
            else
            {
                // At the north end, glance at the cell display before following
                // the gauge through the clear centre pane from either direction.
                target = w.turn && w.remaining > .88f ? cellStatus : gauge;
            }

            Vector3 here = w.walker.Position;
            if (!target || w.remaining <= (technician ? .50f : .35f))
            {
                w.walker.Face((w.turn ? w.first : w.second) - here, dt);
                return;
            }
            w.walker.Face(target.position - here, dt);
            if (viewer && (viewer.position - here).sqrMagnitude < 6f) return;
            // Renew a short glance only during a genuine stop. The next step,
            // a conversation or an incident always has priority.
            w.face.LookAt(target, .10f);
        }
    }
}
