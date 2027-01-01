using UnityEngine;

namespace First180.Practice
{
    public partial class TreatmentManager : MonoBehaviour
    {
        public TreatmentTool held;
        public string status = "Pick up with E or grip. Return with Q or release.";
        public float progress;
        PracticeRoom room;
        TreatmentTarget current;
        bool latched, previousSecondary;

        public void Grab(TreatmentTool tool, Transform hand)=>Take(tool,hand,false);

        internal bool AvailableTool(TreatmentTool tool)=>tool && tool.Accessible && !tool.Fitted &&
            !(tool.actionId=="tourniquet" && band.Attached) &&
            (tool.actionId!="preserve" || tool.StationGrip && worktop && worktop.Valid);

        void Take(TreatmentTool tool,Transform hand,bool resume)
        {
            BindTargets();
            if (held || !tool || !tool.Accessible || !hand || !room || room.Suspended) return;
            bool resumingGuard=resume && tool==retainedTrainer;
            if ((!resume && !AvailableTool(tool)) || !resumingGuard && !CanTakePersonal(tool) ||
                retainedTrainer && tool.actionId=="epinephrine" && !resumingGuard) return;
            tool.Grab(hand);
            if (!tool.Held) return;
            StopPouch();
            ForgetPoint();
            StopScan();
            held = tool;
            progress = 0;
            current = null;
            latched = previousSecondary = nextAux = false;
            controller = -1;
            SeatTrainer();
            if (held.actionId=="call" && held.Art) held.Art.SetCallActive(room.encounter!=null && room.encounter.Has("call"));
            if (held.PersonalDevice && !resumingGuard) Note("owner_confirmed","Patient's own trainer taken from personal pouch");
            status = held.name + (held.Desktop ? "    F  use    R  operate    Q  return" : "    Trigger  use    Grip  hold");
            if (held.actionId == "epinephrine" && !room.Assessment && room.EmergencyActive &&
                room.encounter.Has("safety") && room.encounter.SelectedPatient == 0 && injector.Covered)
                Report(held.Desktop ? "Confirm the patient's device. Press R to pull the safety top straight off." :
                    Assisted ? "Confirm the patient’s device. Press the upper face button to remove the blue safety top." :
                    "Pinch the blue safety top with your free trigger and draw it straight away from the barrel.");
            if (IsAirway(held.actionId)) AirwayPrep();
            if (held.actionId == "tourniquet") HandleBandGrip();
            if (HoldingTrail) StartLayer();
            if (HeldRecovery) StartRecovery();
            if (held.actionId == "pressure" && !room.Assessment && room.EmergencyActive &&
                room.encounter.Evaluate("pressure") == CareDecision.Recorded)
                Report("Keep steady pressure at the source. Continue until the patient is supported or bleeding is controlled.");
            Emit("tool.pickup");
        }

        // Changes of patient and voluntary handoff finish contact with the previous person.
        // Releasing the physical grip stays the responsibility of the controller.
        internal void EndContact()
        {
            ForgetPoint();
            StopScan(true);
            EndPendingInspection();
            if (!held) return;
            if (held.actionId == "epinephrine") PutDownInjector(false);
            if (IsAirway(held.actionId)) EndAirway(true);
            if (held.actionId == "pressure") EndPressure(false);
            if (BandGrip || HeldRecovery) { ReturnTool(true); return; }
            if (held.actionId == "tourniquet") band.Stop(true);
            if (HoldingTrail) EndLayer(true);
            if (HeldRecovery) ReturnParcel(true);
            current = null;
            progress = 0;
            latched = true;
        }

        void OnApplicationFocus(bool focus) { if (!focus) SuspendTouch(); }
        void OnApplicationPause(bool paused) { if (paused) SuspendTouch(); }

        public void Release() => ReturnTool(false);
        public void Interrupt() => ReturnTool(true);

        void ReturnTool(bool interrupted)
        {
            ForgetPoint();
            StopScan();
            if (held)
            {
                if (room && room.EmergencyActive && room.result == null)
                {
                    if (held.actionId == "epinephrine")
                        PutDownInjector(interrupted || room.Suspended);
                    if (IsAirway(held.actionId)) EndAirway(interrupted);
                    if (held.actionId == "pressure") EndPressure(interrupted || room.Suspended);
                    if (held.actionId == "tourniquet") StopBand(interrupted || room.Suspended);
                    if (HoldingTrail) EndLayer(interrupted || room.Suspended);
                    if (HeldRecovery) ReturnParcel(interrupted || room.Suspended);
                    if (!interrupted && !held.Fitted && !held.StationGrip) Emit("tool.return");
                }
                bool retire=held.PersonalDevice && room && room.encounter!=null && room.encounter.Has("epinephrine");
                held.Release();
                if (held.WearableGesture) held.gameObject.SetActive(false);
                if (retire)
                {
                    // Do not return an activated trainer to the wearer's pouch.
                    held.SetAccessible(false);
                    held.gameObject.SetActive(false);
                    if (injector.State==InjectorPractice.Phase.Guard && room.result==null)
                    {
                        retainedTrainer=held;
                        guardView=0;
                        Note("trainer_pending","Trainer retained after interruption. Guard inspection pending");
                    }
                    else Note("trainer_retained","Used trainer retained for emergency handoff");
                }
            }
            held = null;
            current = null;
            supporting = null;
            helperGlove = null;
            controller = -1;
            progress = 0;
            latched = previousSecondary = nextAux = false;
            status = retainedTrainer ? "E or grip    Retained equipment" : "Pick up with E or grip. Return with Q or release.";
        }

