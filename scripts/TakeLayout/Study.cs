using System;
using System.Globalization;
using UnityEngine;
using static First180.Practice.TakeAction;

namespace First180.Practice
{
    // The input state is simulated. Rendering decisions, wording, case records,
    // review selection, phone states and IMGUI calls come from project sources.
    internal sealed class PracticeSession
    {
        public bool GalleryUnavailable=>false;
        public bool muted,testMode=false,dashboard=false,certification=false,loading,Presenting=false;
        public PracticeOptions options=new();
        public void ToggleMute()=>throw new Exception();
        public void Adjust(Choice key,int d)=>throw new Exception();
        public void BackToHub()=>throw new Exception();
        public void ResetTraining()=>throw new Exception();
        public static implicit operator bool(PracticeSession p)=>p!=null;
    }
    internal sealed class PracticePlayer {}
    internal sealed class Audio
    {
        internal void SelectSound()=>throw new Exception();
        public static implicit operator bool(Audio a)=>a!=null;
    }
    internal sealed class TalkState
    {
        internal PracticeDial dial=new();
        internal string Caption="",Speaker="",status="";
        internal bool WaitingForCall,consent;
        public bool ShowingCaption=>Caption.Length>0;
        public int place;
        public float seconds;
        public bool HasConsent(int id)=>consent && id==0;
        public bool Subtitle(out string title,out string line)=>
            Transcript.Read(place,seconds,true,true,status,Speaker,Caption,out title,out line);
        public static implicit operator bool(TalkState t)=>t!=null;
    }
    static class PulseSurface
    {
        public static readonly Color Ink=Color.white, Deep=Ink, Dim=Ink, Mint=Ink, Paper=Ink, RailPick=Ink, Line=Ink;
    }
    public partial class PracticeRoom
    {
        static void Symbol(int glyph,float x,float y,Color tint) { }
        static void Round(Rect rect, Color tint,float radius=9,float stroke=0) => GUI.DrawTexture(rect,Texture2D.whiteTexture);
        static void PaintPanel(Rect rect) => GUI.DrawTexture(rect,Texture2D.whiteTexture);
        bool CursorLocked=>false;
        GUIStyle PaintButton(float x,float y,float w,float h,Face role,int glyph) =>
            role==Face.Tab ? tabStyle : role==Face.Action ? actionButton : role==Face.Row ? buttonStyle : centreButton;
        internal PracticeSession session=new();
        internal TalkState Talk=new();
        internal bool Paused=true,EmergencyActive;
        internal string[] patientLabels={"C","A","B"};
        internal Encounter encounter;
        internal CaseResult result;
        internal int scenarioId=-1;
        readonly Audio audioSystem=new();
        internal void TogglePause()=>throw new Exception();
        public static implicit operator bool(PracticeRoom room)=>room!=null;

        internal void Menu()
        {
            Styles();
            for(settingsPage=0;settingsPage<PracticeOptions.Pages;settingsPage++)
            for(int option=0;option<6;option++)
            {
                for(int i=0;i<PracticeOptions.Rows;i++)
                    session.options.Restore(PracticeOptions.At(settingsPage,i),option);
                session.muted=option%2==0;
                rehearsalNotice=option==1 ? Copy.notice : null;
                if (option==2) PressPauseAction();
                else CancelPauseDecision();
                GUI.Frame("menu/"+settingsPage+"/"+option,()=>
                {
                    var previous=GUI.matrix;
                    try { GUI.matrix=Matrix4x4.TRS(new Vector3(HudLeft,0,0),Quaternion.identity,new Vector3(HudScale,HudScale,1));DrawPause(); }
                    finally { GUI.matrix=previous; }
                });
            }
        }
    }

    internal readonly struct RecordingStroke {}
    internal sealed class CueState { public TakeCue Latest; public int Inputs=1; }
    internal sealed class Clock
    {
        public bool Running,CountIn;
        public int Count;
        public double Local,Elapsed,Drift;
    }

