// System.Numerics transforms and the measured FBX marks exercise the production
// WristMount and WristUnit. No XR runtime or headset is required for this test.
using System;
using UnityEngine;

namespace First180.Practice
{
    public sealed class ResponderHand : MonoBehaviour
    {
        public Transform Palm { get; }
        public bool Valid=true;
        internal ResponderHand()
        {
            var frame=PersonalModel.Child(transform,"Hand frame",Vector3.forward*.052f);
            Palm=PersonalModel.Child(frame,"Palm heel",Vector3.zero);
        }
    }

    internal sealed class PersonalModel
    {
        public static int reads,children;
        public static bool present=true;
        public static bool Load(string name,out PersonalModel value)
        {
            reads++;
            value=present?new PersonalModel():null;
            return present && name=="Wrist";
        }
        public bool Includes(string s)=>s=="Body" || s=="Key";
        public bool Marked(string s)=>s=="Screen" || s=="Control";
        public Vector3 Point(string name)=>name=="Screen"?new(-.00425f,.03872f,-.0925f):new(.026f,.03998f,-.0925f);
        public static Transform Child(Transform parent,string label,Vector3 p)
        {
            children++;
            var child=new Transform {label=label, parent=parent,localPosition=p};
            parent.parts.Add(child);
            return child;
        }
        public void Attach(string name,Transform parent,Vector3 p)=>Child(parent,name,p);
    }

    static class WristChecks
    {
        static int assertions,attempts;
        static void Expect(bool test,string failure)
        {
            assertions++;
            if(!test)throw new Exception(failure);
        }
        static void Near(float value,float reference,string note) =>
            Expect(float.IsFinite(value) && Math.Abs(value-reference)<.00002f,note);
        static Quaternion Roll(float deg)=>Quaternion.AngleAxis(deg,Vector3.forward);

        sealed class Setup
        {
            internal readonly WristMount mount=new();
            internal readonly Transform eye=new();
            internal readonly ResponderHand hand=new();
            internal readonly float dt;
            readonly bool left;

            internal Setup(bool left,int hz,float height=1.54f)
            {
                dt=1f/hz;
                this.left=left;
                eye.position=new Vector3(-2.2f,height,-.2f);
                Expect(mount.Bind(hand,left),"Mount failed");
                Expect(!mount.Reading && !mount.Frame.gameObject.activeInHierarchy,"Unexpected visible readout");
                CheckPlane();
            }

            internal void CheckPlane()
            {
                var unit=mount.Unit;
                var plane=unit.Screen;
                var physical=hand.Palm.parent.InverseTransformPoint(plane.position);
                Near(physical.x,left?-.00595f:.00595f,"Lens mirror");
                Near(physical.y,.03872f,"Screen height");
                Near(physical.z,-.0925f,"Cuff distance");
                Near(Vector3.Distance(plane.position,mount.Frame.position),0,"Readout left glass");
                Near(Vector3.Dot(plane.forward,mount.Frame.forward),1,"Frame normal");
                Near(Vector3.Dot(plane.forward,-hand.Palm.parent.up),1,"Surface must expose -Z");
                var control=plane.InverseTransformPoint(unit.Control.position);
                Near(control.x,left?.03025f:-.03025f,"Thumb key placement");
                Near(control.y,0,"Key drift");
                Near(control.z,-.00126f,"Key height");
                float x=mount.Width*WristMount.Scale, y=mount.Height*WristMount.Scale;
                float padX=WristUnit.ScreenSize.x-(mount.Portrait?y:x);
                float padY=WristUnit.ScreenSize.y-(mount.Portrait?x:y);
                Near(padX,.002f,"Horizontal glass margin");
                Near(padY,.002f,"Vertical glass margin");
            }

            // Only the fixture moves the simulated controller. The helper
            // must leave its position, orientation and contact anchors alone.
            internal void Place(Vector3 relative,float roll=0,float surface=0,float gaze=0)
            {
                var look=Quaternion.LookRotation(relative,Vector3.up);
                eye.rotation=look*Quaternion.AngleAxis(gaze,Vector3.up);
                var desired=look*Quaternion.AngleAxis(surface,Vector3.up)*Roll(roll);
                var screen=mount.Unit.Screen;
                hand.transform.rotation=desired*Quaternion.Inverse(screen.rotation)*hand.transform.rotation;
                hand.transform.position+=eye.position+relative-screen.position;
            }