        void Report(string guidance)
        {
            if (!room) return;
            status = room.Assessment ? "Interaction recorded." : guidance;
            if (!room.Assessment) room.CoachTechnique(guidance);
        }

        void Note(string key, string detail)
        {
            if (room && room.EmergencyActive && room.result == null)
                room.encounter.Note(key, room.elapsed, detail);
        }

        void Emit(string cue)
        {
            if (room && held) room.EmitLocalCue(cue, held.transform.position);
        }

        void Miss(string explanation)
        {
            if (!room || !held) return;
            room.RecordPlacementError(held.actionId, explanation);
            status = room.Assessment ? "Interaction recorded." : explanation;
        }

        bool Commit(string action)
        {
            if (!room) return false;
            bool ok = room.TryAction(action);
            // Check prompts advance on consent and on a helper's call, independently
            // of the held item. Keep them on ROOK and the live task row only.
            if (room.Assessment) status = "Interaction recorded.";
            else if (action is not ("safety" or "monitor")) status = room.feedback;
            return ok;
        }

        // The desktop, assisted grip and Editor exercises use the same procedure states.
        public void Use(TreatmentTarget target, bool pressed, float dt, bool operate = false)
        {
            if (!held) return;
            BindTargets();
            Operate(new ToolFrame(target, pressed, operate, dt, true));
        }

        void Operate(in ToolFrame frame)
        {
            if (!held || !room || !room.EmergencyActive || room.Suspended) return;
            string action = held.actionId;
            bool secondary = frame.secondary && !previousSecondary;
            previousSecondary = frame.secondary;
            if (action is "safety" or "monitor")
            {
                Scan(frame.pointer,controller,frame.pressed,frame.dt);
                return;
            }
            if (action != "call" && room.encounter.SelectedPatient < 0)
            {
                if (frame.pressed && !room.Assessment)
                    status = "Check the person and choose who needs help first.";
                return;
            }
            if (action == "call")
            {
                // A handset, the personal shortcut and the wrist all open the same
                // local simulation. Holding a prop can never award a connected call.
                if (!frame.pressed) { latched=false; progress=0; return; }
                if (latched) return;
                latched=true;
                if (room.encounter.Has("call"))
                {
                    if (held.Art) held.Art.SetCallActive(true);
                    status="Simulated call connected.";
                    return;
                }
                if (!room.Talk) { status="Practice phone unavailable."; return; }
                if (!room.Talk.ControlsOpen) room.Talk.OpenPhone();
                // RoomTalk owns the pending/connected notices, including helper calls.
                status="Simulation handset";
                return;
            }
            if (action == "epinephrine")
            {
                UseInjector(frame, secondary);
                return;
            }
            if (IsAirway(action))
            {
                UseAirway(frame, secondary);
                return;
            }
            if (action == "pressure")
            {
                UsePressure(frame, secondary);
                return;
            }
            if (action == "tourniquet")
            {
                UseBand(frame);
                return;
            }
            if (HoldingTrail)
            {
                UseLayer(frame);
                return;
            }
            if (HeldRecovery)
            {
                UseRecovery(frame);
                return;
            }
            TimedContact(frame, action);
        }

        void TimedContact(in ToolFrame frame, string action)
        {
            if (!frame.pressed)
            {
                progress = 0;
                latched = false;
                current = null;
                return;
            }
            if (latched) return;
            var target = frame.target;
            if (!target || target.patientId != room.encounter.SelectedPatient)
            {
                progress = 0;
                current = null;
                if (!room.Assessment) status = "Bring the equipment to the selected person.";
                return;
            }
            if (current != target)
            {
                progress = 0;
                current = target;
            }
            progress += frame.dt / Mathf.Max(.1f, held.holdSeconds);
            status = held.name + "    " + Mathf.RoundToInt(100 * Mathf.Clamp01(progress)) + "%";
            if (progress < .99999f) return;
            latched = true;
            progress = 0;
            if (!target.Accepts(action))
            {
                Miss("Check the placement of " + held.name.ToLowerInvariant() + ".");
                return;
            }
            Commit(action);
        }

        void OnDisable() => Interrupt();
    }
}
