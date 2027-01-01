using UnityEngine;
using Part = First180.Practice.RecoveryPractice.Handle;
using Package = First180.Practice.RecoveryPractice.Signal;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        readonly RecoveryPractice recovery=new RecoveryPractice();
        RecoveryArt worktop;
        Vector3 pickup, restingParcel;
        float recoveryError;
        bool recordedOpening;
        bool HeldRecovery => held && held.StationGrip && held.actionId=="preserve";
        public bool RecoveryPacked => recovery.Packed;
        public bool RecoveryReady => recovery.Complete;
        public bool RecoverySealed => recovery.Sealed;

        internal void BindRecovery(RecoveryArt art)
        {
            worktop=art;
            restingParcel=worktop.Parcel.localPosition;
            RenderRecovery();
        }

        void StartRecovery()
        {
            if (!worktop || !worktop.Valid || room.encounter.SelectedPatient!=0) return;
            if (held.Art) held.Art.gameObject.SetActive(false);
            if (room.Assessment) return;
            Report(!recovery.Wrapped ? "Use the folded clean damp cloth on the left tray. Select it with F or the trigger." :
                !recovery.Sealed ? "Use the orange tab to seal the wrapped package in the waterproof bag." :
                !recovery.Open ? "Lift the case lid by the handle. With a pointer, hold on the handle." :
                !recovery.Packed ? "Lift the sealed bag to the dry bay and leave it above the divider." :
                !recovery.Cooling ? "Seat the blue cooling pouch in its separate compartment." :
                "Close the lid. Keep the case with the patient for EMS.");
        }

        void ReturnParcel(bool technical)
        {
            recoveryError=0;
            recovery.Stop(technical);
            RenderRecovery();
        }

        // Snap along three clearance-tested segments. An assisted move follows the
        // same path. Neither path can drag a bag through the case walls or the divider.
        internal static Vector3 TransferPoint(Vector3 home,Vector3 bay,float travel)
        {
            var high=new Vector3(home.x,.165f,home.z);
            var over=new Vector3(bay.x,.165f,bay.z);
            if (travel<=.2f) return Vector3.Lerp(home,high,travel/.2f);
            if (travel<=.8f) return Vector3.Lerp(high,over,(travel-.2f)/.6f);
            return Vector3.Lerp(over,bay,(travel-.8f)/.2f);
        }

        void RenderRecovery()
        {
            if (!worktop || !worktop.Valid) return;
            worktop.Set(recovery.Wrapped,recovery.Sealed,recovery.Packed,recovery.Cooling,recovery.Lid);
            if (recovery.Carrying)
                worktop.SetParcelOffset(TransferPoint(restingParcel,worktop.Bay.localPosition,recovery.Travel),Quaternion.identity);
            else worktop.ResetParcelOffset();
        }

        internal Transform RecoveryPivot(Part part) =>
            HeldRecovery && worktop && worktop.Valid && part!=Part.None ? Handle(part) : null;

        Transform Handle(Part part) => part switch
        {
            Part.Lid=>worktop.LidGrip,
            Part.Cloth=>worktop.WrapGrip,
            Part.Seal=>worktop.SealGrip,
            Part.Parcel=>worktop.Parcel,
            Part.Bay=>worktop.Bay,
            Part.Coolant=>worktop.CoolantGrip,
            _=>null
        };

        Part ResolveHandle(bool assist, Ray pointer, Vector3 pinch)
        {
            Part nearest=Part.None;
            var eye=Camera.main;
            // The hinge opens away from the operator. A hand pushed through the back
            // of the lid or through a wall is not a valid reach.
            if (eye && worktop.transform.InverseTransformPoint(eye.transform.position).z>.28f)
                return Part.None;
            float best=float.PositiveInfinity;
            for (var id=Part.Lid;id<=Part.Coolant;++id)
            {
                if (id==Part.Cloth && recovery.Wrapped || id==Part.Seal && recovery.Sealed ||
                    id==Part.Parcel && (recovery.Packed || recovery.Carrying) ||
                    id==Part.Coolant && recovery.Cooling || id==Part.Bay && (!recovery.Open || !recovery.Carrying))
                    continue;
                var position=Handle(id).position;
                var origin=assist ? pointer.origin : pinch;
                var vector=position-origin;
                float depth=assist ? Vector3.Dot(vector,pointer.direction) : 0;
                if (assist && (depth<=0 || depth>2.5f)) continue;
                float error=assist ? (vector-depth*pointer.direction).sqrMagnitude : vector.sqrMagnitude;
                float limit=assist ? .042f+depth*.014f : .079f;
                if (id==Part.Parcel || id==Part.Bay) limit+=.032f;
                if (error>limit*limit || error>=best) continue;
                if (vector.magnitude>.024f && Physics.Raycast(origin,vector,out _,vector.magnitude-.021f,
                    Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                if (eye)
                {
                    var sight=position-eye.transform.position;
                    if (sight.magnitude>2.85f || sight.magnitude>.03f &&
                        Physics.Raycast(eye.transform.position,sight,out _,sight.magnitude-.025f,
                            Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)) continue;
                }
                nearest=id;
                best=error;
            }
            return nearest;
        }

        void UseRecovery(in ToolFrame frame)
        {
            SkillInput(frame);
            skill.Display("preserve", "Handling", recovery.Progress, recovery.Progress, .95f);
            if (room.encounter.Has("preserve")) return;
            if (room.encounter.Evaluate("preserve")!=CareDecision.Recorded)
            {
                if (!frame.pressed || !frame.target) { latched=false; recoveryError=0; }
                else if (!latched && (recoveryError+=frame.dt)>.32f)
                {
                    latched=true;
                    Commit("preserve");
                }
                return;
            }
            if (!worktop || !worktop.Valid) return;
            if (held.Art && held.Art.gameObject.activeInHierarchy) held.Art.gameObject.SetActive(false);
            Vector3 pinch=held.Glove ? held.Glove.Pinch.position : frame.tip;
            var part=ResolveHandle(frame.assisted,frame.pointer,pinch);
            var local=worktop.transform.InverseTransformPoint(pinch);
            var hinge=local-worktop.LidPivot.localPosition;
            float angle=Mathf.Atan2(hinge.y,-hinge.z)*Mathf.Rad2Deg;
            if (!frame.assisted && recovery.HoldingLid && (hinge.magnitude>.35f ||
                hinge.magnitude<.04f || Mathf.Abs(hinge.x)>.20f)) angle=float.NaN;
            Vector3 offset=local-pickup;
            Vector3 dry=worktop.Bay.localPosition;
            bool above=Mathf.Abs(local.x-dry.x)<.123f && Mathf.Abs(local.z-dry.z)<.112f && local.y>dry.y-.024f;
            var signal=recovery.Sample(part,frame.pressed,frame.assisted,angle,offset.y,offset.x,above,frame.dt);
            progress=recovery.Progress;
            // Reopening an already visited case cannot farm additional streaks.
            bool completed = signal is Package.Wrapped or Package.Sealed or Package.Packed or Package.Cooling or Package.Finished ||
                signal == Package.Opened && !recordedOpening;
            if (signal == Package.Opened) recordedOpening = true;
            if (completed) skill.Motion("preserve", true);
            else if (signal is Package.NeedCloth or Package.NeedSeal or Package.NeedOpen or Package.Return)
                skill.Motion("preserve", false);
            float travel = completed ? 1f : recovery.Carrying ? recovery.Travel : progress;
            skill.Display("preserve", "Handling", travel, travel, .95f);
            if (signal!=Package.None || recovery.HoldingLid || recovery.Carrying) RenderRecovery();
            switch(signal)
            {
                case Package.HeldLid:
                    Pulse(.12f);
                    break;
                case Package.Opened:
                    EmitRecovery("recovery.open","Case open");
                    break;
                case Package.Closed:
                    EmitRecovery("recovery.close","Lid closed");
                    break;
                case Package.Wrapped:
                    EmitRecovery("recovery.cloth","Covered part wrapped in clean damp cloth");
                    break;
                case Package.Sealed:
                    EmitRecovery("recovery.seal","Bag sealed");
                    break;
                case Package.Cooling:
                    EmitRecovery("recovery.cool","Separate coolant inserted");
                    break;
                case Package.Lifted:
                    pickup=local;
                    Pulse(.18f);
                    Report(frame.assisted ? "Release. Select the dry compartment to set the sealed bag inside." :
                        "Lift the bag clear of the edge. Carry it over the dry bay and release your trigger.");
                    break;
                case Package.Packed:
                    EmitRecovery("recovery.place","Bag in the dry compartment");
                    break;
                case Package.Return:
                    Report("The item is back in place. Regrip and try the motion again.");
                    break;
                case Package.NeedCloth:
                    Miss("Keep a clean damp cloth around the covered part before bagging.");
                    break;
                case Package.NeedSeal:
                    Miss("Seal the bag before moving it. Keep the contents away from direct water or ice.");
                    break;
                case Package.NeedOpen:
                    Report("Open the lid before transferring anything into the case.");
                    break;
                case Package.Finished:
                    EmitRecovery("recovery.close","Sealed case ready for EMS");
                    Commit("preserve");
                    break;
            }
        }

        void EmitRecovery(string id,string detail)
        {
            Pulse(.2f);
            room.EmitLocalCue(id,worktop.transform.position);
            Note(id,detail);
            if (!recovery.Complete && !room.Assessment) StartRecovery();
        }

#if UNITY_EDITOR
        // Rehearsal rays originate 45 cm above real pivots. They take the normal pointer
        // and gesture path and cannot write a result, change eligibility or skip a latch.
        internal void RehearseRecovery()
        {
            if (!worktop || !worktop.Valid) return;
            void Select(Part part)
            {
                for (int i=0;i<75;++i)
                {
                    var ray=new Ray(Handle(part).position+Vector3.up*.45f,Vector3.down);
                    Operate(new ToolFrame(null,true,false,1f/90f,true,pointer:ray));
                }
                Operate(new ToolFrame(null,false,false,1f/90f,true));
            }
            Select(Part.Cloth);
            Select(Part.Seal);
            Select(Part.Lid);
            Select(Part.Parcel);
            Select(Part.Bay);
            Select(Part.Coolant);
            Select(Part.Lid);
        }
#endif
    }
}
