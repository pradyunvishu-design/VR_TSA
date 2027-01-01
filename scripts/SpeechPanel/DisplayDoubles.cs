// Minimal canvas doubles. Position and activation are meaningful. Text, menus
// and the shader aren't drawn. Nothing here is imported into the Unity project.
using System;
using UnityEngine;
using UnityEngine.UI;

namespace UnityEngine
{
    public enum TextAnchor { MiddleCenter,UpperLeft,MiddleLeft }
    public class RectTransform : Transform
    {
        public int reads;
        public float scale=1, width, height;
        public bool lowerLeft;
        public RectTransform rect=>this;
        public void GetWorldCorners(Vector3[] v)
        {
            reads++;
            float x=width*scale,y=height*scale;
            var p=lowerLeft?Vector3.zero:new Vector3(-x*.5f,-y*.5f,0);
            v[0]=TransformPoint(p);
            v[1]=TransformPoint(p+Vector3.up*y);
            v[2]=TransformPoint(p+new Vector3(x,y,0));
            v[3]=TransformPoint(p+Vector3.right*x);
        }
    }
    namespace UI { public class Text : MonoBehaviour { public string text; } }
}

namespace First180.Practice
{
    class SpatialButton : MonoBehaviour { public void SetAvailable(bool available){} }
    class PulseSurface
    {
        public const int Paper=0,Mint=1,Brass=2,Hairline=3,Sea=4,Line=5,Ink=6,Deep=7;
        public RectTransform root;
        public PulseSurface(Transform parent,string name,Vector3 centre,float scale,float w,float h)
        {
            root=new RectTransform{parent=parent,localPosition=centre,scale=scale,width=w,height=h};
        }
        public Text Print(string label,string value,float x,float y,float w,float h,int pixels,int tint,
            bool bold=false,TextAnchor align=TextAnchor.MiddleCenter,bool wrap=false)=>new(){ text=value };
        public void Frame(){}
        public void Strip(string id,float x,float y,float w,float h,int tint){}
        public SpatialButton Press(string id,float x,float y,float w,float h,int tint,Action click)=>new();
    }
    class FocusSurface : MonoBehaviour
    {
        public static FocusSurface Mount(PulseSurface s,bool interactive)=>new(){ transform=s.root };
        public void Hide(int i){}
        public SpatialButton Point(int index,Ray pointer,out Vector3 end){end=default;return null;}
    }
    static class VRInteractionManager { public static bool Active=true; }
    class PracticeRoom
    {
        public bool EmergencyActive,Paused=false;
        public object result=null;
        public float elapsed;
        public int scenarioId;
        public readonly PracticeRoom Definition;
        public string location="Venue";
        public PracticeRoom(){Definition=this;}
    }
    class PracticeSession : MonoBehaviour
    {
        public bool captions=true,CanHearIncident=true,landingPreview,dashboard=false;
        public PracticeSession uiSounds=>this;
        public void DigitSound(){}
        public void BackSound(){}
    }
    partial class SpatialPanel : MonoBehaviour
    {
        public PracticeRoom room=new();
        public PracticeSession session=new();
        public Transform content=new();
        public FocusSurface overlay;
        public PulseSurface card;
        public void Set(float height)
        {
            if (height==0)
            {
                if (card!=null) card.root.gameObject.SetActive(false);
                return;
            }
            card=new PulseSurface(content,"Case",Vector3.zero,.00114f,1000,height);
            overlay=FocusSurface.Mount(card,true);
            Recenter();
        }
        void PositionReview(Transform head,Vector3 direction)=>throw new Exception("Unexpected review mode");
    }
    partial class RookInstructor : MonoBehaviour
    {
        public readonly RectTransform card=new(){lowerLeft=true,width=760,scale=.00142f};
        bool spatial=true;
        readonly MonoBehaviour canvas=new();
        public void Set(float height)
        {
            canvas.gameObject.SetActive(height>0);
            card.height=height;
            var eye=Camera.main.transform;
            var flat=Quaternion.LookRotation(Vector3.ProjectOnPlane(eye.forward,Vector3.up));
            card.SetPositionAndRotation(eye.position+flat*CaptionAnchor,flat);
        }
    }
    public sealed partial class RoomTalk : MonoBehaviour
    {
        readonly PracticeRoom room=new();
        readonly PracticeSession session=new();
        readonly PracticeDial dial=new();
        Transform eye;
        bool ControlsOpen,RequestPage=false,CaptionsVisible=true;
        string Speaker="Observer",Caption="Test line",Status="",Recipient="",DialLabel="";
        VoiceCommand[] Choices=Array.Empty<VoiceCommand>();
        void Pick(int i){}
        void SwitchPage(){}
        void OpenPhone(){}
        void Keypad(int i){}
        void CloseControls(){ControlsOpen=false;menu.root.gameObject.SetActive(false);}
        partial void PhoneSound(bool digit);
    }
}
