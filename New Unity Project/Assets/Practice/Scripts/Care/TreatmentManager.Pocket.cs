using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        readonly PocketMechanism zip = new PocketMechanism();
        PersonalPouch pouch;
        TreatmentTool device;
        float lastZip;
        public bool HasPersonalDevice => pouch && pouch.Valid && device;
        public bool PocketOpen => zip.Ready;
        public bool IsPulling(int side) => zip.Hand==side;
        public Transform ZipTarget => pouch ? pouch.ZipGrip : null;
        public TreatmentTool PersonalTrainer => device;

        internal void BindPouch(PersonalPouch mount,TreatmentTool trainer)
        {
            BindTargets();
            pouch=mount;
            device=trainer;
            device.SetAccessible(false);
            device.Art.SetHeld(true);
            pouch.SetOpen(0);
        }

        internal bool PocketAllowed => HasPersonalDevice && room && room.encounter!=null &&
            zip.Access(room.EmergencyActive && !room.Suspended && !room.encounter.Has("epinephrine"),
                room.encounter.Has("safety"),room.encounter.SelectedPatient,!held);

        internal void AdvancePouch(float dt)
        {
            if (!HasPersonalDevice) return;
            bool canUse=PocketAllowed;
            if (!canUse) zip.Interrupt();
            if (room.Suspended) return;
            bool opened=zip.Tick(dt);
            if (zip.Open!=lastZip)
            {
                lastZip=zip.Open;
                pouch.SetOpen(lastZip);
            }
            if (!device.Held && device.Accessible!=(canUse && zip.Ready))
                device.SetAccessible(canUse && zip.Ready);
            if (!opened) return;
            room.EmitLocalCue("pocket.open",pouch.DeviceSocket.position);
            Note("personal_device","Owner's device made accessible");
            if (!room.Assessment) Report(Assisted ?
                "The customer confirms it is theirs. Aim at the device and use E or grip to take it." :
                "The customer confirms it is theirs. Grasp the barrel and draw it free of the pouch.");
        }

        internal void StopPouch(int index = -1)
        {
            if (index<0 || index==zip.Hand) zip.Interrupt();
        }

        bool PocketReach(Vector3 position,Vector3 user)
        {
            var toward=user-position;
            float length=toward.magnitude;
            if (length>2.10f || length<.03f || Vector3.Dot(toward,pouch.transform.forward)>.04f) return false;
            if (!Physics.Raycast(user,-toward,out var hit,length-.016f,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore)) return true;
            var owner=hit.collider.GetComponentInParent<PracticePatient>();
            return owner && owner.patientId==0;
        }

        internal bool CanTakePersonal(TreatmentTool item)
        {
            if (!item.PersonalDevice) return true;
            var head=Camera.main;
            return zip.Ready && item==device && PocketAllowed && head &&
                PocketReach(pouch.DeviceSocket.position,head.transform.position);
        }

        // A pointer never opens an unrelated pocket. Check the owner's real bag and
        // eye line even when a body collider is slightly in front of the belt.
        public bool PointPocket(Ray pointer, bool select, Transform user, out string label)
        {
            label="";
            if (!PocketAllowed || !user || !Assisted) return false;
            var target=zip.Ready ? pouch.DeviceSocket.position : pouch.ZipStart.position;
            var toward=target-pointer.origin;
            float along=Vector3.Dot(toward,pointer.direction);
            var eye=Camera.main;
            float radius=zip.Ready ? .092f : .116f;
            if (!eye || along<.035f || along>2.1f || (toward-pointer.direction*along).sqrMagnitude>radius*radius ||
                !PocketReach(target,eye.transform.position) || !PocketReach(target,pointer.origin)) return false;

            label=zip.Ready ? "E  Pick up personal device" : "E  Open pouch";
            if (!select) return true;
            if (zip.Ready) Grab(device,user);
            else if (zip.Assisted(PocketAllowed)) room.EmitLocalCue("pocket.zip",target);
            return true;
        }

        public bool HandPocket(int index,Transform hand,bool grip,bool down,Transform pointer=null)
        {
            if (!hand || !PocketAllowed) { StopPouch(index); return false; }
            if (Assisted)
            {
                if (!pointer) pointer=hand;
                return down && PointPocket(new Ray(pointer.position,pointer.forward),true,hand,out _);
            }

            if (!down && zip.Hand!=index) return false;
            var glove=hand.GetComponentInChildren<ResponderHand>(true);
            var pinch=glove && glove.Valid ? glove.Pinch.position : hand.position+hand.forward*.08f;
            var eye=Camera.main;
            Vector3 handle=zip.Ready ? pouch.DeviceSocket.position : pouch.ZipGrip.position;
            if (!eye || !PocketReach(handle,eye.transform.position)) { StopPouch(index); return false; }
            if (zip.Ready)
            {
                if (!down || Vector3.Distance(pinch,handle)>.105f) return false;
                Grab(device,hand);
                return held==device;
            }
            var start=pouch.ZipStart.position;
            var axis=pouch.ZipEnd.position-start;
            float length2=axis.sqrMagnitude;
            if (length2<.0001f) return false;
            float along=Vector3.Dot(pinch-start,axis)/length2;
            if (zip.Hand==index)
            {
                float error=Vector3.Distance(pinch,start+axis*along);
                bool used=zip.Draw(index,grip,along,error);
                if (used && zip.Phase==PocketMechanism.State.Folding)
                {
                    controller=index;
                    Pulse(.18f,.032f);
                    controller=-1;
                }
                return used;
            }
            if (!down || !zip.Take(index,PocketAllowed,Vector3.Distance(pinch,handle),along)) return false;
            room.EmitLocalCue("pocket.zip",handle);
            return true;
        }
    }
}
