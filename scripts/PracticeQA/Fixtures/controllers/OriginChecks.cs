using System;
using UnityEngine;
using UnityEngine.XR;
using First180.Practice;
using Mode=UnityEngine.XR.TrackingOriginModeFlags;

static partial class GripChecks
{
    static void Origins()
    {
        foreach(var mode in new[]{Mode.Device,Mode.Floor})
        foreach(float height in new[]{1.2f,1.35f,1.50f,1.65f,1.8f})
        foreach(bool requestOk in new[]{false,true})
        foreach(int side in new[]{0,1})
        {
            var root=new HeadTracking();
            var hands=new ControllerHands();
            var cc=new CharacterController();
            var hand=new Transform();
            var desktop=new Vector3(0,1.65f,0);
            var head=new Transform{localPosition=desktop};
            var providers=SubsystemManager.providers;
            providers.Clear();
            var device=InputDevices.head=new();
            bool Tick(out bool change)=>root.Follow(head,cc,height,out change);
            Require(!Tick(out _) && !root.Calibrated,"No tracking provider");
            var ignored=new XRInputSubsystem{running=false};
            var first=new XRInputSubsystem{accepts=requestOk};
            providers.Add(ignored); providers.Add(first);
            device.position=new(1f,mode==Mode.Device?0f:1.48f,-.81f);
            Require(!Tick(out var changed) && !changed && !root.Calibrated,"Returned an unknown origin");
            Require(first.calls==1 && ignored.calls==0 && root.RequestedFloor==requestOk,"Wrong provider request");
            first.actual=Mode.Unbounded;
            Require(!Tick(out _) && head.localPosition==desktop,"Unknown world anchor");
            first.actual=mode;
            device.tracked=false;
            Require(!Tick(out _) && !root.Calibrated,"No valid pose");
            device.tracked=true;
            foreach (var partial in new[]{InputTrackingState.None,InputTrackingState.Position,InputTrackingState.Rotation})
            {
                device.flags=partial;
                Require(!Tick(out _) && head.localPosition==desktop,"Partial head pose applied");
                Require(!hands.Track(side,device,hand,false,false),"Partial grip accepted");
            }
            device.flags=InputTrackingState.Position | InputTrackingState.Rotation | InputTrackingState.Velocity;
            Require(Tick(out changed) && !changed && root.Calibrated,"Origin failed to start");
            float offset=mode==Mode.Floor?0f:height;
            Require(head.localPosition==new Vector3(0,device.position.y+offset,0),"Height counted twice");
            var d=new InputDevice{position=new(.75f,.02f,-.19f)};
            Require(hands.Track(side,d,hand,false,false,root.Offset) && hand.localPosition==d.position+root.Offset,
                "Mismatched grip origin");
            for(int i=0;i<144;i++)
            {
                var actual=new Vector3(1f+i*.001f,device.position.y,-.81f+i*.002f);
                device.position=actual;
                Require(Tick(out changed) && !changed && head.localPosition==actual+root.Offset,
                    "Tracking drift or repeated reset");
            }
            Require(first.calls==1 && first.Watching,"Repeated floor request");
            var stable=head.localPosition;
            bool Close(Vector3 p, Vector3 q) => Math.Abs(p.x-q.x)<1e-5 && Math.Abs(p.z-q.z)<1e-5;
            first.Recenter();
            device.position=new(.30f,1.2f,.30f);
            Require(Tick(out changed) && changed && Close(stable,head.localPosition),"Recenter jumped");
            var live=head.localPosition;
            device.position=new(float.NaN,0f,0f);
            Require(!Tick(out _) && head.localPosition==live,"Nonfinite tracking");
            device.position=new(0,1,0);
            device.rotation=new(0,0,0,0);
            Require(!Tick(out _) && head.localPosition==live,"Degenerate headset");
            device.rotation=Quaternion.identity;
            first.running=false;
            var replacement=new XRInputSubsystem();
            providers.Add(replacement);
            Require(!Tick(out _) && !first.Watching && replacement.Watching,"Provider leak");
            replacement.actual=mode;
            Require(Tick(out changed) && changed && Close(stable,head.localPosition),"Delayed provider restart");
            replacement.actual=mode==Mode.Device ? Mode.Floor : Mode.Device;
            Require(Tick(out changed) && changed && Close(stable,head.localPosition),"Replaced origin");
            cc.height=1.08f;cc.center=new(.2f,.54f,-.31f);
            root.Restore(head,cc);
            Require(!root.Calibrated && !replacement.Watching && head.localPosition==desktop &&
                head.localRotation==Quaternion.identity && cc.height==1.8f && cc.center==new Vector3(0,.9f,0),
                "Desktop shape and camera must be restored on exit");
            root.Restore(null,null);
            d.rotation=new(0,0,float.NaN,1);
            Require(!hands.Track(side,d,hand,true,true,root.Offset),"Invalid grip quaternion");
        }
    }
}
