// Only the render, mounting and controller dependencies are doubles. check.py supplies the
// actual ROOK caption setter / visibility test and PracticeRoom's presentation callbacks.
using System;
using First180.Practice;
using UnityEngine;
using Axis=System.Numerics.Vector3;
using V=First180.Practice.VoiceCommand;

namespace First180.Practice
{
    public partial class PracticeSession
    {
        internal bool certification,loading=false,landingPreview=false;
    }
    public partial class TreatmentManager
    {
        internal readonly VisualCheck visual=new();
        internal bool HasSurvey=>visual.Surveyed;
        internal CheckArea AreasChecked=>visual.Seen;
    }
    public partial class PracticeRoom
    {
        internal RoomTalk Talk;
        internal bool RevisingDiagnosis;
        internal bool Assessment=>session.certification;
        internal RookInstructor instructor;
        internal string feedback="";
        PracticeSession session=>PracticeSession.Get();
        readonly PatientFindings lastFindings=new();
        bool TryGetComponent<T>(out T item) where T:UnityEngine.Object
        {
            item=GetComponent<T>();
            return item;
        }
    }
    public partial class RookInstructor:MonoBehaviour
    {
        internal sealed class Label { internal string text=""; }
        internal readonly Label title=new(),caption=new();
        internal PracticeRoom room;
        PracticeSession session=>PracticeSession.Get();
        internal int shown;
        internal float elapsed,duration;
        internal bool reposition;
        void Respond(RookGesture cue)=>shown++;
        static class Mathf { internal static float Clamp(float x,float a,float b)=>Math.Clamp(x,a,b); }
    }
}

static partial class ExchangeTraces
{
    enum State { First, Spoken, FaceSeen, NotSurveyed, NoSelection, OtherPerson, ReviewPatient, ReviewCondition, AlreadyChecked }
    static void Main()
    {
        int cases=0;
        for(int i=0;i<5;i++)
        foreach(bool exam in new[]{false,true})
        foreach(bool vr in new[]{false,true})
        foreach(State which in Enum.GetValues<State>())
        {
            var x=new Example(i,41,exam);
            x.Incident();
            var room=x.scene;
            var visit=room.encounter;
            var talk=room.Talk=x.chat;
            var visual=x.tools.visual;
            var rook=room.instructor=new RookInstructor{room=room};
            PracticeSession.instance.certification=exam;
            PracticeSession.instance.wristHand=0;
            VRInteractionManager.Active=vr;
            if(which!=State.NoSelection) Check(visit.ChoosePatient(0,1),"select lead");
            if(which!=State.NotSurveyed)
            {
                visual.Sweep(Axis.UnitZ,.1f,true);
                visual.Sweep(Axis.UnitZ,.1f,true);
                Check(visual.Sweep(Axis.UnitX,.1f,true),"sweep");
            }
            if(which==State.FaceSeen)
            {
                for(int j=0;j<4;j++) visual.Observe(0,CheckArea.Face,1,.1f,false,true,false,false);
                Check(visual.Seen==CheckArea.Face,"partial check");
            }
            if(which==State.AlreadyChecked) Check(visit.Perform("safety",1),"prior check");
            room.RevisingPriority=which==State.ReviewPatient;
            room.RevisingDiagnosis=which==State.ReviewCondition;
            bool refresh=!exam && which is State.First or State.Spoken or State.FaceSeen;
            room.CoachTechnique(refresh?room.ContactInstruction:"Keep this message.");
            var old=rook.caption.text;
            int count=rook.shown,step=visit.Step;
            if(refresh) Check(old.Contains("permission") && rook.Visible(),"initial permission request");
            var person=which==State.OtherPerson ? talk.Patient(1) : x.lead;
            if(which==State.Spoken)
            {
                Physics.aim=person.anchor;
                talk.Speech.denied=false;
                if(vr)
                {
                    var hand=UnityEngine.XR.InputDevices.right;
                    hand.down=true; talk.Frame(.01f); talk.Frame(.32f);
                    hand.down=false; talk.Frame(.01f);
                }
                else x.Key(KeyCode.V);
                Check(talk.MicrophoneActive && !talk.ControlsOpen,"recognizer double is waiting for input");
                talk.Speech.Inject("May I help you?");
                Check(!talk.MicrophoneActive && !talk.ControlsOpen,"spoken request returned");
            }
            else
            {
                talk.OpenControls(person);
                Check(talk.ControlsOpen && !rook.Visible(),"teacher covered while talking");
                Check(talk.Pick(Array.IndexOf(talk.Choices,V.RequestConsent)) && !talk.ControlsOpen,"ask and return");
            }
            Check(talk.HasConsent(person.id)==!person.Young && talk.ShowingCaption,"patient reply and permission");
            Check(visit.Step==step && visit.Mistakes==0,"no care credit or penalty");
            Check(rook.Visible()!=exam && rook.shown==count+(refresh?1:0),"exactly one eligible refresh");
            if(refresh)
            {
                Check(rook.caption.text==room.ContactInstruction && room.feedback==rook.caption.text &&
                      !rook.caption.text.Contains("permission") && rook.caption.text.Contains("chest") &&
                      rook.caption.text.Contains(vr?"trigger":"Hold F"),"current checks replace permission");
                Check(rook.caption.text.Contains("face")== (which!=State.FaceSeen),"keep prior observation");
                Check(rook.elapsed==0 && rook.duration>=6 && rook.reposition,"fresh caption timer");
            }
            else Check(old==rook.caption.text && (!exam || old==""),"preserve unrelated cue or exam silence");
            talk.Frame(.6f);
            int prior=rook.shown;
            Check(talk.Dispatch(V.RequestConsent,person) && prior==rook.shown,"repeat answer cannot restart cue");
            talk.TearDown();
            cases++;
        }
        Console.WriteLine($"PASS {assertions} checks in {cases} managed consent exchanges, 5 rooms, desktop and XR text.");
    }
}
