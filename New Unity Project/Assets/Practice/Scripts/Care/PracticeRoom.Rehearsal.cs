using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        SkillRehearsal repeat;
        CaseResult repeatSource;
        string lastInstruction, repeatPrompt;
        bool repeatXR;
        internal bool CanRehearse => session && !Assessment && !session.Presenting && !session.dashboard && !session.loading &&
            scenarioId >= 0 && scenarioId < 5 && result != null && result.scenario == scenarioId &&
            encounter != null && !encounter.certification && encounter.Produced(result);
        internal bool Rehearsing => repeat != null && repeatSource == result && CanRehearse;
        internal float RehearsalProgress => Rehearsing ? repeat.Progress : 0;
        internal bool RehearsalComplete => Rehearsing && repeat.Complete;
        internal string RehearsalTitle => !Rehearsing ? "" : repeat.Action switch
        {
            "epinephrine" => "Injector trainer",
            "backblows" => "Back blow",
            "thrusts" => "Abdominal thrust",
            "tourniquet" => "Tourniquet trainer",
            "pressure" => "Direct pressure",
            "preserve" => "Recovery carrier",
            "shelter" => "Dry insulation",
            _ => "Hand protection"
        };
        internal string RehearsalPrompt
        {
            get
            {
                if (!Rehearsing) return "";
                bool vr = VRInteractionManager.Active;
                string step = repeat.Prompt;
                if (lastInstruction != step || repeatXR != vr)
                {
                    repeatXR = vr;
                    lastInstruction = step;
                    repeatPrompt = repeat.Complete || repeat.ReleaseNeeded
                        ? step : step + (vr ? "\nHold either grip." : "\nHold Space or the right mouse button.");
                }
                return repeatPrompt;
            }
        }

        static string MotionAction(string id)
        {
            if (id == null) return null;
            if (id.StartsWith("placement:",System.StringComparison.Ordinal)) id = id.Substring(10);
            return id is "epinephrine" or "backblows" or "thrusts" or "pressure" or
                "tourniquet" or "preserve" or "shelter" or "protect" ? id : null;
        }

        string ReviewAction()
        {
            // The variation actually played can differ from the default room's steps.
            bool Match(string id) => id != null && System.Array.IndexOf(encounter.definition.actions,id)>=0;
            var records = result.events;
            for (int i=records.Count-1; i>=0; i--)
            {
                var entry=records[i];
                if (!entry.scored || entry.correct || entry.kind!=ActionKind.Technique) continue;
                string skill=MotionAction(entry.action);
                if (Match(skill)) return skill;
            }
            foreach (var missed in result.missingSteps)
                if (Match(MotionAction(missed))) return missed;
            // An out-of-order or unsafe choice may have no physical target.
            // Repeat the correction that actually followed in this run.
            string correction=null;
            for (int i=records.Count-1; i>=0; i--)
            {
                var entry=records[i];
                if (!entry.scored || entry.kind!=ActionKind.Treatment) continue;
                if (!entry.correct && correction!=null) return correction;
                string action=MotionAction(entry.action);
                if (entry.correct && Match(action)) correction=action;
            }
            // Clean runs can repeat an actual skill from this encounter, never a
            // manoeuvre or delivery that was skipped due to a scenario variation.
            for (int i=records.Count-1; i>=0; i--)
            {
                var entry=records[i];
                if (entry.scored && entry.correct && Match(MotionAction(entry.action))) return MotionAction(entry.action);
            }
            foreach (var action in encounter.definition.actions)
                if (MotionAction(action)!=null) return action;
            return null;
        }

        internal void BeginRehearsal()
        {
            if (!CanRehearse) return;
            string skill=ReviewAction();
            if (skill==null) return;
            repeatSource=result;
            repeat=new SkillRehearsal(skill);
            lastInstruction=null;
            if (demoHand) demoHand.gameObject.SetActive(false);
            UpdateMotionPanel();
        }

        internal void EndRehearsal()
        {
            repeat=null;
            repeatSource=null;
            motionStrip=null;
            motionSample=null;
        }

        static bool Gripping(XRNode hand)
        {
            var input=InputDevices.GetDeviceAtXRNode(hand);
            if (!input.isValid || (input.TryGetFeatureValue(CommonUsages.isTracked,out bool tracked) && !tracked))
                return false;
            return input.TryGetFeatureValue(CommonUsages.gripButton,out bool pressed) ? pressed :
                input.TryGetFeatureValue(CommonUsages.grip,out float strength) && strength>=.62f;
        }

        internal void TickRehearsal()
        {
            if (repeat != null && !Rehearsing) EndRehearsal();
            if (repeat == null)
            {
                DemonstrateCorrection();
                return;
            }
            if (PracticeInput.Down(KeyCode.Escape)) { EndRehearsal(); return; }
            if (Application.isFocused && !Paused)
            {
                bool pressed=VRInteractionManager.Active
                    ? Gripping(XRNode.LeftHand) || Gripping(XRNode.RightHand)
                    : PracticeInput.Held(KeyCode.Space) || PracticeInput.MouseHeld(1);
                repeat.Sample(pressed,Time.unscaledDeltaTime);
            }
            UpdateMotionPanel();
        }

        // Only the visible glove is mounted. It has no collider, input, sound or
        // treatment capability. It follows the animated site, never the camera.
        Transform demoHand;
        ResponderHand demonstration;
        Material demoInk;
        TreatmentTarget demoSite;
        Transform equipmentPoint;
        bool liftingCap;
        TreatmentManager demoKit;
        Encounter watchedRun;
        int readRecords;
        float demoAge;
        string demoAction;

        void OnDestroy()
        {
            if (demoInk) Destroy(demoInk);
        }

        void DemonstrateCorrection()
        {
            if (watchedRun!=encounter)
            {
                watchedRun=encounter;
                readRecords=0;
                demoSite=null; equipmentPoint=null;
            }
            if (session && encounter!=null && !Assessment && !encounter.certification &&
                !session.Presenting && !session.dashboard && !Suspended && EmergencyActive && !encounter.Finished &&
                !SelectingPatient && !SelectingCondition && encounter.SelectedPatient==0)
            {
                // Existing ROOK feedback explains the mistake. Never trigger another
                // decision, synthesize an input, or reset a live tool to play a demo.
                while (readRecords<encounter.events.Count)
                {
                    var record=encounter.events[readRecords++];
                    if (!record.scored) continue;
                    demoSite=null; equipmentPoint=null;
                    if (record.correct || record.kind is not (ActionKind.Technique or ActionKind.Treatment) ||
                        elapsed-record.seconds>1f) continue;
                    var skill=MotionAction(record.action);
                    if (skill==null || encounter.Evaluate(skill)!=CareDecision.Recorded)
                        skill=MotionAction(encounter.NextAction);
                    if (skill==null || encounter.Evaluate(skill)!=CareDecision.Recorded ||
                        !TryGetComponent(out demoKit)) continue;
                    // Before a tool is ready, point to its actual grip rather
                    // than suggesting premature contact with the patient.
                    var lesson=demoKit.Demonstrate(encounter,false);
                    liftingCap=skill=="epinephrine" && lesson.Clip=="epinephrine";
                    if (liftingCap)
                    {
                        if (demoKit.held && demoKit.held.Art) equipmentPoint=demoKit.held.Art.CapGrip;
                    }
                    else if (skill=="preserve")
                    {
                        if (lesson.Clip=="preserve" && lesson.Index<2)
                            equipmentPoint=demoKit.RecoveryPivot(lesson.Index==0 ?
                                RecoveryPractice.Handle.Cloth : RecoveryPractice.Handle.Seal);
                    }
                    else demoSite=demoKit.SiteFor(0,skill);
                    demoAction=skill;
                    demoAge=0;
                }
                bool atTool=equipmentPoint && equipmentPoint.gameObject.activeInHierarchy &&
                    demoKit && demoKit.held && demoKit.held.actionId==demoAction;
                if ((atTool || demoSite && demoSite.isActiveAndEnabled) &&
                    (demoAge+=Mathf.Min(Time.unscaledDeltaTime,.1f))<2.25f &&
                    encounter.Evaluate(demoAction)==CareDecision.Recorded && ShowDemoHand()) return;
            }
            if (encounter!=null) readRecords=encounter.events.Count;
            if (demoHand && demoHand.gameObject.activeSelf) demoHand.gameObject.SetActive(false);
            demoSite=null; equipmentPoint=null;
        }

        bool ShowDemoHand()
        {
            if (!demoHand)
            {
                var shader=Shader.Find("FIRST180/World lettering");
                if (!shader || (!shader.isSupported &&
                    SystemInfo.graphicsDeviceType!=UnityEngine.Rendering.GraphicsDeviceType.Null)) return false;
                demoHand=new GameObject("ROOK  •  hand placement").transform;
                demoHand.SetParent(transform,false);
                demonstration=ResponderHand.Mount(demoHand,false);
                if (!demonstration) { demoHand.gameObject.SetActive(false); return false; }
                demoInk=new Material(shader) { name="ROOK translucent glove" };
                demonstration.GetComponentInChildren<SkinnedMeshRenderer>().sharedMaterial=demoInk;
            }
            if (!demonstration || !demoKit) return false;
            demoHand.gameObject.SetActive(true);
            string gesture=equipmentPoint ? "pinch" : demoAction switch
            {
                "pressure" => "press",
                "tourniquet" => "pinch",
                _ => demoAction
            };
            demonstration.Pose(1,0,gesture,false,.2f);
            // A single approach and withdrawal, never a cyclic tempo cue.
            float move=session.reducedMotion ? 1 : Mathf.SmoothStep(0,1,Mathf.Min(demoAge/.65f,(2.25f-demoAge)/.65f));
            float opacity=session.reducedMotion ? 1 : Mathf.Clamp01(Mathf.Min(demoAge,2.25f-demoAge)*5f);
            demoInk.color=new Color(.34f,.95f,.86f,.37f*opacity);
            Vector3 origin=equipmentPoint ? equipmentPoint.position : demoSite.transform.position;
            Vector3 normal=equipmentPoint ? (liftingCap ? -demoKit.held.transform.forward : Vector3.up) :
                demoKit.Outward(demoSite).normalized;
            if (demoAction=="tourniquet" && CastStage)
            {
                var actor=CastStage.ActorFor(patients[0].transform);
                if (actor && actor.BandNormal.sqrMagnitude>.5f) normal=actor.BandNormal;
                var band=actor ? actor.AppliedBand : null;
                if (band && demoKit.band.Attached && band.Windlass)
                    origin=demoKit.band.Phase switch
                    {
                        BandPractice.Step.Pull=>band.StrapTip,
                        BandPractice.Step.Clip=>band.ClipPoint,
                        _=>band.Windlass.position
                    };
            }
            if (normal.sqrMagnitude<.5f) return false;
            Vector3 up=Mathf.Abs(normal.y)>.95f ? Vector3.forward : Vector3.up;
            Quaternion basis=Quaternion.LookRotation(-normal,up);
            float reach=liftingCap ? Mathf.SmoothStep(.005f,.065f,session.reducedMotion ? 0 : demoAge/1.5f) :
                Mathf.Lerp(.16f,equipmentPoint ? .014f : .038f,move);
            Vector3 position=origin+normal*reach;
            if (demoAction=="thrusts") position-=Vector3.up*(1-move)*.065f;
            demoHand.SetPositionAndRotation(position,basis);
            Transform anchor=equipmentPoint || demoAction=="tourniquet" ? demonstration.Pinch :
                demoAction=="epinephrine" ? demonstration.ToolAnchor : demonstration.Palm;
            demoHand.position+=position-anchor.position;
            return true;
        }
    }
}
