using System;
using System.Globalization;
using static First180.Practice.TakeAction;

namespace First180.Practice
{
    // Describes the last accepted input. Never reveals a future cue, hidden
    // patient, or the answer key behind an assessment.
    internal static class RecordingReadout
    {
        internal static string Stamp(double seconds)
        {
            int ticks=double.IsFinite(seconds) ? (int)Math.Clamp(seconds,0,5999) : 0;
            return (ticks/60).ToString("00",CultureInfo.InvariantCulture)+":"+
                (ticks%60).ToString("00",CultureInfo.InvariantCulture);
        }
        internal static string Stage(RecordingPart part)=>part.kind switch
        {
            RecordingKind.Gallery=>"Response gallery",
            RecordingKind.Results=>"Practice report",
            _=>(uint)part.place<5 ? ScenarioCatalog.All[part.place].location : ""
        };
        internal static string Phase(RecordingKind kind)=>kind switch
        {
            RecordingKind.Prepare=>"PREPARATION",
            RecordingKind.Coach=>"GUIDED PRACTICE",
            RecordingKind.Assessment=>"UNASSISTED ASSESSMENT",
            RecordingKind.Visit=>"FIELD LOCATIONS",
            RecordingKind.Results=>"CASE REVIEW",
            _=>"EMERGENCY RESPONSE"
        };
        internal static string Decision(TakeCue cue,Encounter visit,string label,bool consent)
        {
            if (visit==null) return "";
            return cue.action switch
            {
                Sweep=>"Looking around",
                Inspect=>"Observing the patient",
                Prioritize when visit.SelectedPatient>=0=>"Patient "+label+" selected",
                Identify when (uint)visit.DiagnosedAs<5=>"Recorded choice  /  "+ScenarioCatalog.All[visit.DiagnosedAs].title,
                Ask when consent=>"Permission received",
                Observe=>"Checking the patient",
                Connected when visit.Has("call")=>"Emergency call connected",
                Unzip=>"Opening the personal pouch",
                Take when cue.item=="epinephrine"=>"Taking the patient’s trainer",
                ContactFrame when cue.item=="backblows"=>"Back blows",
                ContactFrame when cue.item=="thrusts"=>"Abdominal thrusts",
                Reassess=>"Reassessing the patient",
                Handover when visit.ReadyForHandoff=>"Handover",
                _=>""
            };
        }
        internal static string Moment(int slot)=>slot switch
        {
            0=>"First attempt",1=>"Correction",2=>"Activation",3=>"Final check",_=>"Guided attempt"
        };
    }
}
