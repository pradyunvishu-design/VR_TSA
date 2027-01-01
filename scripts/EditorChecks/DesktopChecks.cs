using System;
using System.Collections.Generic;
using System.Linq;

// Compile the production case panel, wrapper and button methods verbatim.
// The drawing primitives and callbacks below only observe enabled states.
partial class DesktopChecks
{
    sealed record Rect(float x,float y,float width,float height);
    sealed record Color(float r,float g,float b);
    enum Face { Row, Centre, Action, Tab, Quiet, Danger }
    static class PulseSurface { public static readonly object Line=new(); }
    static class Mathf
    {
        public static float Max(float a,float b)=>Math.Max(a,b);
        public static float CeilToInt(float n)=>(int)Math.Ceiling(n);
        public static float Clamp01(float n)=>Math.Clamp(n,0,1);
    }
    static void Round(Rect rect,object tint,float radius) { }
    static object PaintButton(float x,float y,float w,float h,Face face,int glyph)=>null;
    bool CursorLocked=>false;
    sealed class TreatmentManager { public string status=""; }
    sealed class Channel
    {
        public bool open,closing;
        public bool OwnsInput=>open || closing;
        public static implicit operator bool(Channel c)=>c!=null;
    }
    sealed class Sound
    {
        public static implicit operator bool(Sound s)=>s!=null;
        public void SelectSound()=>pings++;
    }
    static int pings;
    static class GUI
    {
        public static bool enabled;
        public static string click;
        public static bool synthetic;
        internal static List<(string,bool)> states=new();
        public static bool Button(Rect r,string text,object style)
        {
            states.Add((text,enabled));
            if (click=="throw") throw new InvalidOperationException("test");
            return click==text && (enabled || synthetic);
        }
    }
    record Place(string title="Room",string location="Venue",int timeLimit=180);
    static class ScenarioCatalog
    {
        public static readonly Place[] All=Enumerable.Range(0,5).Select(i=>new Place("Diagnosis "+i)).ToArray();
    }
    readonly Place Definition=new();
    readonly Sound audioSystem=new();
    readonly Channel Talk=new();
    readonly string[] patientLabels={"A","B","C"};
    readonly object buttonStyle=new(),smallStyle=new(),panelCaption=new(),titleStyle=new(),accent=new();
    (bool certification,int _) session;
    readonly (int Mistakes,int Step,int RequiredSteps) encounter=(0,1,4);
    const string OrientationLabel="",LocationBrief="",PatientPanelIdentity="",SearchFindings="",
        observation="",RecordedFinding="",TrainingStepLabel="",CurrentTrainingInstruction="",feedback="",HandoffLabel="Hand off";
    bool SelectingPatient,SelectingCondition,showingReassessment;
    bool arrival;
    bool CaseOpen=>!arrival;
    bool RevisingPriority=>true;
    readonly int inspected=0;
    readonly float elapsed=1;
    int calls;
    readonly (int transform,int _)[] patients={(0,0),(1,0),(2,0)};
    bool Identified(int id)=>id<2;
    bool CanObserve(int id)=>id==0;
    bool CanReview(int id)=>id==1;
    int PatientInSlot(int slot)=>slot;
    bool CanPrioritize(int id)=>id==0;
    void ChoosePatient(int id)=>calls++;
    void Inspect(int id)=>calls++;
    void Diagnose(int id)=>calls++;
    void ReturnToCare()=>calls++;
    void ReviewPatient()=>calls++;
    void ReviewDiagnosis()=>calls++;
    void RequestHandoff()=>calls++;
    void RepeatInstruction()=>calls++;
    bool CanScout => false;
    bool CanSkipTutorial => arrival && !session.certification;
    string ArrivalObjective => "";
    void SkipTutorial() => calls++;
    string RouteAction => "";
    void ToggleScout() => calls++;
    void AskRook()=>calls++;
    T GetComponent<T>() where T:new()=>new();
    void DrawHandRow(TreatmentManager care,float row=452)
    {
        if (Button(0,0,100,32,"Hand poses")) calls++;
    }
    void DrawConversation()
    {
        if (Button(0,0,100,32,"Talk command")) calls++;
    }
    static void Panel(Rect r) { }
    static void Fill(Rect r,object c) { }
    static void Label(float x,float y,float w,float h,string text,object style=null) { }

    public static void Verify()
    {
        int trials=0;
        foreach(bool prior in new[]{false,true})
        foreach(bool exam in new[]{false,true})
        foreach(int channel in new[]{0,1,2})
        foreach(int page in new[]{0,1,2,3,4})
        foreach(bool synthetic in new[]{false,true})
        {
            var ui=new DesktopChecks {SelectingPatient=page==0, SelectingCondition=page==1, careDetails=page==3, arrival=page==4,session=(exam,0)};
            ui.Talk.open=channel==1;
            ui.Talk.closing=channel==2;
            GUI.enabled=prior;
            GUI.synthetic=synthetic;
            GUI.states.Clear();
            GUI.click=null;
            ui.Paint();
            if (GUI.states.Any(b=>b.Item1=="Skip warm-up") != (page==4 && !exam))
                throw new Exception("Unexpected warm-up button visibility");
            foreach(var (button,state) in GUI.states.ToArray())
            {
                bool allowed=prior && (button=="Talk command" || channel==0 && button!="No record");
                GUI.click=button;
                ui.showingReassessment=false;
                ui.careDetails=page==3;
                ui.calls=pings=0;
                ui.Paint();
                ++trials;
                if (GUI.enabled!=prior || state!=allowed || pings!=(allowed?1:0) ||
                    ui.calls+(ui.showingReassessment?1:0)+(ui.careDetails!=(page==3)?1:0)!=pings)
                    throw new Exception($"Parent gate leaked for {button}, mode {channel}, page {page}");
            }
            GUI.click="throw";
            try { ui.Paint(); throw new Exception("Expected a simulated IMGUI exit"); }
            catch(InvalidOperationException e) when (e.Message=="test") { }
            if (GUI.enabled!=prior) throw new Exception("Panel did not restore its parent's input state");
        }
        GUI.click=null;
        Console.WriteLine($"PASS {trials} desktop panel clicks, including phone/talk frame, closing frame and disabled parent");
    }
}
