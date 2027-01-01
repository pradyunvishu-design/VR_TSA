// Model only the real frame -> canvas -> label hierarchy. This fixture counts
// dial construction and checks command ownership. It does not render the UI.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace UnityEngine
{
    public enum TextAnchor { MiddleCenter }
    namespace UI
    {
        public sealed class Text : MonoBehaviour
        {
            public string text;
            public int color;
        }
    }
}

namespace First180.Practice
{
    sealed class PulseSurface
    {
        public const int Paper=0, Mint=1, Sea=2;
        public static int count;
        public static Text clock, command;
        readonly Transform canvas;

        public PulseSurface(Transform frame,string label,Vector3 position,float scale,int width,int height)
        {
            count++;
            canvas=new Transform {parent=frame};
        }
        public void Frame(float thickness) {}
        public void Strip(string name,int x,int y,int w,int h,int color) {}
        public Text Print(string name,string value,int x,int y,int w,int h,int size,int color,bool bold,TextAnchor align)
        {
            var t=new Text {text=value, color=color};
            t.transform.parent=canvas;
            if (name=="Clock") clock=t;
            if (name=="Command") command=t;
            return t;
        }
    }

    sealed class ControllerHands
    {
        public ResponderHand[] hands;
        public ResponderHand this[int index]=>hands[index];
    }
    sealed class HandInput
    {
        public bool grip=false, trigger=false, upper=false, stick=false, lower=false;
    }
    sealed class ControllerLayout
    {
        public int selected;
        public bool Usable(int index)=>selected==index;
        readonly HandInput hand=new();
        public HandInput this[int index]=>hand;
    }
    sealed class PracticeRoom : MonoBehaviour
    {
        public PracticeRoom Talk=>this;
        public PracticeRoom encounter=>this;
        public bool OwnsInput=false, MicrophoneActive=false, CaseOpen=false, WaitingForCall=false, connected=false;
        public float elapsed;
        public bool Has(string key)=>key=="call" && connected;
    }

    static class ReadoutChecks
    {
        internal static void Run(ResponderHand left, ResponderHand right, Transform leftEye, Transform rightEye)
        {
            var display=new WristDisplay();
            var room=new PracticeRoom();
            var hands=new ControllerHands {hands=new[]{left,right}};
            var input=new ControllerLayout();
            int See()=>display.Sample(hands,input,input.selected==0?leftEye:rightEye,room,true,1f/90f);
            void Check(bool ok)
            {
                if (!ok) throw new Exception("Wrist readout state or extra canvas at count "+PulseSurface.count);
            }
            for(int i=0;i<40;i++) See();
            Check(PulseSurface.count==1 && PulseSurface.clock.text=="--:--");
            room.CaseOpen=true;
            room.elapsed=83;
            for(int i=0;i<9000;i++) Check(See()==1);
            Check(PulseSurface.count==1 && PulseSurface.clock.text=="01:23");
            room.WaitingForCall=true;
            Check(See()==0 && PulseSurface.command.text=="Wait");
            room.WaitingForCall=false;
            room.connected=true;
            Check(See()==0 && PulseSurface.command.text=="On line");
            room.connected=false;
            input.selected=1;
            for(int i=0;i<40;i++) See();
            Check(See()==2 && PulseSurface.count==2 && PulseSurface.command.text=="A  Phone");
            display.Release();
            input.selected=0;
            for(int i=0;i<40;i++) See();
            Check(See()==1 && PulseSurface.count==2);
            input[0].grip=true;
            Check(See()==0);
            input[0].grip=false;
            for(int i=0;i<40;i++) See();
            Check(See()==1 && PulseSurface.count==2);
            Console.WriteLine("PASS One canvas per wrist over 9,000 held frames, clock, call states, hand switch, release and grip.");
        }
    }
}
