#if UNITY_EDITOR
using System;
using System.Linq;
using UnityEngine;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace First180.Practice
{
    public partial class PracticeSession
    {
        // Both Editor harnesses own an independent session while exercising the
        // actual load/record methods. Dispose also runs when a nested check fails.
        public sealed class VerificationScope : IDisposable
        {
            Action restore;
            public VerificationScope(PracticeSession session)
            {
                if (!session || session.testMode || session.Presenting)
                    throw new InvalidOperationException("Another verification session is active or the session is missing.");
                var originalBest=session.best;
                var originalOrder=session.order;
                var originalResults=session.results.ToArray();
                var originalDirector=session.director;
                var status=session.exportStatus;
                int pending=session.pendingId, round=session.round;
                bool exam=session.certification, dashboard=session.dashboard, mute=session.muted;
                bool hadReturn=session.hasHubReturn;
                Vector3 returnAt=session.hubReturnPosition;
                float returnYaw=session.hubReturnYaw;
                int returnScenario=session.hubReturnScenario;
                bool returnLatched=session.hubReturnLatched;
                var originalWing=session.wing;
                int wingMask=originalWing.Mask;
                int wingLatest=session.latestWingNote;
                float wingUntil=session.wingNoticeUntil;
                float scale=Time.timeScale;
                bool background=Application.runInBackground;
                var random=UnityEngine.Random.state;
                restore=() =>
                {
                    Time.timeScale=scale;
                    Application.runInBackground=background;
                    UnityEngine.Random.state=random;
                    if (!session) return;
                    session.best=originalBest;
                    session.order=originalOrder;
                    session.results.Clear();
                    session.results.AddRange(originalResults);
                    session.director=originalDirector;
                    session.pendingId=pending;
                    session.round=round;
                    session.certification=exam;
                    session.dashboard=dashboard;
                    session.muted=mute;
                    session.exportStatus=status;
                    session.hasHubReturn=hadReturn;
                    session.hubReturnPosition=returnAt;
                    session.hubReturnYaw=returnYaw;
                    session.hubReturnScenario=returnScenario;
                    session.hubReturnLatched=returnLatched;
                    session.wing=originalWing;
                    session.wing.Restore(wingMask);
                    session.latestWingNote=wingLatest;
                    session.wingNoticeUntil=wingUntil;
                    session.testMode=false;
                };
                var freshDirector=new EmergencyDirector();
                session.best=new int[5];
                session.testMode=true;
                session.director=freshDirector;
                session.order=null;
                session.results.Clear();
                session.wing=new FieldWingProgress();
                session.latestWingNote=-1;
                session.wingNoticeUntil=0f;
                session.hasHubReturn=false;
                session.hubReturnScenario=-1;
                session.hubReturnLatched=false;
            }

            public void Dispose()
            {
                restore?.Invoke();
                restore=null;
            }
        }
    }

    // Uses the live board, room, tools and the same button/grip dispatch as the XR controllers.
    public static class PracticeSpatialQa
    {
        public static System.Collections.IEnumerator Survey(PracticeRoom room,TreatmentManager care,Action<bool,string> check)
        {
            int who=room.encounter.SelectedPatient;
            bool first=!room.encounter.Has("safety");
            float deadline=Time.realtimeSinceStartup+4;
            while(!room.SurroundingsVisible && Time.realtimeSinceStartup<deadline) yield return null;
            Approach(room.patients[who].transform);
            if(first && !room.Talk.HasConsent(who))
                room.Talk.Dispatch(VoiceCommand.RequestConsent,room.Talk.Patient(who));
            check(room.Talk.HasConsent(who),"Only an actual reply can give permission");
            const float step=1f/90f;
            var eye=Camera.main.transform;
            void Look(Vector3 direction)
            {
                for(int i=0;i<37;++i) care.Point(new Ray(eye.position,direction.normalized),null,true,step);
            }
            void Release() => care.Point(new Ray(eye.position,eye.forward),null,false,step);
            if(first)
            {
                Look(Quaternion.AngleAxis(30f,Vector3.up)*eye.forward);
                Look(Quaternion.AngleAxis(-30f,Vector3.up)*eye.forward);
                Release();
                check(care.HasSurvey,"Scene sweep reached both sides of the patient");
            }
            Look(care.ReferencePoint(who,CheckArea.Face)-eye.position);
            check(!room.encounter.Has(first?"safety":"monitor"),"One observation does not complete the check");
            Look(care.ReferencePoint(who,CheckArea.Chest)-eye.position);
            if (!first && room.encounter.Has("pressure"))
                Look(care.ReferencePoint(who,CheckArea.Dressing)-eye.position);
            Release();
            check(room.encounter.Has(first?"safety":"monitor"),"Live observations completed in order");
        }

        public static System.Collections.IEnumerator ConfirmHandset(PracticeRoom room,Action<bool,string> check)
        {
            var talk=room.Talk;
            check(talk && talk.ControlsOpen && talk.dial.Open && !room.encounter.Has("call"),
                "Taking the handset only opens the local practice keypad");
            if (!talk || !talk.dial.Open) yield break;
            talk.Keypad(9); talk.Keypad(1); talk.Keypad(1); talk.Keypad(11);
            check(talk.dial.Page==PracticeDial.Mode.ShareLocation && !room.encounter.Has("call"),
                "The simulation requires location confirmation");
            talk.Keypad(11);
            check(!talk.ControlsOpen && talk.WaitingForCall && !room.encounter.Has("call"),
                "Connecting is not the same as connected");
            float deadline=Time.realtimeSinceStartup+6;
            while(!room.encounter.Has("call") && Time.realtimeSinceStartup<deadline) yield return null;
            check(room.encounter.Has("call"),"One confirmed simulated call");
        }

        public static void TriggerInspect(RaycastHit hit)
        {
            var rig = Object.FindAnyObjectByType<VRInteractionManager>();
            rig.ApplyHand(1, rig.rightHand, hit.collider, hit.distance, true, true, false, false, false);
        }
        public static void Approach(Transform person)
        {
            var eye = Camera.main.transform;
            Vector3 subject = person.position + Vector3.up * 1.2f;
            eye.position = subject + new Vector3(0, .35f, -.95f);
            eye.LookAt(subject);
            Physics.SyncTransforms();
        }
        public static System.Collections.IEnumerator ExerciseAirway(PracticeRoom room,TreatmentManager care,
            TreatmentTarget target,Action<bool,string> check)
        {
            bool abdominal=care.held.actionId=="thrusts";
            AirwayPosition(room,abdominal);
            var actor=room.CastStage?room.CastStage.ActorFor(room.patients[0].transform):null;
            care.Use(target,false,1f/90f,true);
            care.Use(target,false,1f/90f);
            check(care.SupportEngaged,"Deliberate support from the correct side");
            float deadline=Time.realtimeSinceStartup+3f;
            while (actor && (abdominal ? actor.DinerBend>=.10f : actor.DinerBend<=.90f)
                && Time.realtimeSinceStartup<deadline) yield return null;
            check(!actor || (abdominal ? actor.DinerBend<.10f : actor.DinerBend>.90f),"Diner posture settled");
            PracticeProcedureQa.Exercise(care,target);
            Approach(room.patients[0].transform);
        }

        internal static void AirwayPosition(PracticeRoom room,bool abdominal)
        {
            var person=room.patients[0].transform;
            var actor=room.CastStage ? room.CastStage.ActorFor(person) : null;
            var forward=actor ? actor.Facing : -person.forward;
            var eye=Camera.main.transform;
            var offset=abdominal ? -.85f*forward : -.47f*forward + .78f*Vector3.Cross(Vector3.up,forward);
            eye.position=person.position+offset+Vector3.up*1.52f;
            eye.LookAt(person.position+Vector3.up*1.08f);
            Physics.SyncTransforms();
        }
        public static bool OpenPersonalDevice(TreatmentManager care)
        {
            if (!care || !care.HasPersonalDevice || !care.ZipTarget) return false;
            var pull=care.ZipTarget;
            var eye=Camera.main.transform;
            eye.position=pull.position-pull.forward*.74f+Vector3.up*.36f;
            eye.LookAt(pull.position);
            Physics.SyncTransforms();
            if (!care.PointPocket(new Ray(eye.position,eye.forward),true,eye,out _)) return false;
            for(int i=0;i<72;++i) care.AdvancePouch(1f/90f);
            return care.PocketOpen && care.PersonalTrainer.Accessible;
        }

        // The scenario can safely end without a delivered package in ordinary
        // play. A test explicitly exercising packing must still fail if it was skipped.
        public static TreatmentTool RequiredRecoveryTool(PracticeRoom room,TreatmentManager care)
        {
            if (!room.encounter.Has("tourniquet"))
                throw new InvalidOperationException("Workshop packing requires a secured band before delivery.");
            if (!room.encounter.RecoveryRequired)
                throw new InvalidOperationException(room.encounter.events.Exists(e=>e.action=="recovery_unavailable")
                    ? "Workshop packing was blocked. No safe placement was available for the recovery table."
                    : "Workshop packing was requested outside the recovery branch.");
            var tool=care.RecoveryHandle;
            if (!care.RecoveryStation || !care.RecoveryStation.Valid || !tool || !tool.StationGrip ||
                tool.actionId!="preserve" || !care.AvailableTool(tool))
                throw new InvalidOperationException("Workshop packing requires a valid delivered table and an accessible station handle.");
            return tool;
        }

        public static void AtRecoveryTable(TreatmentManager care)
        {
            if (!care || !care.RecoveryStation) return;
            Transform seat=care.RecoveryStation.transform;
            Transform eye=Camera.main.transform;
            eye.position=seat.TransformPoint(new Vector3(-.187f,.645f,-.68f));
            eye.LookAt(seat.TransformPoint(new Vector3(-.187f,.075f,0)));
            Physics.SyncTransforms();
        }

        static bool AttachedTo(TreatmentTool item,Transform hand)
        {
            if (!hand || !item || !item.Held) return false;
            var glove=hand.GetComponentInChildren<ResponderHand>(true);
            if (!glove || !glove.Valid || !item.Art) return item.transform.parent==hand;
            return item.Glove==glove && glove.ToolAnchor && glove.ToolAnchor.IsChildOf(hand) &&
                item.transform.parent==glove.ToolAnchor;
        }

        public static void CheckCarousel(PracticeRoom room, TreatmentManager care, Action<bool,string> check)
        {
            var rig=Object.FindAnyObjectByType<VRInteractionManager>();
            var panel=room.GetComponent<SpatialPanel>();
            var focus=room.focusCare;
            panel.RefreshPanel(true);
            panel.Recenter();
            var target=Button(panel,"Supply 1");
            check(target && target.Available && focus.Browsing, "Spatial carousel has a visible centre slot");
            var surface=(RectTransform)target.transform;
            var hand=rig.rightHand;
            var position=hand.position;
            var rotation=hand.rotation;
            try
            {
                var centre=surface.TransformPoint(surface.rect.center);
                hand.SetPositionAndRotation(centre-surface.forward*.52f, surface.rotation);
                int before=focus.DisplaySlot(0);
                target.Invoke();
                check(!care.held, "Trigger over the preview cannot equip a medical tool");
                check(panel.BrowseSupplies(1,hand,Vector2.right,false),
                    "A tilt at the preview belongs to the carousel");
                int after=focus.DisplaySlot(0);
                check(after>=0 && (focus.DisplaySlot(1)<0 || after!=before) &&
                    panel.BrowseSupplies(1,hand,Vector2.right,false) && focus.DisplaySlot(0)==after,
                    "Holding a tilt cannot skip supplies");
                check(!panel.BrowseSupplies(1,hand,Vector2.zero,false) &&
                    panel.BrowseSupplies(1,hand,Vector2.left,false) && focus.DisplaySlot(0)==before,
                    "Neutral rearms the stick and left tilt returns to the first tool");
                panel.BrowseSupplies(1,hand,Vector2.zero,false);
                check(panel.GripPose(target, hand) && care.held && !care.held.Desktop &&
                    !focus.Browsing && !target.gameObject.activeSelf, "A grip transfers the real item and hides supply hits");
                care.Release();
            }
            finally
            {
                hand.SetPositionAndRotation(position,rotation);
                panel.RefreshPanel(VRInteractionManager.Active);
            }
        }

        public static void CheckHandRow(PracticeRoom room, TreatmentManager care, Action<bool,string> check)
        {
            var rig=Object.FindAnyObjectByType<VRInteractionManager>();
            var panel=room.GetComponent<SpatialPanel>();
            int score=room.encounter.Step, errors=room.encounter.Mistakes;
            panel.RefreshPanel(true);
            var details=Button(panel,"Care details");
            check(details && details.Available,"Care starts with an accessible compact panel");
            if (details) details.Invoke();
            panel.RefreshPanel(true);
            var collapse=Button(panel,"Compact care");
            check(collapse && Button(panel,"View patient record"),"Details opens the full record controls");
            if (collapse) collapse.Invoke();
            panel.RefreshPanel(true);
            check(Button(panel,"Care details") && room.encounter.Step==score && room.encounter.Mistakes==errors,
                "Returning to compact care preserves the attempt");
            for (int i=0; i<TreatmentManager.HandActionCount; ++i)
            {
                panel.RefreshPanel(true);
                var choose=Button(panel,"Hand poses");
                check(choose && choose.Available,"An empty hand can be posed in any room");
                choose.Invoke();
                var key=Button(panel,"Grip "+TreatmentManager.HandLabel(i));
                check(key && key.Available,"Pose "+i+" appears on demand");
                key.Invoke();
                check(!care.held,"Trigger alone cannot equip the rehearsal hand");
                var hand=i%2==0 ? rig.leftHand : rig.rightHand;
                check(panel.GripPose(key,hand) && care.held && care.held.Gesture && AttachedTo(care.held,hand),
                      "Pose is attached to the selected physical hand");
                var held=care.held;
                care.Release();
                check(!held.gameObject.activeSelf && room.encounter.Step==score && room.encounter.Mistakes==errors,
                      "Returning the empty hand leaves no model or automatic credit");
            }
            panel.RefreshPanel(VRInteractionManager.Active);
        }

        public static System.Collections.IEnumerator CheckCase(PracticeRoom room,Action<bool,string> check)
        {
            var rig=Object.FindAnyObjectByType<VRInteractionManager>();
            var panel=room.GetComponent<SpatialPanel>();
            var care=room.GetComponent<TreatmentManager>();
            var tools=Object.FindObjectsByType<TreatmentTool>().Where(t=>t.Accessible).ToArray();
            if (!rig || !rig.leftHand || !rig.rightHand || !panel || !care || tools.Length<2)
                throw new InvalidOperationException("The two-hand check needs both controller anchors, a panel and two accessible tools.");
            var first=tools[0];
            var firstCollider=first.GetComponentInChildren<Collider>();
            var secondCollider=tools[1].GetComponentInChildren<Collider>();
            if (!firstCollider || !secondCollider)
                throw new InvalidOperationException("The two-hand check requires two equipment colliders.");

            rig.ApplyHand(0,rig.leftHand,firstCollider,1,false,false,true,true,false);
            rig.ApplyHand(1,rig.rightHand,secondCollider,1,false,false,true,true,false);
            check(care.held==first && AttachedTo(first,rig.leftHand),"Opposite grip keeps the original hand and equipment");
            rig.ApplyHand(0,rig.leftHand,null,0,false,false,false,false,false);
            check(!care.held && !first.Held,"Original hand can return its tool after the other hand tries to grab");
            for (int index=0;index<2;index++)
            {
                // A settings press consumes the current frame for both hands.
                // Release the first hand before testing the next pause episode.
                if (index!=0) yield return null;
                var hand=index==0?rig.leftHand:rig.rightHand;
                rig.ApplyHand(index,hand,firstCollider,1,false,false,true,true,false);
                room.TogglePause();
                panel.RefreshPanel(true);
                var resume=Button(panel,"Resume");
                if (resume)
                {
                    var slot=(RectTransform)resume.transform;
                    var center=slot.TransformPoint(slot.rect.center);
                    var from=Camera.main.transform.position;
                    var direct=panel.PointControl(index,new Ray(from,center-from),out var point);
                    check(direct==resume && Vector3.Distance(center,point)<.005f,"Personal pause target selected directly through room geometry");
                    panel.HideCursor(index);
                }
                check(resume && resume.Available,"Pause has a selectable spatial Resume button");
                if(resume) rig.ApplyHand(index,hand,resume.GetComponent<Collider>(),1,true,true,true,false,true);
                check(!room.Paused && care.held==first && AttachedTo(first,hand),
                    "Paused hand "+index+" selects Resume while still gripping equipment");
                if(room.Paused) room.TogglePause();
                rig.ApplyHand(index,hand,null,0,false,false,false,false,false);
                rig.ApplyHand(index,hand,firstCollider,1,false,false,true,true,true);
                check(!care.held,"Modal spatial input blocks world pickup for hand "+index);
            }
            room.BeginEmergency();
            var audio=room.GetComponents<AudioSource>().Concat(room.patients[0].GetComponentsInChildren<AudioSource>()).ToArray();
            check(audio.Where(source=>source.clip).All(source=>
                    !UnityEditor.AssetDatabase.GetAssetPath(source.clip).Contains("/PracticeVoice/")),
                  "ROOK instruction dispatch does not assign a voice clip");
            check(audio.Any(source=>source.clip && source.loop && source.spatialBlend==1f &&
                    source.gameObject.name=="Patient breathing" &&
                    (source.clip.name=="Procedural breathing" || source.clip.name.StartsWith("breath_",StringComparison.Ordinal))) &&
                  audio.Any(source=>source.clip && source.loop && source.spatialBlend==0 &&
                    (UnityEditor.AssetDatabase.GetAssetPath(source.clip).Contains("/LocationSound/") ||
                    source.clip.name=="room_"+CueDirectory.Place(room.scenarioId))),
                  "Breathing and room ambience remain configured during caption-only guidance");
            panel.RefreshPanel(true);
            var prioritize=Button(panel,"Prioritize inspected patient");
            check(prioritize && !prioritize.Available,"Spatial triage requires inspection before prioritization");
            for (int slot=0;slot<3;slot++)
            {
                var inspect=Button(panel,"Inspect patient "+(char)('A'+slot));
                Approach(room.patients[room.PatientInSlot(slot)].transform);
                panel.RefreshPanel(true);
                if (inspect)
                {
                    var site=(RectTransform)inspect.transform;
                    var from=Camera.main.transform.position;
                    var saved=Camera.main.transform.rotation;
                    // A user can recall the side board at the patient's side.
                    panel.Recenter();
                    var centre=site.TransformPoint(site.rect.center);
                    check(panel.SideControl(0,new Ray(from,centre-from),out var pressed,out var at) &&
                        pressed==inspect && Vector3.Distance(centre,at)<.005f && Camera.main.transform.rotation==saved,
                        "Live bedside card uses its own plane without rotating the user");
                    panel.HideCursor(0);
                    rig.ApplyHand(1,rig.rightHand,inspect.GetComponent<Collider>(),1,true,true,false,false,false);
                }
                check(inspect && room.inspected==room.PatientInSlot(slot) && prioritize && prioritize.Available,
                      "Spatial inspection selects the displayed A/B/C slot "+slot);
                string expected="Patient "+(char)('A'+slot)+"  ·  inspected";
                var labels=panel.GetComponentsInChildren<Text>();
                check(room.PatientPanelIdentity==expected && labels.Any(label=>label.text==expected)
                      && room.observation.Length>0 && labels.Any(label=>label.text.Contains(room.observation)),
                      "Desktop and spatial patient records agree with inspected person and findings: "+(char)('A'+slot));
            }
            room.inspected=-1;
            room.observation="";
            panel.RefreshPanel(VRInteractionManager.Active);
        }

        public static void CheckDashboard(PracticeRoom room,Action<bool,string> check)
        {
            var session=PracticeSession.Get();
            var panel=room.GetComponent<SpatialPanel>();
            var rig=Object.FindAnyObjectByType<VRInteractionManager>();
            panel.RefreshPanel(true);
            var screen=panel.GetComponentsInChildren<RectTransform>().FirstOrDefault(t=>t.name=="Results");
            var mount=panel.transform.Find(ReviewStudio.Group+"/"+ReviewStudio.Screen);
            check(screen && mount && Vector3.Distance(screen.position,mount.position-ReviewStudio.CanvasGap*mount.forward)<.001f &&
                Mathf.Abs(screen.rect.width*screen.lossyScale.x-ReviewStudio.Width)<.001f &&
                Mathf.Abs(screen.rect.height*screen.lossyScale.y-ReviewStudio.Height)<.001f,
                "Scored review board fits the installed adjustable display");
            var total=ReviewTotals.Read(session.results,true);
            var texts=panel.GetComponentsInChildren<Text>();
            check(texts.Any(t=>t.name=="Overall" && t.text==total.overall+"%") &&
                texts.Any(t=>t.name=="Assessment result" && t.text==(total.practicePass?"CERTIFIED":"NOT CERTIFIED")),
                "Summary shows actual practice eligibility and score");
            void CheckHits()
            {
                foreach(var control in panel.GetComponentsInChildren<SpatialButton>())
                {
                    var rect=(RectTransform)control.transform;
                    var center=rect.TransformPoint(rect.rect.center);
                    for(int hand=0;hand<2;hand++)
                    {
                        var from=Camera.main.transform.TransformPoint(hand==0?-.19f:.19f,-.19f,.24f);
                        var hit=panel.PointControl(hand,new Ray(from,center-from),out var at);
                        check(hit==control && Vector3.Distance(at,center)<.002f,"Both rays reach "+control.name);
                        panel.HideCursor(hand);
                    }
                }
            }
            CheckHits();
            for(int page=0;page<session.results.Count;page++)
            {
                var next=Button(panel,page==0?"Review first case":"Review next case");
                check(next,"Spatial analytics page navigation "+(page+1));
                if(!next) break;
                rig.ApplyHand(0,rig.leftHand,next.GetComponent<Collider>(),1,true,true,false,false,true);
                var logo=panel.GetComponentsInChildren<RawImage>().FirstOrDefault(image=>image.name=="PULSE");
                check(logo && logo.texture && logo.texture.name=="PulseWordmark" && !logo.raycastTarget,
                      "PULSE wordmark is visible on the spatial results board and passes through pointer input");
                var labels=panel.GetComponentsInChildren<Text>();
                var score=session.results[page];
                check(labels.Any(t=>t.text==ScenarioCatalog.All[score.scenario].title)
                      && labels.Any(t=>t.name=="Diagnosis value" && t.text==score.diagnosis+"%")
                      && labels.Any(t=>t.name=="Treatment quality value" && t.text==score.quality+"%")
                      && labels.Any(t=>t.name=="First response value" && t.text==CaseMetrics.Time(score.firstActionSeconds))
                      && labels.Any(t=>t.name=="First intervention value" && t.text==CaseMetrics.Time(score.firstInterventionSeconds)),
                      "Spatial analytics page reports the recorded case and metrics for "+score.scenario);
                check(labels.All(t=>t.rectTransform.rect.width>0 && t.resizeTextForBestFit),
                      "Spatial page has bounded, fit-to-width text "+(page+1));
                CheckHits();
                var journal=Button(panel,"Incident timeline");
                check(journal,"Timeline available");
                if (journal)
                {
                    journal.Invoke();
                    CheckHits();
                    var full=Button(panel,"Full log");
                    check(full,"Can open every event from the case");
                    if (full) full.Invoke();
                    check(panel.GetComponentsInChildren<Text>().Any(t=>t.name=="Entry 0" &&
                        t.text==new IncidentReview(score).all[0].label),"The timeline opens at the actual first event");
                    var details=Button(panel,"Case details");
                    check(details,"Timeline returns to the same case");
                    if (details) details.Invoke();
                }
            }
            var summary=Button(panel,"Back to summary");
            if(summary) rig.ApplyHand(1,rig.rightHand,summary.GetComponent<Collider>(),1,true,true,false,false,true);
            check(summary && Button(panel,"Review first case"),"Right-hand trigger returns from the last case to the spatial summary");
            panel.RefreshPanel(VRInteractionManager.Active);
        }

        static SpatialButton Button(SpatialPanel panel,string label) =>
            panel.GetComponentsInChildren<SpatialButton>().FirstOrDefault(button=>button.name==label);
    }
}
#endif