            internal bool Sample(bool available=true)
            {
                var at=hand.transform.position;
                var up=hand.transform.up;
                var palm=hand.Palm.position;
                var result=mount.Sample(eye,available,dt);
                Expect(at==hand.transform.position && up==hand.transform.up && palm==hand.Palm.position,"Controller was moved");
                Expect(result==mount.Reading && result==mount.Frame.gameObject.activeInHierarchy,"Visibility disagreement");
                attempts++;
                return result;
            }

            internal void Wait(bool shouldRead)
            {
                bool result=false;
                for(float t=0;t<.35f;t+=dt)result=Sample();
                Expect(result==shouldRead,"Wrong settled glance state");
            }

            internal void Hide()
            {
                if (mount.Reading)
                {
                    mount.Unit.SetControl(1f);
                    Near(mount.Unit.Screen.InverseTransformPoint(mount.Unit.Control.position).z,.00016f,"Key travel");
                }
                Expect(!Sample(false),"Busy wearer retained shortcut");
                CheckPlane();
            }
        }

        static void Reversal()
        {
            var a=new WristMount();
            var l=new ResponderHand();
            var r=new ResponderHand();
            Expect(!a.Bind(null,true),"Missing glove accepted");
            PersonalModel.present=false;
            Expect(!a.Bind(l,true) && a.Unit==null,"Missing art accepted");
            int misses=PersonalModel.reads;
            for (int i=0;i<100;i++) Expect(!a.Bind(l,true),"Unavailable wrist was retried");
            Expect(PersonalModel.reads==misses,"Repeated failed asset lookup");
            a.Release();
            PersonalModel.present=true;
            int reads=PersonalModel.reads;
            Expect(a.Bind(l,true),"Left mount failed");
            var left=a.Unit;
            var frame=a.Frame;
            Expect(a.Bind(r,false) && !left.gameObject.activeInHierarchy,"Left housing stayed visible");
            var right=a.Unit;
            int total=PersonalModel.children;
            for(int i=0;i<1000;i++)
            {
                Expect(a.Bind(l,true) && a.Unit==left && a.Frame==frame,"Lost left frame");
                Expect(!right.gameObject.activeInHierarchy && left.gameObject.activeInHierarchy,"Two active cases");
                Expect(a.Bind(r,false) && a.Unit==right,"Lost right frame");
                Expect(right.gameObject.activeInHierarchy && !left.gameObject.activeInHierarchy,"Two active cases");
            }
            Expect(PersonalModel.reads==reads+2 && PersonalModel.children==total,"Asset or child churn");
            r.Valid=false;
            Expect(!a.Bind(r,false) && !right.gameObject.activeInHierarchy,"Invalid glove remained active");
            a.Release();
            a.Release();
            Expect(a.Unit==null && a.Frame==null && !a.Reading,"Release not idempotent");
        }

        static void Thresholds(bool left,int hz)
        {
            var s=new Setup(left,hz);
            Vector3 delta=new(left?-.08f:.08f,-.21f,.36f);
            s.Place(delta);
            int n=1;
            while(!s.Sample() && n<hz)n++;
            Expect(s.mount.Reading && n*s.dt>=.18f && n*s.dt<.18f+s.dt*1.01f,"Activation outside dwell");
            s.Place(delta,0,46,33);
            Expect(s.Sample(),"Hysteresis lost");
            s.Place(delta,0,53,0);
            Expect(!s.Sample(),"Palm turnover failed");
            s.Place(delta,0,40);
            s.Wait(false);
            s.Place(delta,0,0,29);
            s.Wait(false);
            foreach(float d in new[]{.15f,.235f,.24f+.001f,.46f,.649f,.66f,.8f})
            {
                s.Hide();
                s.Place(Vector3.forward*d);
                s.Wait(d>.24f && d<.65f);
            }
            foreach(float h in new[]{-.48f,-.43f,-.37f,-.08f,.07f,.12f})
            {
                s.Hide();
                s.Place(new Vector3(0,h,.33f));
                s.Wait(h>=-.44f && h<=.10f);
            }
            s.Place(delta);
            s.Wait(true);
            s.hand.gameObject.SetActive(false);
            Expect(!s.Sample(),"Tracking loss did not close the screen");
            s.hand.gameObject.SetActive(true);
            s.Wait(true);
            Expect(!s.mount.Sample(null,true,s.dt),"Missing eye allowed");
            foreach(float dt in new[]{0f,-1f,.26f,float.NaN,float.PositiveInfinity})
                Expect(!s.mount.Sample(s.eye,true,dt),"Invalid frame time");
            var previous=s.mount.Unit;
            s.Wait(true);
            s.mount.Release();
            Expect(!previous.gameObject.activeInHierarchy && !s.mount.Reading,"Lost owner retained active shortcut");
        }

