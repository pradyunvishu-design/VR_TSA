using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        public RecoveryArt RecoveryStation => worktop;
        public TreatmentTool RecoveryHandle { get; private set; }

        internal void PrepareWorkshop(PracticeRoom scene)
        {
            room = scene;
            BindTargets();
            // Keep the stock scene intact. Only the delivered work surface
            // can operate a package. Shelf actors must not strand the player.
            foreach (var item in FindObjectsByType<TreatmentTool>())
                if (item && item.actionId=="preserve" && !item.StationGrip &&
                    item.gameObject.scene==scene.gameObject.scene)
                    item.gameObject.SetActive(false);
            if (scene.TryGetComponent<WorldSignAtlas>(out var signs) && signs.signs!=null)
            {
                foreach (var label in signs.signs)
                    if (label && label.name=="Equipment label" &&
                        label.text.IndexOf("recovery",System.StringComparison.OrdinalIgnoreCase)>=0)
                        label.gameObject.SetActive(false);
            }
            // The old container followed the lead through ordinary work, exposing
            // their identity before onset. Keep its target for older editor exercises.
            foreach (var t in sites)
            {
                if (!t || !t.Accepts("preserve")) continue;
                var old = t.transform.Find("Recovery container visual");
                if (old) old.gameObject.SetActive(false);
                if (t.TryGetComponent<Collider>(out var shape)) shape.enabled=false;
            }
        }

        internal void DeliverRecovery()
        {
            if (!room || room.scenarioId!=3 || !room.encounter.RecoveryRequired || worktop) return;
            if (InstallRecovery()) return;
            room.encounter.RecoveryBlocked(room.elapsed);
            Debug.LogWarning("PULSE recovery station unavailable. The worker can still be handed over.",room);
        }

        bool InstallRecovery()
        {
            var routine=room.Routine;
            if (!routine || !room.patients[0] || routine.Walkable==null) return false;
            var lead=room.patients[0].transform;
            var body=room.CastStage ? room.CastStage.ActorFor(lead) : null;
            var side=body ? -Vector3.Cross(Vector3.up,body.Facing) : lead.right;
            var patient=new GroundPoint(lead.position.x,lead.position.z);
            var viewer=Camera.main;
            Vector3 Floor(GroundPoint p) => new Vector3(p.x,0,p.z);
            Quaternion Facing(RecoveryBerth b) => Quaternion.LookRotation(new Vector3(-b.sideZ,0,b.sideX),Vector3.up);
            bool NearPerson(Transform person, RecoveryBerth b)
            {
                if (!person) return false;
                var p=person.position;
                var from=new GroundPoint(p.x,p.z);
                return from.SquaredDistance(b.centre)<.81f || from.SquaredDistance(b.front)<.46f;
            }

            bool Free(RecoveryBerth b)
            {
                if (viewer && new GroundPoint(viewer.transform.position.x,viewer.transform.position.z)
                    .SquaredDistance(b.centre)<.70f) return false;
                foreach (var other in room.patients)
                    if (other && other.patientId!=0 && NearPerson(other.transform,b)) return false;
                for (int i=0;i<routine.WitnessCount;i++)
                    if (NearPerson(routine.GetWitnessTransform(i),b)) return false;
                return !Physics.CheckBox(Floor(b.centre)+Vector3.up*.68f,
                    new Vector3(.46f,.60f,.27f),Facing(b),Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            }

            Physics.SyncTransforms();
            if (!RecoveryBerth.TryFit(routine.Walkable,patient,side.x,side.z,Free,out var where)) return false;
            var stand = new GameObject("Workshop | covered recovery kit").transform;
            stand.SetPositionAndRotation(Floor(where.centre),Facing(where));
            stand.SetParent(room.transform,true);
            var socket=FieldStand.Mount(stand);
            var art=socket ? RecoveryArt.Create(socket) : null;
            if (!art || !art.Valid)
            {
                stand.gameObject.SetActive(false);
                Destroy(stand.gameObject);
                return false;
            }
            BindRecovery(art);
            var baseShape=stand.gameObject.AddComponent<BoxCollider>();
            baseShape.size=new Vector3(.814f,.883f,.416f);
            baseShape.center=Vector3.up*.447f;
            var touch=new GameObject("Recovery kit");
            touch.transform.SetParent(stand,false);
            touch.transform.localPosition=Vector3.up*(RecoveryBerth.Deck+.084f);
            var pick=touch.AddComponent<BoxCollider>();
            pick.isTrigger=true;
            pick.size=new Vector3(.793f,.169f,.386f);
            RecoveryHandle=touch.AddComponent<TreatmentTool>();
            RecoveryHandle.StationGrip=true;
            RecoveryHandle.actionId="preserve";
            routine.ReserveRecovery(where,stand);
            Physics.SyncTransforms();
            room.EmitLocalCue("recovery.table",stand.position+Vector3.up*.895f);
            room.encounter.Note("recovered_package",room.elapsed,"Covered package and case delivered beside the worker",
                ActionKind.Observation);
            return true;
        }
    }
}
