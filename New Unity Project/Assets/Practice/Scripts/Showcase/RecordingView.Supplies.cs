using UnityEngine;

namespace First180.Practice
{
    internal sealed partial class RecordingView
    {
        TreatmentTool stock;

        bool FramePouch(bool take)
        {
            var zip=care.ZipTarget;
            var trainer=care.PersonalTrainer;
            if (!zip || !trainer || take && (!care.PocketOpen || !trainer.Accessible)) return false;
            // The pull and socket sit on a moving garment. Reacquire once at
            // pickup. Keep the eye fixed while the slider travels.
            var target=take ? trainer.transform.position : zip.position;
            // The pull rotates with the opening flap. Never derive a second
            // camera position from that moving axis when the device is exposed.
            if (take && Shot!="pouch") return false;
            var eye=take ? lens.transform.position : zip.position-zip.forward*.74f+Vector3.up*.36f;
            return Position("pouch",eye,target,47) && care.PointPocket(Aim,false,lens.transform,out _);
        }

        bool AtTable(TakeCue cue)
        {
            var tray=care.RecoveryStation;
            if (!tray || !tray.Valid) return false;
            var top=tray.transform;
            var eye=top.TransformPoint(new Vector3(-.187f,.645f,-.68f));
            var focusPoint=top.TransformPoint(new Vector3(-.187f,.075f,0));
            if (!Position("worktop",eye,focusPoint,54)) return false;
            if (cue.action!=TakeAction.ContactFrame) return true;
            return cue.gesture.Target(care,null,out var point) && AimAt(eye,point);
        }

        bool FindStock(string item)
        {
            if (stock && stock.actionId==item && OnShelf(stock)) return true;
            stock=null;
            if (item=="preserve")
            {
                var tool=care.RecoveryHandle;
                if (!tool || !care.AvailableTool(tool) || !AtTable(default) ||
                    !AimAt(lens.transform.position,tool.transform.position) || !PointsAt(tool)) return false;
                stock=tool;
                return true;
            }
            // Search once per pickup, never once per rendered frame of care.
            // Prefer the closest accessible item the desktop pointer can reach.
            Vector3 from=person.position;
            float best=float.PositiveInfinity;
            foreach (var tool in Object.FindObjectsByType<TreatmentTool>())
            {
                if (!tool || tool.actionId!=item || tool.PersonalDevice || tool.StationGrip) continue;
                float distance=(tool.transform.position-from).sqrMagnitude;
                if (distance>=best || !OnShelf(tool)) continue;
                stock=tool;
                best=distance;
            }
            return stock && OnShelf(stock);
        }

        bool OnShelf(TreatmentTool tool)
        {
            if (!care.AvailableTool(tool) || tool.StationGrip) return false;
            var root=tool.transform;
            var eye=root.position-root.forward*.89f+Vector3.up*.54f;
            return Position("supplies",eye,root.position,48) && PointsAt(tool);
        }

        bool PointsAt(TreatmentTool tool)
        {
            return Physics.Raycast(Aim,out var hit,3f,~0,QueryTriggerInteraction.Collide) &&
                hit.distance<3f && hit.collider.GetComponentInParent<TreatmentTool>()==tool;
        }

        public bool PickUp(string item)
        {
            if (!lens || !care || care.held || VRInteractionManager.Active || lens.stereoEnabled) return false;
            if (item=="epinephrine")
                return care.PointPocket(Aim,true,lens.transform,out _) && care.held==care.PersonalTrainer;
            if (item is "backblows" or "thrusts")
                return care.TakeHandAction(item=="backblows"?0:3,lens.transform);
            if (!stock || item!=stock.actionId || !care.AvailableTool(stock) || !PointsAt(stock)) return false;
            care.Grab(stock,lens.transform);
            var picked=care.held==stock;
            stock=null;
            return picked;
        }
    }
}
