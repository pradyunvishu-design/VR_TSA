// Narrow stand-ins for equipment visuals, the tracking service and PracticeRoom's presentation.
// The selected patient, order checks, mistakes and completion come from the production Encounter.
using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    static class PracticeInput
    {
        public static bool auxiliary;
        public static bool Held(KeyCode key) => key == KeyCode.R && auxiliary;
    }
    static class VRInteractionManager { public static bool Active; }
    sealed class PracticeSession
    {
        static readonly PracticeSession session = new();
        public static PracticeSession Get() => session;
        public bool oneHand, vibration = true;
    }
    public class PracticePatient : MonoBehaviour { public int patientId; }
    public class Actor : MonoBehaviour
    {
        public Transform Head => Bone("Head");
        public Transform Chest => Bone("Chest");
        public Vector3 Facing => Vector3.back;
        public Vector3 PadNormal => Vector3.back;
        public Vector3 BandNormal => Vector3.back;
        public FieldInstrument AppliedBand;
        public float DinerBend;
        public Vector3 DinerFront => Facing;
        public Vector3 DinerBrace => new Vector3(0,1.23f,.83f);
        public readonly Dictionary<string,Transform> sockets = new();
        public Transform Bone(string name) => sockets.TryGetValue(name,out var value) ? value : null;
    }
    public class Stage : MonoBehaviour
    {
        public Actor actor = new();
        public Actor ActorFor(Transform person) => actor;
    }
    public class Phone : MonoBehaviour
    {
        public bool ControlsOpen,WaitingForCall;
        public bool OwnsInput => ControlsOpen;
        public int attempts;
        public int permissions;
        public bool HasConsent(int i) => (permissions & (1<<i))!=0;
        internal readonly PracticeDial dial=new();
        readonly CallConfirmation pending=new();
        public PracticeRoom receiver;
        internal VoiceCommand[] Choices=>Exchange.Questions;
        public PracticePatient Patient(int who)=>receiver.patients[who];
        public bool Within(PracticePatient who,float range)=>receiver.visible && who==Patient(0);
        public void OpenControls(PracticePatient actor) { ControlsOpen=Within(actor,3.2f); }
        public bool Pick(int index)
        {
            if(!ControlsOpen || (uint)index>=(uint)Choices.Length || Choices[index]!=VoiceCommand.RequestConsent) return false;
            ControlsOpen=false;
            var p=receiver.Primary.Course;
            var answer=Exchange.Patient(Choices[index],receiver.Visit.scenario,p.Stage,p.CanSpeak);
            if (answer.key=="yes_check" || answer.key=="yes_help" || answer.gesture==ReplyGesture.Nod)
                permissions|=1;
            return HasConsent(0);
        }
        public void OpenPhone() { ControlsOpen=dial.Start(true,false); attempts++; }
        public void Keypad(int key)
        {
            if(!ControlsOpen) return;
            if (key!=11) dial.Key(key);
            else if (dial.Page==PracticeDial.Mode.Keypad) dial.Dial();
            else if (dial.Confirm(true,false))
            {
                ControlsOpen=false;
                WaitingForCall=pending.Start(false,receiver.Visit.seed+3);
            }
        }
        public void Tick(float delta)
        {
            if(pending.Step(delta,true,false,false))
            {
                WaitingForCall=false;
                receiver.TryAction("call");
            }
        }
    }
    public partial class PracticeRoom : MonoBehaviour
    {
        int scenarioId=>Visit.scenario;
        bool CanRevise=>EmergencyActive && !Suspended && result==null;
        bool TryGetComponent(out TreatmentManager value)
        {
            value=GetComponent<TreatmentManager>();
            return value;
        }
        public void AutoClose()=>FinishTraining();
        public void Frame()=>CheckPendingInspection();
        void Complete()
        {
            GetComponent<TreatmentManager>().EndContact();
            result=encounter.Finish(elapsed);
        }
        public Phone Talk = new();
        int seen=-1;
        ConfirmPress latch;
        public bool CanPrioritize(int id)=>id==seen && encounter.SelectedPatient<0;
        public void Inspect(int id) { if(visible) seen=id; }
        public void ChoosePatient(int id)
        {
            if (CanPrioritize(id)) encounter.ChoosePatient(id,elapsed);
        }
        public void Diagnose(int id)=>encounter.Diagnose(id,elapsed);
        public void RequestHandoff()
        {
            if (Assessment && latch.Confirm(elapsed)) Complete();
        }
        public class Patient { public PatientCourse Course; public bool stabilized; }
        public bool SurroundingsVisible = true, visible = true;
        public bool SelectingPatient => encounter.SelectedPatient<0;
        public bool SelectingCondition;
        public string Surroundings=>"Sample floor";
        public string ContactInstruction=>"Check the scene and consent";
        public string CurrentTrainingInstruction=>encounter.NextInstruction;
        public string[] patientLabels={"A","C","B"};
        public bool CanObserve(Transform person)=>visible;
        public string Findings(int id)=>patientLabels[id];
        public void ShowObservation(string report){observation=report;}
        public Patient Primary = new();
        public Encounter encounter;
        public VisitPlan Visit;
        public bool SupportDiner;
        public float DinerContact;
        public bool EmergencyActive = true, Suspended;
        public bool Assessment => encounter.certification;
        public float elapsed;
        public string feedback, observation;
        public int coaching;
        public Stage CastStage = new();
        public PracticePatient[] patients = { new(),new() { patientId = 1 }, new() { patientId = 2 } };
        public List<string> sounds = new();
        public CaseResult result;
        public void CoachTechnique(string text)
        {
            if (Assessment) throw new Exception("Assistance in certification");
            ++coaching;
            feedback = text;
        }
        public void EmitLocalCue(string cue, Vector3 point) => sounds.Add(cue);
        public bool TryAction(string action)
        {
            bool ok = encounter.Perform(action,elapsed);
            if (ok) Primary.Course.Apply(action);
            feedback = Assessment ? "Action recorded." : ok ? "Accepted." : "Rejected.";
            return ok;
        }
        public void RecordPlacementError(string action, string detail)
        {
            encounter.PlacementError(action,elapsed,detail);
            feedback = Assessment ? "Action recorded." : "Incorrect placement. " + detail;
        }
    }
    public class ResponderHand : MonoBehaviour
    {
        public bool Valid = true;
        public Transform Pinch = new(), Palm = new(), ToolAnchor = new();
    }
    public class FieldInstrument : MonoBehaviour
    {
        public Transform ContactPoint = new(), CapGrip = new(), Windlass = new();
        public Vector3 StrapTip, ClipPoint;
        public bool detached, guard, phone, held;
        public float stroke;
        public static FieldInstrument Mount(TreatmentTool t)
        {
            var result = new FieldInstrument();
            result.transform.parent = t.transform;
            result.ContactPoint.parent = result.CapGrip.parent = result.transform;
            result.ContactPoint.localPosition = Vector3.forward * .08f;
            result.CapGrip.localPosition = Vector3.back * .072f;
            return result;
        }
        public void SetHeld(bool on) => held = on;
        public void SetCapRemoved(bool off) => detached = off;
        public void SetGuardExtended(bool on) => guard = on;
        public void SetCapPull(float travel) => stroke = travel;
        public void SetCallActive(bool on) => phone = on;
    }
    public partial class TreatmentTool : IAwake { public void InitForTest() => Awake(); }
    public class ResponseKit : MonoBehaviour { public int Hand=-1; }
    public partial class TreatmentManager
    {
        public RecoveryArt RecoveryStation => worktop;
        public TreatmentTool RecoveryHandle { get; set; }
        internal readonly ResponseKit[] kits={ new(), new() };
        internal void Feed(ToolFrame frame) => Operate(frame);
    }
}