    internal sealed partial class RecordingDirector
    {
        readonly RecordingReview review=new();
        readonly RenderTexture[] stills=new RenderTexture[RecordingReview.Capacity];
        readonly RecordingRun run=new();
        readonly Clock timeline=new();
        readonly PracticeSession session=new();
        readonly CueState responder=new();
        readonly object view=new();
        PracticeRoom room;
        string reason;
        bool started=true,completed,leaving,NeedsRetry;
        static bool Flat(Camera eye)=>true;
        internal static bool TryBegin(PracticeRoom hub)=>throw new Exception();
        void Frame(string id,string rook="")=>GUI.Frame(id,OnGUI,rook);

        void Contact()
        {
            var talk=room.Talk;
            var visit=room.encounter;
            int venue=talk.place=run.Part.place;
            string id=run.Part.kind==RecordingKind.Coach?"coach/":"assessment/";
            void Cue(TakeAction action,string item="",string sample="",string rook="")
            {
                responder.Latest=new(action,.2f,item:item);
                Frame(id+action+sample,rook);
            }
            // Exercise both sides of every eligible ambient line. This checks
            // available copy, not whether a witness can reach their mark in time.
            talk.Speaker=run.Plan.cast[0].name;
            void Ambient(Reply reply)
            {
                talk.Caption=reply.text;
                Cue(See,sample:"-"+reply.key);
                talk.Caption="";
            }
            foreach(var pair in SmallTalkLines.For(venue))
            {
                Ambient(pair.opening);
                Ambient(pair.answer);
            }
            room.EmergencyActive=true;
            Cue(See);
            Ambient(SmallTalkLines.Concern(true,false));
            Ambient(SmallTalkLines.Concern(false,false));
            Ambient(SmallTalkLines.Concern(false,true));
            Cue(Sweep);
            talk.seconds=3;
            Cue(Inspect);
            visit.ChoosePatient(0,3);
            Cue(Prioritize);
            visit.Diagnose(venue,4);
            Cue(Identify);
            talk.consent=true;
            talk.Caption=Exchange.Patient(VoiceCommand.RequestConsent,venue,PatientStage.Struggling,venue!=1).text;
            Cue(Ask);
            Cue(Observe);
            talk.Caption="";
            visit.Perform("safety",5);
            talk.dial.Start(true,false);
            Cue(OpenPhone);
            foreach(int digit in new[]{9,1,1})
            {
                talk.dial.Key(digit);
                Cue(Key,sample:talk.dial.Display);
            }
            if (!talk.dial.Dial()) throw new Exception();
            Cue(Key,sample:"Location");
            if (!talk.dial.Confirm(true,false)) throw new Exception();
            talk.WaitingForCall=true;
            Cue(Key,sample:"Waiting");
            talk.WaitingForCall=false;
            visit.Perform("call",8);
            talk.status=Copy.connected;
            Cue(Connected);
            talk.status="";
            if (venue==0)
            {
                Cue(Unzip);
                Cue(Take,"epinephrine");
                Cue(Correction,rook:"error");
                Cue(ContactFrame,"epinephrine",rook:"correct");
                Cue(PutBack,rook:"guard");
            }
            else
            {
                Cue(ContactFrame,"backblows","Back");
                Cue(ContactFrame,"thrusts","Front");
            }
            Cue(Reassess);
            // Include the current room survey, face and chest findings and longer
            // changes in the same caption slot. These are independent stress states.
            void Notice(string value,string key)
            {
                talk.status=value;
                Cue(Observe,sample:"-"+key);
            }
            Notice(Copy.notices[venue],"survey");
            for(int i=0;i<2;i++) Notice(Copy.checks[i]+" · "+room.patientLabels[0],"check"+i);
            var course=new PatientCourse(run.Plan);
            course.Begin();
            void Finding()=>Notice(PatientFindings.Describe(visit.definition,course,visit),course.Stage.ToString());
            Finding();
            course.Harm();
            Finding();
            for(int i=0;i<12 && course.Stage!=PatientStage.Critical;i++) course.Harm();
            Finding();
            foreach(string action in visit.definition.actions) course.Apply(action);
            Finding();
            for(int i=0;i<60 && !course.Stable;i++) course.Advance(.1f);
            Finding();
            talk.status="";
        }

