using First180.Practice;
using UnityEngine;
using UnityEngine.XR;
using UnityEngine.InputSystem.XR;

namespace UnityEngine.InputSystem.XR
{
    public sealed class XRController
    {
        public static XRController leftHand,rightHand;
        public bool added=true, enabled=true, alias;
        public int lookups;
        public PoseControl pose=new();
        public object TryGetChildControl(string name)
        {
            lookups++;
            return name==(alias?"aimPose":"pointer") ? pose : null;
        }
    }
    public sealed class PoseControl
    {
        public bool isTracked=true;
        public InputTrackingState trackingState=InputTrackingState.Position|InputTrackingState.Rotation;
        public Vector3 position;
        public Quaternion rotation;
        public PoseControl ReadValue()=>this;
    }
}

static partial class GripChecks
{
    static void Aiming()
    {
        foreach (int side in new[]{0,1})
        foreach (float y in new[]{0f,1.2f,1.7f})
        foreach (bool alias in new[]{false,true})
        {
            var offset=new Vector3(-.41f,y,.46f);
            var gripPosition=new Vector3(side==0?-.25f:.25f,.15f,.40f);
            var grip=new Transform{localPosition=gripPosition+offset,parent=new()};
            var aim=new ControllerAim();
            Transform Poll(bool busy=false)=>aim.Resolve(side,grip,offset,busy);
            void Attach(XRController d)
            {
                if (side==0) XRController.leftHand=d;
                else XRController.rightHand=d;
            }
            XRController.leftHand=XRController.rightHand=null;
            Require(Poll()==grip,"Missing provider");
            var source=new XRController{alias=alias};
            Attach(source);
            var pose=source.pose;
            pose.position=gripPosition+new Vector3(.03f,.04f,.05f);
            pose.rotation=new Quaternion(.6f,0,0,.8f);
            Require(Poll(true)==grip,"Unexpected switch during press");
            var pointer=Poll();
            Require(pointer!=null && pointer!=grip && pointer.localPosition==pose.position+offset &&
                pointer.localRotation==pose.rotation && pointer.parent==grip.parent,"Independent pose missing");
            for (int k=0;k<480;k++)
            {
                pose.position=gripPosition+new Vector3(.03f,.045f,.02f+.0002f*k);
                Require(Poll(true)==pointer && pointer.localPosition==pose.position+offset &&
                    grip.localPosition==gripPosition+offset && grip.localRotation==Quaternion.identity,"Aim corrupted grip");
            }
            Require(source.lookups==(alias?2:1),"Control lookup in steady state");
            void Lose()
            {
                Require(!Poll(true),"Invalid pose redirected a press");
                Require(Poll()==grip,"Failed to fall back at rest");
            }
            source.enabled=false; Lose();source.enabled=true; Require(Poll()==pointer,"Enable");
            source.added=false; Lose();source.added=true; Require(Poll()==pointer,"Disconnect");
            pose.isTracked=false; Lose();pose.isTracked=true; Require(Poll()==pointer,"Track loss");
            pose.trackingState=InputTrackingState.Rotation; Lose();
            pose.trackingState|=InputTrackingState.Position; Require(Poll()==pointer,"Lost position");
            pose.position=gripPosition+new Vector3(.36f,0,0); Lose();
            pose.position=gripPosition; Require(Poll()==pointer,"Mismatched origin");
            pose.rotation=new Quaternion(0,0,0,0);Lose();
            pose.rotation=Quaternion.identity;Require(Poll()==pointer,"Bad rotation");
            Attach(new XRController{pose=pose});
            Require(!Poll(true),"Changed device mid-press");
            aim.Reset();
            Require(Poll()==pointer,"Reusable pointer");
            Attach(null);
            Require(Poll()==grip,"Removed device");
        }
        var legacy=new InputDevice{hasMask=false,flags=InputTrackingState.None};
        Require(HeadTracking.ReadPose(legacy,out _,out _),"Legacy pose without mask unavailable");
    }
}