        static void Motion(bool left,int hz)
        {
            foreach(float h in new[]{1.08f,1.36f,1.74f})
            {
                var s=new Setup(left,hz,h);
                float sign=left?-1:1;
                var delta=new Vector3(sign*.075f,-.235f,.364f);
                for(int roll=-180;roll<180;roll+=5)
                {
                    s.Place(delta,roll);
                    s.Wait(true);
                    var axis=s.mount.Frame.up;
                    Expect(Vector3.Dot(axis,s.eye.up)>.70f,"Tilted or mirrored lettering");
                    s.CheckPlane();
                    s.Hide();
                }
                // Turning the display across the chest with fingers toward center.
                for(int i=0;i<=hz;i++)
                {
                    float t=i*s.dt;
                    float v=Math.Min(1,t/.6f);
                    float ease=v*v*(3-2*v);
                    var location=Vector3.Lerp(new Vector3(sign*.31f,-.58f,.26f),delta,ease);
                    s.Place(location,sign*90*ease,82*(1-ease),64*(1-ease));
                    bool visible=s.Sample();
                    if(t<.5f)Expect(!visible,"Opened while raising arm");
                    if(t>.82f)Expect(visible && s.mount.Portrait,"Failed to settle across chest");
                }
                s.Hide();
                for(int i=0;i<hz;i++)
                {
                    float t=i*s.dt;
                    s.Place(delta+Vector3.right*(-.23f+.46f*t));
                    Expect(!s.Sample(),"Sweeping hand opened readout");
                }
                s.Place(delta,43);
                s.Wait(true);
                Expect(!s.mount.Portrait,"Initial quarter turn");
                for(int i=0;i<hz;i++)
                {
                    s.Place(delta,45+MathF.Sin(i*.71f)*4);
                    Expect(s.Sample() && !s.mount.Portrait,"Layout flickered near diagonal");
                }
                s.Place(delta,88);
                Expect(!s.Sample(),"New orientation skipped settle");
                s.Wait(true);
                Expect(s.mount.Portrait,"Portrait layout did not recover");
                s.Place(delta,90,180);
                Expect(!s.Sample(),"Palm-up display remained active");
            }
        }

        static void Allocation()
        {
            var s=new Setup(true,72);
            s.Place(new Vector3(0,-.19f,.36f));
            s.Wait(true);
            long start=GC.GetAllocatedBytesForCurrentThread();
            for(int i=0;i<50000;i++)
            {
                Expect(s.mount.Bind(s.hand,true),"Binding lost");
                Expect(s.Sample(),"Glance lost during steady motion");
            }
            Expect(GC.GetAllocatedBytesForCurrentThread()==start,"Managed allocations during steady glance");
        }

        static void Main()
        {
            Reversal();
            foreach(bool left in new[]{true,false})
            foreach(int hz in new[]{24,30,60,72,90,120})
            {
                Thresholds(left,hz);
                Motion(left,hz);
            }
            Allocation();
            var leftHand=new Setup(true,90);
            var rightHand=new Setup(false,90);
            leftHand.Place(new Vector3(-.04f,-.19f,.36f));
            rightHand.Place(new Vector3(.04f,-.19f,.36f));
            ReadoutChecks.Run(leftHand.hand,rightHand.hand,leftHand.eye,rightHand.eye);
            Console.WriteLine($"PASS {attempts} mounted samples / {assertions} checks. No managed allocation in steady glance.");
        }
    }
}