        void Finish(bool early)
        {
            bool coach=run.Part.kind==RecordingKind.Coach;
            var exercise=room.encounter;
            if (!early)
            {
                if (coach)
                {
                    exercise.PlacementError("epinephrine",12,Copy.error);
                    exercise.Note("cap_off",15,Copy.cap);
                    exercise.Note("trainer_click",16,Copy.click);
                    exercise.Note("guard_check",20,Copy.guard);
                    for(int i=0;i<4;i++) if (review.Sample(exercise.events,22)!=i) throw new Exception("Review source drift");
                }
                foreach(string action in exercise.definition.actions)
                    if (!exercise.Has(action)) exercise.Perform(action,24);
                if (run.Part.kind==RecordingKind.Assessment)
                {
                    if (!exercise.ReadyForHandoff) throw new Exception("Incomplete handover fixture");
                    responder.Latest=new(Handover,.1f);
                    Frame("assessment/Handover");
                }
            }
            exercise.Note(early?"escalation":"handoff",25,"",ActionKind.Milestone);
            room.result=exercise.Finish(25,false,early);
            if (!run.Receive(room.result)) throw new Exception("Missing test receipt");
            if (coach)
            {
                review.Begin(room.result,50,85);
                if (early) { Frame("review/early"); return; }
                if (review.Count!=4) throw new Exception("Review event count");
                for(int i=0;i<review.Count;i++)
                {
                    review.Advance(50+35.0*i/review.Count);
                    Frame("review/log-"+i);
                    stills[i]=new RenderTexture();
                    Frame("review/frame-"+i);
                }
            }
            if (run.Part.kind==RecordingKind.Assessment) Frame(early?"assessment/failed":"assessment/receipt");
        }

        void Traverse(bool early)
        {
            Resources.present=!early;
            while (run.Advance())
            {
                var part=run.Part;
                room=new PracticeRoom();
                session.loading=true;
                Frame("loading/"+run.Index);
                session.loading=false;
                timeline.Elapsed=part.start;
                if (part.kind==RecordingKind.Gallery)
                {
                    timeline.CountIn=true;
                    for(int i=1;i<=3;i++) { timeline.Count=i;Frame("count/"+i); }
                    timeline.CountIn=false;
                    timeline.Running=true;
                    timeline.Local=0;
                    Frame("gallery/title");
                    timeline.Local=5;
                    Frame("gallery/clean");
                }
                else if (part.ExpectsRecord)
                {
                    room.encounter=new Encounter(part.place,part.Assessment,run.Plan.CreateDefinition(180));
                    if (!run.Connect(run.Plan,room.encounter)) throw new Exception();
                    if (part.kind==RecordingKind.Prepare) Frame("prepare/"+run.Index);
                    else if (!early) Contact();
                    Finish(early && part.kind!=RecordingKind.Prepare);
                }
                else if (part.OnlyView) Frame("venue/"+part.place);
                else Frame("board/delegated");
            }
            if (!run.Complete) throw new Exception();
            leaving=true;
            foreach(var stop in Copy.stops)
            {
                reason=stop;
                Frame("error/"+Array.IndexOf(Copy.stops,stop));
            }
            NeedsRetry=true;
            Frame("error/retry");
            NeedsRetry=false;
            completed=true;
            timeline.Elapsed=159.77;
            timeline.Drift=9.77;
            Frame("end/overrun");
        }

        static void Main()
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            foreach(int width in new[]{1280,1600,1920})
            {
                Screen.width=width;
                Screen.height=width*9/16;
                new PracticeRoom().Menu();
                new RecordingDirector().Traverse(false);
                new RecordingDirector().Traverse(true);
            }
        }
    }
}
