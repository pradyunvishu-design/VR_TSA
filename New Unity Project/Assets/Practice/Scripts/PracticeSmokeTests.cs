#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    // Editor-only integration harness. Never writes the learner's scores.
    public class PracticeSmokeTests : MonoBehaviour
    {
        bool ownsHost, documentCorrection;
        readonly List<string> checks=new List<string>();bool failed;
        readonly Stack<IEnumerator> pending=new Stack<IEnumerator>();
        PracticeSession.VerificationScope isolation;
        void Check(bool value,string message){if(!value){failed=true;Debug.LogError("SMOKE_FAILED="+message);}checks.Add((value?"PASS ":"FAIL ")+message);}
        void Require(bool value,string message)
        {
            if (!value) throw new InvalidOperationException("Required for smoke test: "+message);
            Check(value,message);
        }

        // Own nested checks so their exceptions go through the same failure and
        // cleanup path. Give real waits, including fixed updates, back to Unity.
        bool Advance(out object wait)
        {
            wait=null;
            while (pending.Count>0)
            {
                var step=pending.Peek();
                if (!step.MoveNext())
                {
                    (pending.Pop() as IDisposable)?.Dispose();
                    continue;
                }
                var current=step.Current;
                if (current is IEnumerator nested)
                {
                    if (pending.Count>32) throw new InvalidOperationException("Recursive smoke check");
                    pending.Push(nested);
                    continue;
                }
                wait=current;
                return true;
            }
            return false;
        }

        void Restore()
        {
            while (pending.Count>0)
            {
                try { (pending.Pop() as IDisposable)?.Dispose(); }
                catch (Exception error) { Check(false,"Smoke cleanup failed: "+error.Message); }
            }
            isolation?.Dispose();
            isolation=null;
        }

        void OnDisable() => Interrupt();

        void Interrupt()
        {
            if (isolation==null) return;
            Check(false,"Smoke test interrupted");
            Restore();
            Debug.LogError("PRACTICE_RUNTIME_SMOKE=FAIL (interrupted)");
            if (UnityEditor.EditorApplication.isPlaying) UnityEditor.EditorApplication.isPlaying=false;
        }

        static bool Reject(string reason)
        {
            Debug.LogError("PRACTICE_RUNTIME_SMOKE=FAIL ("+reason+")");
            return false;
        }

        static bool IdleHub(out PracticeSession session)
        {
            session=PracticeSession.Instance;
            if (!UnityEditor.EditorApplication.isPlaying || !UnityEditor.EditorApplication.isPlayingOrWillChangePlaymode)
                return Reject("Start Play Mode in TrainingHub before running the test.");
            if (UnityEditor.EditorApplication.isPaused || Time.timeScale!=1f)
                return Reject("Resume Play Mode at normal speed before running the test.");
            if (!session || !session.isActiveAndEnabled)
                return Reject("TrainingHub has no active practice session.");
            if (session.testMode || session.Presenting || session.certification || session.dashboard)
                return Reject("Requires one idle session outside verification, recording, certification and results.");
            if (session.loading || session.pendingId!=-1)
                return Reject("Return to TrainingHub and wait for the gallery to finish loading.");
            var scene=SceneManager.GetActiveScene();
            var rooms=FindObjectsByType<PracticeRoom>();
            if (!scene.isLoaded || scene.name!=ScenarioCatalog.Hub || rooms.Length!=1 ||
                !rooms[0].isActiveAndEnabled || rooms[0].gameObject.scene!=scene || rooms[0].scenarioId!=-1)
                return Reject("Run only from TrainingHub with no other practice room open.");
            if (rooms[0].Paused) return Reject("Resume the paused TrainingHub before running the test.");
            var lobby=session.loadingHub;
            if (!lobby || !lobby.isActiveAndEnabled || lobby.gameObject!=rooms[0].gameObject ||
                !lobby.Ready || !SceneManager.GetSceneByName("FIRST180_Lobby").isLoaded)
                return Reject("The TrainingHub gallery is unavailable or not ready.");
            return true;
        }

        public static bool TryQueue(bool capture)
        {
            if (!IdleHub(out _)) return false;
            if (FindAnyObjectByType<PracticeSmokeTests>()) return Reject("A smoke test is already queued.");
            var runner=new GameObject("Editor-only integration tests").AddComponent<PracticeSmokeTests>();
            runner.ownsHost=true;
            runner.documentCorrection=capture;
            return true;
        }

        void WriteChecks()
        {
            // Keep historical documentation and previous attempts immutable.
            var output=Path.GetFullPath(Path.Combine(Application.dataPath,"../../output"));
            var directory=Path.Combine(output,"practice-verification");
            foreach (var folder in new[]{output,directory})
            {
                Directory.CreateDirectory(folder);
                if ((File.GetAttributes(folder)&FileAttributes.ReparsePoint)!=0)
                    throw new IOException("Refusing to write smoke results through a linked folder.");
            }
            var now=DateTime.UtcNow;
            string name="runtime-verification-"+now.ToString("yyyyMMdd-HHmmssfff",System.Globalization.CultureInfo.InvariantCulture)
                +"Z-"+Guid.NewGuid().ToString("N")+".txt";
            string path=Path.Combine(directory,name);
            string writing=path+".pending";
            using (var stream=new FileStream(writing,FileMode.CreateNew,FileAccess.Write,FileShare.None))
            using (var writer=new StreamWriter(stream))
            {
                writer.WriteLine("UTC: "+now.ToString("o"));
                foreach (var line in checks) writer.WriteLine(line);
                writer.WriteLine("Hardware VR and manual controller gestures not tested.");
                writer.WriteLine("Editor automation: "+(failed?"FAIL":"PASS"));
            }
            File.Move(writing,path);
            Debug.Log("PRACTICE_RUNTIME_REPORT="+path);
        }

        IEnumerator Start()
        {
            if (!ownsHost)
            {
                Reject("Launch through the smoke checkpoint on a dedicated test object.");
                Destroy(this);
                yield break;
            }
            // The learner may have entered a case since the Editor command.
            if (!IdleHub(out var session))
            {
                Destroy(gameObject);
                yield break;
            }
            DontDestroyOnLoad(gameObject);
            var priorBest=session.best;
            isolation=new PracticeSession.VerificationScope(session);
            bool finished=false;
            try
            {
                Application.runInBackground=true;
                pending.Push(Exercise(session,priorBest));
                while (isolation!=null)
                {
                    object wait;
                    try { if (!Advance(out wait)) break; }
                    catch (Exception error)
                    {
                        Check(false,"Smoke test aborted: "+error.Message);
                        Debug.LogException(error);
                        break;
                    }
                    yield return wait;
                }
                if (isolation==null) yield break;
                finished=true;
            }
            finally
            {
                if (finished) Restore();
                else Interrupt();
            }
            try { WriteChecks(); }
            catch (Exception error) { Check(false,"Could not write smoke results: "+error.Message); }
            Debug.Log("PRACTICE_RUNTIME_SMOKE="+(failed?"FAIL":"PASS"));Destroy(gameObject);UnityEditor.EditorApplication.isPlaying=false;
        }

        IEnumerator Exercise(PracticeSession session,int[] priorBest)
        {
            yield return WaitForLoad(session);
            var initial=FindAnyObjectByType<PracticeRoom>();
            Require(initial && initial.scenarioId<0 && !initial.Paused && !session.dashboard,"Open, unpaused training hub");
            {
                Physics.SyncTransforms();
                var lobbyLinks=FindAnyObjectByType<LobbyConnections>();
                var atlas=lobbyLinks ? lobbyLinks.GetComponent<WorldSignAtlas>() : null;
                Require(lobbyLinks && lobbyLinks.Ready && atlas && atlas.signs!=null,"Ready gallery and sign atlas");
                var signs=atlas.signs;
                Check(signs.Length>0 && signs.All(s=>s.font &&
                    s.GetComponent<MeshRenderer>().sharedMaterial.shader.name=="FIRST180/World lettering"),
                    "Gallery signs respect depth behind menus and use a valid font atlas");
                foreach(var piece in new[] {"Gallery Floor","Inset Floor","Tree Well","Soil Bed"})
                {
                    var go=GameObject.Find(piece);
                    var surface=go ? go.GetComponent<MeshCollider>() : null;
                    Check(surface && surface.bounds.size.y<.5f, "Gallery walking surface matches shallow visible geometry: "+piece);
                }
                CheckLobbyEnclosure();
                var hub = initial;
                var cast = hub.CastStage;
                Check(cast && cast.BoundCount == 5 &&
                    cast.Actors.Select(v => v.Member.name).Distinct().Count() == 5 &&
                    cast.Actors.All(v => v.Member.Adult && !v.Anchor.GetComponent<PracticePatient>()) &&
                    cast.BySlot(4).Seated && cast.BySlot(4).Anchor.Find("Field workbook"),
                    "Five distinct visitors on the gallery floor and rear bench");
                var gallery = GameObject.Find("PULSE - TRAINING LOBBY/" + GalleryDesign.Group + "/Gallery");
                Check(gallery && gallery.GetComponentsInChildren<Collider>(true).Length == 0 &&
                    gallery.GetComponentsInChildren<MeshRenderer>().Length >= 26,
                    "The decorative layer is aligned, loaded and adds no physics to the walking path");
                var lobby = UnityEngine.SceneManagement.SceneManager.GetSceneByName("FIRST180_Lobby");
                GalleryDesign.Apply(lobby);
                Check(gallery && gallery.transform.parent.childCount == 1 &&
                    gallery.transform.parent.parent.Cast<Transform>().Count(t => t.name == GalleryDesign.Group) == 1,
                    "The gallery mount is idempotent");
                yield return GalleryChecks.Run(hub, Check);
                yield return WingExplorationChecks(session, hub);
                var entries=FindObjectsByType<PracticePortal>().Where(p=>!p.certification && !p.returnToHub).ToArray();
                Require(entries.Select(p=>p.scenarioId).OrderBy(id=>id).SequenceEqual(Enumerable.Range(0,5)),
                    "All five distinct gallery exhibits are available for ray checks");
                foreach(var portal in entries)
                {
                    var exhibitFace=portal.transform.Find("Glass Face");
                    var eye=portal.transform.TransformPoint(new Vector3(0,1.65f,-3));
                    var aim=exhibitFace.position-eye;
                    Check(Physics.Raycast(eye,aim.normalized,out var hit,8,~0,QueryTriggerInteraction.Collide)
                        && hit.collider.GetComponentInParent<PracticePortal>()==portal,"World ray selects visible gallery exhibit "+portal.label);
                }
            }
            Require(!session.StartCertification(),"Certification locked without mastery");
            session.StartTraining(0);yield return LoadFinished();
            var wrongRoom=FindAnyObjectByType<PracticeRoom>();
            yield return ResponseKitChecks.Run(wrongRoom, Check);
            yield return PracticeSpatialQa.CheckCase(wrongRoom,Check);
            wrongRoom.BeginEmergency();PracticeSpatialQa.Approach(wrongRoom.patients[0].transform);
            wrongRoom.Inspect(0);wrongRoom.ChoosePatient(0);wrongRoom.Diagnose(0);
            wrongRoom.Inspect(2);
            Check(wrongRoom.inspected==0 && wrongRoom.observation==wrongRoom.Definition.symptoms,"Bystander inspection cannot replace selected patient findings during care");
            var wrongCare=wrongRoom.GetComponent<TreatmentManager>();
            var gloves=FindObjectsByType<TreatmentTool>().FirstOrDefault(t=>t.actionId=="safety" && t.Accessible);
            if (!gloves) throw new InvalidOperationException("Missing accessible gloves for the placement check.");
            wrongCare.Grab(gloves,Camera.main.transform);
            Require(wrongCare.held==gloves && gloves.Held,"Placement test begins with the safety equipment in hand");
            yield return PracticeSpatialQa.Survey(wrongRoom,wrongCare,Check);
            wrongCare.Release();
            Check(wrongRoom.encounter.Has("safety"),"Practice permission before wrong placement");
            if(wrongCare.HasPersonalDevice)
                Check(PracticeSpatialQa.OpenPersonalDevice(wrongCare),"Owner's pouch opens after permission");
            var wrongTool=FindObjectsByType<TreatmentTool>().FirstOrDefault(t=>t.actionId=="epinephrine" && t.Accessible);
            var wrongTarget=FindObjectsByType<TreatmentTarget>().FirstOrDefault(t=>t.patientId==0 && t.Accepts("monitor"));
            if (!wrongTool || !wrongTarget)
                throw new InvalidOperationException("The placement check requires the trainer and patient's observation site.");
            wrongCare.Grab(wrongTool,Camera.main.transform);
            wrongRoom.RepeatInstruction();
            yield return null;
            var lesson=wrongRoom.transform.Find("ROOK instructor display/Guidance/Live technique");
            Check(lesson && lesson.TryGetComponent<UnityEngine.UI.RawImage>(out var frame) && frame.isActiveAndEnabled &&
                !frame.raycastTarget && RookLessons.TryFrame("epinephrine",0,out var cap,out var sample) &&
                frame.texture == cap && frame.uvRect == sample,"Training shows how to grip this device");
            Require(wrongCare.held==wrongTool && wrongTool.Held && !wrongTarget.Accepts("epinephrine"),
                "The placement test uses the held trainer and a different body site");
            // Exercise drives the complete gesture synchronously. Compare before the
            // next game tick so time spent documenting ROOK cannot look like harm.
            var primary=wrongRoom.Primary;
            float before=primary.Course.Stability;
            PracticeProcedureQa.Exercise(wrongCare,wrongTarget);
            wrongCare.Release();
            Check(primary.Course.Stability==before && primary.stability==before && !primary.treated,
                "Wrong placement does not change patient stability or activate the trainer");
            yield return null;
            var instructor=wrongRoom.GetComponent<RookInstructor>();
            var robot=wrongRoom.GetComponent<PracticeAudio>().robot;
            Check(instructor && instructor.Companion && instructor.Companion.IsReady &&
                instructor.Response==RookGesture.Correct &&
                robot.GetComponentsInChildren<Collider>().All(c=>!c.enabled),
                "Wrong placement requests a silent, ray-transparent correction from the team rig");
            var display=wrongRoom.transform.Find("ROOK instructor display");
            var portrait=display ? display.GetComponentInChildren<UnityEngine.UI.RawImage>() : null;
            Check(display && display.GetComponent<Canvas>().enabled
                && portrait && portrait.texture && portrait.texture == Resources.Load<Texture2D>("RookAnimation")
                && portrait.uvRect.width < .125f && portrait.uvRect.height < .25f
                && display.GetComponentsInChildren<UnityEngine.UI.Text>().Any(t=>t.text.Contains("Incorrect placement")),
                "Animated ROOK card shows the placement correction");
            if(documentCorrection)
            {
                yield return new WaitForSeconds(.4f);
                Debug.Log("CAPTURE_TRAINING_CORRECTION_NOW");
                yield return new WaitForSeconds(7);
            }
            Check(wrongRoom.encounter.Mistakes==1 && wrongRoom.encounter.Step==1 && !wrongRoom.encounter.Has("epinephrine"),"Wrong anatomical placement penalized without advancing");
            wrongRoom.Complete(true);Check(wrongRoom.result.score<100 && wrongRoom.result.criticalMistakes==0,"Technique error prevents mastery without counting as harm");
            for(int i=0;i<5;i++)
            {
                session.StartTraining(i);yield return LoadFinished();
                yield return ScoutWalk(i);
                yield return CompleteCase(i);
                Check(session.best[i]==100,"Perfect equipment-based training saves transient mastery: "+i);
            }
            // A finished training case keeps its labelled return door usable via
            // the same walk-in volume that E/click and XR trigger already use.
            var debriefRoom=FindAnyObjectByType<PracticeRoom>();
            var debriefExit=FindObjectsByType<PracticePortal>().FirstOrDefault(p=>p.returnToHub);
            var debriefTrigger=debriefExit ? debriefExit.GetComponentInChildren<PortalEntryTrigger>(true) : null;
            var debriefPlayer=FindAnyObjectByType<PracticePlayer>();
            Check(debriefRoom && debriefRoom.result!=null && debriefExit && debriefTrigger,
                "Finished training keeps a walk-in return doorway");
            if (debriefTrigger && debriefPlayer)
            {
                debriefTrigger.SendMessage("OnTriggerEnter",debriefPlayer.GetComponent<Collider>(),
                    SendMessageOptions.DontRequireReceiver);
                yield return null;
                yield return WaitForLoad(session);
            }
            Check(SceneManager.GetActiveScene().name==ScenarioCatalog.Hub &&
                !session.certification && !session.dashboard && session.best[4]==100,
                "The return doorway leaves a finished training case");
            Check(session.CanCertify,"Five perfect training results unlock certification");
            if (!session.CanCertify) yield break;
            bool started=session.StartCertification();
            Check(started,"Certification starts after mastery");
            if (!started) yield break;
            int[] seen=new int[5];
            for(int round=0;round<5;round++)
            {
                yield return LoadFinished();int id=session.pendingId;seen[id]++;
                var examRoom=FindAnyObjectByType<PracticeRoom>();
                Check(Enumerable.Range(0,3).All(slot => examRoom.patientLabels[examRoom.PatientInSlot(slot)] == ((char)('A'+slot)).ToString()),
                    "Triage button slots follow visible patient letters in case " + id);
                CheckInstrumentDecks(examRoom);
                examRoom.ToggleScout();
                Check(!examRoom.CanScout && !examRoom.Scouting, "No walk available during certification "+id);
                examRoom.BeginEmergency();
                Check(!examRoom.GetComponent<RookInstructor>() && !examRoom.GetComponent<PracticeAudio>().robot.gameObject.activeInHierarchy,
                    "Instructor hidden throughout certification case "+id);
                Check(string.IsNullOrEmpty(examRoom.feedback), "Certification onset has no instructor feedback");
                yield return CompleteCase(id);
                session.Next();
            }
            yield return LoadFinished();yield return new WaitForSeconds(2);
            Check(seen.All(x=>x==1),"Certification visits all5 exactly once");
            Check(session.dashboard && session.results.Count==5,"Final analytics receives five cases");
            Check(AnalyticsManager.Passed(session.results),"Perfect certification earns practice CERTIFIED");
            PracticeSpatialQa.CheckDashboard(FindAnyObjectByType<PracticeRoom>(),Check);
            if(documentCorrection) yield return DocumentSpatialBoard(FindAnyObjectByType<PracticeRoom>());
            CheckReport(session);
            Debug.Log("CAPTURE_ANALYTICS_NOW / automated integration results; not a human attempt");
            yield return new WaitForSeconds(20);
            Check(FindAnyObjectByType<SpatialPanel>().HasReviewStudio &&
                !SceneManager.GetSceneByName("FIRST180_Lobby").isLoaded,
                "Review studio loads in place of the heavy gallery on the dashboard");
            var stale=new GameObject("QA stale entrance").AddComponent<PracticePortal>();
            stale.Use();
            Check(session.dashboard && !session.loading && session.results.Count==5,"World entrance cannot dismiss the certification dashboard");
            Destroy(stale.gameObject);
            session.BackToHub();yield return LoadFinished();
            var portals=FindObjectsByType<PracticePortal>().Where(p=>!p.returnToHub && !p.certification).ToArray();
            Check(portals.Length==5,"All five original lobby windows connected at runtime");
            var connections = FindAnyObjectByType<LobbyConnections>();
            foreach(var entrance in portals)
            {
                var place=ScenarioCatalog.All[entrance.scenarioId];
                var window=entrance.transform.Find(place.location+" window");
                var material=connections.useScenePhotos ? Resources.Load<Material>("LocationViews/"+place.scene) :
                    WindowViews.Load(place.id);
                Check(material && window && window.GetComponent<Renderer>().sharedMaterial==material &&
                    !window.GetComponent<Collider>(),"Walk-up window shows the correct venue and leaves the trigger clear");
            }
            // Enter via each original exhibit and use the room's actual return portal.
            for(int id=0;id<5;id++)
            {
                float deadline=Time.realtimeSinceStartup+12;
                PracticePortal entry=null;
                while(!entry && Time.realtimeSinceStartup<deadline)
                {
                    entry=FindObjectsByType<PracticePortal>().FirstOrDefault(p=>!p.certification && !p.returnToHub && p.scenarioId==id);
                    yield return null;
                }
                Check(entry!=null,"Original exhibit loaded "+id);
                if(!entry)break;
                var lobbyRig = FindAnyObjectByType<VRInteractionManager>();
                var exhibit = entry.transform.Find("Glass Face").GetComponent<Collider>();
                lobbyRig.ApplyHand(1, lobbyRig.rightHand, exhibit, PracticePortal.SelectionRange + 1,
                    true, true, false, false, false);
                Check(!session.loading, "Headset selection rejects an out-of-reach portal " + id);
                var doorway=entry.transform.TransformPoint(new Vector3(0,.1f,-PracticeSession.DoorwayStandOff));
                float doorwayYaw=entry.transform.eulerAngles.y+180f;
                yield return WalkToExhibit(entry);
                yield return LoadFinished();
                var current=FindAnyObjectByType<PracticeRoom>();
                Check(current.scenarioId==id,"Original exhibit opens matching case "+id);
                var exit=FindObjectsByType<PracticePortal>().FirstOrDefault(p=>p.returnToHub);
                Check(exit!=null,"Return entrance present "+id);
                if(!exit)break;
                current.TogglePause();exit.Use();
                Check(!session.loading && current.Paused,"Paused room ignores world entrance "+id);
                current.TogglePause();
                var roomRig = FindAnyObjectByType<VRInteractionManager>();
                roomRig.ApplyHand(0, roomRig.leftHand, exit.GetComponent<Collider>(), 4,
                    true, true, false, false, false);
                yield return null;
                yield return WaitForLoad(session);
                Check(SceneManager.GetActiveScene().name==ScenarioCatalog.Hub,"Return entrance opens hub "+id);
                var hubPlayer=FindAnyObjectByType<PracticePlayer>();
                var doorwayPortal=FindObjectsByType<PracticePortal>().FirstOrDefault(p=>!p.certification && !p.returnToHub && p.scenarioId==id);
                Check(doorwayPortal && session.IsLatchedReturnDoorway(doorwayPortal),
                    "Returned doorway starts latched against re-entry "+id);
                if (doorwayPortal) doorwayPortal.Use();
                Check(!session.loading && SceneManager.GetActiveScene().name==ScenarioCatalog.Hub,
                    "Immediate selection of the returned doorway is ignored "+id);
                Check(hubPlayer && Vector3.Distance(new Vector3(hubPlayer.transform.position.x,0,hubPlayer.transform.position.z),
                    new Vector3(doorway.x,0,doorway.z))<.45f &&
                    Quaternion.Angle(hubPlayer.transform.rotation,Quaternion.Euler(0,doorwayYaw,0))<3f,
                    "Return places the learner back at the same doorway, facing the hall "+id);
                yield return new WaitForSeconds(.4f);
                Check(!session.loading && SceneManager.GetActiveScene().name==ScenarioCatalog.Hub &&
                    FindAnyObjectByType<PracticeRoom>().scenarioId<0,
                    "Doorway return does not immediately re-enter the exhibit "+id);
                // Walking forward out of the doorway must continue into the hall,
                // not step back into the exhibit trigger.
                var hubBody=hubPlayer.GetComponent<CharacterController>();
                for(int step=0;step<10 && !session.loading;step++)
                {
                    hubBody.Move(hubPlayer.transform.forward*.1f+Vector3.down*.02f);
                    yield return new WaitForFixedUpdate();
                }
                yield return new WaitForSeconds(.2f);
                Check(!session.loading && SceneManager.GetActiveScene().name==ScenarioCatalog.Hub &&
                    FindAnyObjectByType<PracticeRoom>().scenarioId<0,
                    "Walking forward after doorway return continues into the hall "+id);
            }
            // The side menu has no physical entry step. It must still resolve the
            // same exhibit doorway so leaving a case feels spatially consistent.
            session.StartTraining(2);yield return LoadFinished();
            session.BackToHub();yield return LoadFinished();
            var menuPortal=FindObjectsByType<PracticePortal>().First(p=>!p.certification && !p.returnToHub && p.scenarioId==2);
            var menuDoorway=menuPortal.transform.TransformPoint(new Vector3(0,.1f,-PracticeSession.DoorwayStandOff));
            var menuPlayer=FindAnyObjectByType<PracticePlayer>();
            Check(menuPlayer && Vector3.Distance(new Vector3(menuPlayer.transform.position.x,0,menuPlayer.transform.position.z),
                new Vector3(menuDoorway.x,0,menuDoorway.z))<.45f &&
                Quaternion.Angle(menuPlayer.transform.rotation,Quaternion.Euler(0,menuPortal.transform.eulerAngles.y+180f,0))<3f,
                "Menu-started case returns to that case's exhibit doorway, facing the hall");
            var certStation=GameObject.Find("Gallery | training record");
            var certDoorway=certStation ? certStation.transform.TransformPoint(new Vector3(0,.1f,-PracticeSession.StationStandOff)) : Vector3.zero;
            float certYaw=certStation ? certStation.transform.eulerAngles.y+180f : 0f;
            started=session.StartCertification();
            Check(started,"Mastery permits a second certification attempt");
            if (!started) yield break;
            for (int round=0;round<5;round++)
            {
                yield return LoadFinished();
                var exam=FindAnyObjectByType<PracticeRoom>();
                exam.BeginEmergency();
                if(round==0) { PracticeSpatialQa.Approach(exam.patients[1].transform);exam.Inspect(1);exam.ChoosePatient(1);exam.Diagnose((exam.scenarioId+1)%5); }
                exam.elapsed=exam.Definition.timeLimit;
                yield return null;yield return null;
                Check(exam.result!=null && exam.result.timedOut && !exam.result.completed,"Certification timeout records an incomplete case "+round);
                if(exam.result==null) yield break;
                session.Next();
            }
            yield return LoadFinished();
            Check(session.dashboard && session.results.Count==5 && !AnalyticsManager.Passed(session.results)
                && session.results[0].mistakes==2 && session.results[0].priority==0,"Failed certification reports missed priority, diagnosis and timeouts");
            if(documentCorrection) { Debug.Log("CAPTURE_FAILED_CERTIFICATION_NOW");yield return new WaitForSeconds(10); }
            // Re-enter the hub with the actual learner's training record.
            session.best=(int[])priorBest.Clone();
            session.BackToHub();yield return LoadFinished();yield return new WaitForSeconds(3);
            Check(SceneManager.GetActiveScene().name==ScenarioCatalog.Hub,"Returning to lobby remains stable without movement");
            var finalPlayer=FindAnyObjectByType<PracticePlayer>();
            Check(finalPlayer && Vector3.Distance(
                new Vector3(finalPlayer.transform.position.x,0,finalPlayer.transform.position.z),
                new Vector3(certDoorway.x,0,certDoorway.z))<.5f &&
                Quaternion.Angle(finalPlayer.transform.rotation,Quaternion.Euler(0,certYaw,0))<3f,
                "Certification return places the learner back at the training record station, facing the hall");
        }
        void CheckLobbyEnclosure()
        {
            var centre = new Vector3(0, 0, 4);
            bool walls = true, floor = true, roof = true;
            for (int i = 0; i < 64; i++)
            {
                // The south arc (around 180 degrees) is opened into the Field
                // Skills Wing; the rest of the ring still seals the gallery.
                if (Mathf.Abs(Mathf.DeltaAngle(i * 360f / 64, 180f)) < 20f) continue;
                var radial = Quaternion.Euler(0, i * 360f / 64, 0) * Vector3.forward;
                var perimeter = centre + radial * 13.5f;
                walls &= Physics.Raycast(perimeter + Vector3.up * 6, radial, out var wallHit, 2)
                    && wallHit.collider.name.StartsWith("Perimeter wall");
                floor &= Physics.Raycast(perimeter + Vector3.up * .25f, Vector3.down, out var floorHit, .3f)
                    && floorHit.collider.name == "Gallery Floor";
                roof &= Physics.Raycast(perimeter + Vector3.up * 7.3f, Vector3.up, out var roofHit, 1)
                    && roofHit.collider.name == "Sealed roof";
            }
            Check(walls && floor && roof, "Gallery perimeter has continuous walls, visible floor and a sealed roof outside the wing gateway");
            Check(!GameObject.Find("Floating Stair 01"), "The gallery uses a single level without stairs");
            CheckWingEnclosure();
        }

        void CheckWingEnclosure()
        {
            var lobby = SceneManager.GetSceneByName("FIRST180_Lobby");
            var wing = GalleryWing.Active;
            var links = FindAnyObjectByType<LobbyConnections>();
            Check(wing && links && links.Wing == wing && wing.gameObject.scene == lobby &&
                wing.transform.parent == null && wing.transform.position.sqrMagnitude < .0001f,
                "Field Skills Wing is installed in the additive lobby");
            Transform hall = null;
            foreach (var root in lobby.GetRootGameObjects())
                if (root.name == "PULSE - TRAINING LOBBY") hall = root.transform;
            bool retired = true;
            foreach (var name in new[] { "Perimeter wall 16", "Perimeter wall 17", "Perimeter wall 18" })
            {
                var wall = hall ? hall.GetComponentsInChildren<Transform>(true).FirstOrDefault(t => t.name == name) : null;
                retired &= wall && !wall.gameObject.activeSelf;
            }
            Check(retired, "Field wing opens the south gallery wall by retiring its three perimeter segments");
            bool gatewayOpen = wing && wing.CollidersInstalled > 0;
            // Sweep a walker-sized capsule through the doorway, not only a
            // waist-high ray, so skirting or a rail across the opening fails.
            foreach (float x in new[] { -3.5f, 0f, 3.5f })
                for (float z = -8.4f; z >= -11.6f; z -= .2f)
                    gatewayOpen &= !Physics.CheckCapsule(new Vector3(x, .55f, z), new Vector3(x, 1.35f, z), .25f,
                        ~0, QueryTriggerInteraction.Ignore);
            gatewayOpen &= Physics.Raycast(new Vector3(0f, 4.65f, -8.4f), Vector3.back, out var lintel, 4f,
                ~0, QueryTriggerInteraction.Ignore) && lintel.collider.name == "Field Wing Gateway Lintel";
            foreach (float x in new[] { -4.55f, 4.55f })
                gatewayOpen &= Physics.Raycast(new Vector3(x, 1.2f, -11.5f), Vector3.forward, out var post, 3f,
                    ~0, QueryTriggerInteraction.Ignore) && post.collider.name == "Field Wing Gateway Post";
            Check(gatewayOpen, "Field wing gateway is open at walking height and framed by its posts and lintel");
            int clipped = 0;
            var finishes = hall ? hall.Find(GalleryDesign.Group) : null;
            if (finishes)
                foreach (var finish in finishes.GetComponentsInChildren<MeshRenderer>(true))
                {
                    if (finish.name != "Porcelain wall and timber ledger" &&
                        finish.name != "Welcome and institute inscription") continue;
                    var block = new MaterialPropertyBlock();
                    finish.GetPropertyBlock(block);
                    var material = finish.sharedMaterial;
                    if (material && material.HasProperty("_WingClipOn") && material.HasProperty("_WingClipMin") &&
                        material.HasProperty("_WingClipMax") && block.GetFloat("_WingClipOn") > .5f) clipped++;
                }
            Check(clipped == 2, "Field wing gateway masks both gallery finish layers across the opening");
            bool floor = true, roof = true, walls = true;
            foreach (var point in new[] { new Vector3(0, 0, -12.5f), new Vector3(-3, 0, -16f),
                new Vector3(3, 0, -20f), new Vector3(0, 0, -28f), new Vector3(-7, 0, -29), new Vector3(7, 0, -29) })
            {
                floor &= Physics.Raycast(point + Vector3.up * 1.2f, Vector3.down, out var floorHit, 1.8f) &&
                    floorHit.collider.name == "Field Wing Floor";
                roof &= Physics.Raycast(point + Vector3.up * 1.2f, Vector3.up, out var roofHit, 4.5f) &&
                    roofHit.collider.name == "Field Wing Roof";
            }
            walls &= Physics.Raycast(new Vector3(-8f, 1.2f, -20f), Vector3.left, out var lw, 2f) && lw.collider.name == "Field Wing Wall";
            walls &= Physics.Raycast(new Vector3(8f, 1.2f, -20f), Vector3.right, out var rw, 2f) && rw.collider.name == "Field Wing Wall";
            walls &= Physics.Raycast(new Vector3(0f, 1.2f, -34f), Vector3.back, out var sw, 2f) && sw.collider.name == "Field Wing Wall";
            walls &= Physics.Raycast(new Vector3(-7.2f, 1.2f, -11f), Vector3.forward, out var nw1, 3f) && nw1.collider.name == "Field Wing Wall";
            walls &= Physics.Raycast(new Vector3(7.2f, 1.2f, -11f), Vector3.forward, out var nw2, 3f) && nw2.collider.name == "Field Wing Wall";
            Check(floor && roof && walls, "Field wing is floored, roofed and enclosed on all sides");
            Check(wing && Enumerable.Range(0, FieldWingProgress.Count).All(i => wing.PostProp(i) &&
                wing.PostProp(i).Available(2f)) && wing.PostProp(FieldWingProgress.Count) == null &&
                wing.SignsInstalled >= 8 && wing.transform.GetComponentsInChildren<TextMesh>(true).All(s =>
                    s.font && s.GetComponent<MeshRenderer>().sharedMaterial.shader.name == "FIRST180/World lettering"),
                "Five reachable field posts and their atlas lettering are installed");
        }

        IEnumerator WingExplorationChecks(PracticeSession session, PracticeRoom hub)
        {
            var wing = GalleryWing.Active;
            if (!wing) yield break;
            var bestBefore = (int[])session.best.Clone();
            var player = FindAnyObjectByType<PracticePlayer>();
            var body = player ? player.GetComponent<CharacterController>() : null;
            Require(player && body, "Wing exploration has a walking player");
            for (int step = 0; step < 80 && player.transform.position.z > -13f; step++)
            {
                body.Move(Vector3.back * .18f + Vector3.down * .04f);
                if (step % 6 == 0) yield return new WaitForFixedUpdate();
            }
            yield return new WaitForFixedUpdate();
            Check(player.transform.position.z < -11.8f && Mathf.Abs(player.transform.position.y) < .6f,
                "Walking south through the gateway enters the Field Skills Wing on its floor");
            var prop = wing.PostProp(0);
            var availableMarker = wing.PostMarker(0) ? wing.PostMarker(0).sharedMaterial : null;
            var pedestal = prop ? prop.GetComponent<Collider>() : null;
            var origin = new Vector3(-6.5f, 1.5f, -12.3f);
            var aim = (new Vector3(-6.5f, .55f, -14.5f) - origin).normalized;
            bool reachable = Physics.Raycast(origin, aim, out var postHit, 4f, ~0, QueryTriggerInteraction.Ignore) &&
                postHit.collider.GetComponentInParent<ScenarioProp>() == prop && prop.Available(postHit.distance);
            Check(reachable && pedestal, "Field post 01 is selectable from the public aisle within reach");
            bool first = reachable && prop.Use(postHit.distance);
            Check(first && session.wing.Has(0) && wing.PostsLogged == 1 && session.latestWingNote == 0 &&
                session.wingNoticeUntil > Time.realtimeSinceStartup &&
                session.wing.NextHint.Contains(FieldWingProgress.Title(1)),
                "Logging a field post records the note, toast and next guide hint");
            Check(!prop.Use(1f) && wing.PostsLogged == 1, "A logged field post cannot be logged again");
            for (int i = 1; i < FieldWingProgress.Count; i++)
            {
                var other = wing.PostProp(i);
                Check(other && other.Use(1.5f) && session.wing.Has(i), "Field post " + (i + 1) + " logs its note");
            }
            Check(wing.Complete && session.WingComplete && session.wing.NextHint.Contains("complete") &&
                wing.BeaconLight && wing.BeaconLight.color.g > wing.BeaconLight.color.r &&
                wing.PostMarker(0) && wing.PostMarker(0).sharedMaterial != availableMarker &&
                wing.PostMarker(0).sharedMaterial.name == "PULSE | Field post logged",
                "Completing the Field Guide turns the beacon and logged markers to their finished look");
            Check(session.best.SequenceEqual(bestBefore) && !session.CanCertify && session.results.Count == 0 &&
                hub.Stations && hub.Stations.Mastered == 0,
                "Field Guide exploration leaves training mastery and certification untouched");
        }

        IEnumerator WalkToExhibit(PracticePortal entry)
        {
            var player = FindAnyObjectByType<PracticePlayer>();
            var controller = player.GetComponent<CharacterController>();
            var session = PracticeSession.Get();
            var centre = new Vector3(0, 0, 4);
            int id = entry.scenarioId;
            string label = entry.label;
            var approach = entry.transform.TransformPoint(new Vector3(0, 0, -.7f));
            float azimuth = Vector3.SignedAngle(Vector3.forward, approach - centre, Vector3.up);
            var waypoints = new List<Vector3>();
            float startAngle = azimuth <= 0 ? -180 : 180;
            for (int i = 0; i <= 10; i++)
            {
                float angle = Mathf.Lerp(startAngle, azimuth, i / 10f);
                // Keep the test capsule inside the progress and equipment stations.
                waypoints.Add(centre + Quaternion.Euler(0, angle, 0) * Vector3.forward * 6f);
            }
            waypoints.Add(approach);
            foreach (var waypoint in waypoints)
            {
                for (int step = 0; step < 60 && !session.loading; step++)
                {
                    var remaining = Vector3.ProjectOnPlane(waypoint - player.transform.position, Vector3.up);
                    if (remaining.magnitude < .08f) break;
                    controller.Move(Vector3.ClampMagnitude(remaining, .23f) + Vector3.down * .1f);
                    yield return new WaitForFixedUpdate();
                }
                if (session.loading) break;
            }
            Check(session.loading && session.pendingId == id, "Walking from the hub spawn activates the intended entrance: " + label);
        }

        IEnumerator DocumentSpatialBoard(PracticeRoom room)
        {
            var panel=room.GetComponent<SpatialPanel>();
            if(VRInteractionManager.Active) yield break;
            var head=Camera.main;
            var original=head.transform.rotation;
            var fov=head.fieldOfView;
            try
            {
                room.enabled=false;
                panel.enabled=false;
                panel.RefreshPanel(true);
                head.transform.LookAt(panel.transform.Find("Spatial decision panel"));
                head.fieldOfView=52;
                yield return null;
                Debug.Log("CAPTURE_SPATIAL_BOARD_PREVIEW");
                yield return new WaitForSeconds(8);
            }
            finally
            {
                head.transform.rotation=original;head.fieldOfView=fov;
                room.enabled=true;panel.enabled=true;panel.RefreshPanel(false);
            }
        }
        [Serializable] class SavedReport { public string mode; public CaseResult[] cases; public int[] trainingBest; public ReviewTotals totals; }
        static string TemporaryReport(string cache,Func<string,string> write)
        {
            if (string.IsNullOrWhiteSpace(cache) || !Path.IsPathRooted(cache))
                throw new IOException("The smoke test needs a temporary cache directory.");
            string directory=Path.Combine(Path.GetFullPath(cache),"FIRST180-QA-"+Guid.NewGuid().ToString("N"));
            if (File.Exists(directory) || Directory.Exists(directory))
                throw new IOException("Refusing to reuse an existing report directory.");
            string[] candidates={
                Path.Combine(directory,"latest-certification.json"),
                Path.Combine(directory,"in-progress-certification.json"),
                Path.Combine(directory,"latest-training.json")
            };
            bool Linked(string path)=>(File.GetAttributes(path)&FileAttributes.ReparsePoint)!=0;
            Directory.CreateDirectory(directory);
            if (Linked(directory) || Directory.EnumerateFileSystemEntries(directory).Any())
                throw new IOException("Expected a private empty report directory.");
            try
            {
                string file=write(directory);
                if (file!=candidates[0] || Linked(directory) || Linked(file))
                    throw new InvalidDataException("Expected a complete five-case report in the private test directory.");
                return File.ReadAllText(file);
            }
            finally
            {
                // A partial run or an interrupted write can leave a different file.
                // Never delete a returned path or recursively remove unknown contents.
                if (Directory.Exists(directory) && !Linked(directory))
                {
                    foreach (var candidate in candidates)
                        if (File.Exists(candidate) && !Linked(candidate)) File.Delete(candidate);
                    if (!Directory.EnumerateFileSystemEntries(directory).Any()) Directory.Delete(directory);
                }
            }
        }
        void CheckReport(PracticeSession session)
        {
            var text=TemporaryReport(Application.temporaryCachePath,session.WriteReport);
            var report=JsonUtility.FromJson<SavedReport>(text);
            Check(report?.totals!=null && report.totals.practicePass && report.totals.assessmentComplete &&
                report.totals.caseCount==5 && report.totals.stabilized==5 && report.totals.interventions==5 &&
                report.totals.correct==session.results.Sum(r=>r.correctActions) && report.totals.incorrect==0,
                "Export includes the totals shown on the review board");
            Check(report!=null && report.mode=="Certification" && report.cases?.Length==5 &&
                report.trainingBest!=null && report.trainingBest.SequenceEqual(session.best) &&
                report.cases.All(c=>c!=null && c.events?.Count>0 && c.patientStabilized) &&
                report.cases.Select(c=>c.scenario).SequenceEqual(session.results.Select(c=>c.scenario)),
                "Analytics export round-trips all five cases and action histories");
        }
        IEnumerator WaitForLoad(PracticeSession session)
        {
            float deadline=Time.realtimeSinceStartup+60f;
            while(session.loading)
            {
                if (Time.realtimeSinceStartup>deadline)
                    throw new TimeoutException("Scene did not finish loading. Pending scenario "+session.pendingId);
                yield return null;
            }
        }
        IEnumerator LoadFinished()
        {
            yield return null;
            yield return WaitForLoad(PracticeSession.Get());
            yield return new WaitForSeconds(.3f);
        }
        void CheckInstrumentDecks(PracticeRoom room)
        {
            var manager=room.GetComponent<TreatmentManager>();
            for (int index=0;index<2;index++)
            {
                var kit=manager.Kit(index);
                var cart=kit ? kit.transform.parent : null;
                var deck=cart ? cart.Find("Printed instrument deck") : null;
                Check(deck && deck.GetComponent<MeshRenderer>().sharedMaterial &&
                    deck.GetComponent<MeshFilter>().sharedMesh.subMeshCount==1 &&
                    !deck.GetComponentInChildren<Collider>(true) && kit.Handle.GetComponent<Collider>().enabled,
                    "Instrument surface leaves grabs clear "+room.scenarioId+" / "+index+
                    (room.Assessment ? " certification" : " training"));
            }
        }

        IEnumerator ScoutWalk(int id)
        {
            var room=FindAnyObjectByType<PracticeRoom>();
            var player=FindAnyObjectByType<PracticePlayer>();
            Require(room && room.court && room.CanScout && player,"Walk available on arrival "+id);
            CheckInstrumentDecks(room);
            var start=player.transform.position;
            var body=player.GetComponent<CharacterController>();
            room.ToggleScout();
            for (int i=0;i<110;i++) body.Move(new Vector3(0,-.02f,.067f));
            Check(player.transform.position.z > -24.9f,"Walk through the new arch "+id);
            for (int i=0;i<110;i++) body.Move(new Vector3(0,-.02f,-.067f));
            Check(player.transform.position.z < -31.5f,"Walk back into the arrival area "+id);
            yield return null;
            for (int k=0;k<3;k++)
            {
                player.Teleport(room.ScoutTarget+Vector3.up*.04f,0);
                yield return null;
                yield return null;
                Check(room.Scouting==(k<2) && !room.EmergencyActive,"Training stop "+k+" in "+id);
                if (k!=0) continue;
                Vector3 next=room.ScoutTarget;
                room.ToggleScout();
                Check(!room.Scouting,"Leave walk "+id);
                yield return null;
                room.ToggleScout();
                Check(room.Scouting && room.ScoutTarget==next,"Resume at cart "+id);
            }
            Check(room.encounter.Step==0 && room.encounter.Mistakes==0 && room.elapsed==0,
                "Route grants no care credit or penalties "+id);
            player.Teleport(start,0);
        }
        IEnumerator CompleteCase(int id)
        {
            var room=FindAnyObjectByType<PracticeRoom>();
            Require(room && room.scenarioId==id,"Scene loaded "+id);
            room.BeginEmergency();PracticeSpatialQa.Approach(room.patients[0].transform);
            var talk=room.Talk;
            if(talk)
            {
                Check(!talk.MicrophoneActive,"Microphone inactive on entry");
                var patient=talk.Patient(0);
                talk.OpenControls(patient);
                Check(talk.ControlsOpen && !talk.RequestPage &&
                    talk.Pick(Array.IndexOf(talk.Choices,VoiceCommand.RequestConsent)) &&
                    talk.HasConsent(0) && !talk.HasConsent(1) && room.encounter.SelectedPatient<0,
                    "Ask the observed patient without committing a priority");
                Check(id!=1 || (room.Primary && !room.Primary.CanSpeak && talk.Caption.Contains("nod")),
                    "A fully obstructed diner gives a silent answer");
                talk.OpenPhone();
                talk.Keypad(1); talk.Keypad(11);
                Check(talk.dial.Wrong && !talk.WaitingForCall && !room.encounter.Has("call"),
                    "A mistyped practice number cannot award credit");
                talk.CloseControls();
            }
            else Check(false,"Conversation channels installed");
            room.Inspect(0);room.ChoosePatient(0);room.Diagnose(id);
            var care=room.GetComponent<TreatmentManager>();var hand=Camera.main.transform;
            foreach(string action in room.Definition.actions)
            {
                if(action=="epinephrine" && care.HasPersonalDevice)
                    Check(PracticeSpatialQa.OpenPersonalDevice(care),"Owner can release personal device");
                var tool=action=="preserve" ? PracticeSpatialQa.RequiredRecoveryTool(room,care) :
                    FindObjectsByType<TreatmentTool>().FirstOrDefault(t=>t.actionId==action && t.Accessible);
                var target=FindObjectsByType<TreatmentTarget>().FirstOrDefault(t=>t.patientId==0 && t.Accepts(action));
                Require(tool && (target || action=="call"),"Equipment and contact target for "+action+" in room "+id);
                if(action=="monitor")
                {
                    float deadline=Time.time+5f;
                    while (!room.Primary.stabilized && Time.time<deadline) yield return null;
                }
                if(action=="preserve") PracticeSpatialQa.AtRecoveryTable(care);
                if (action is "safety" or "monitor")
                {
                    // The user's gloves are already worn. Do not depend on the cart.
                    yield return PracticeSpatialQa.Survey(room,care,Check);
                }
                else
                {
                    care.Grab(tool,hand);
                    if (action is "backblows" or "thrusts")
                        yield return PracticeSpatialQa.ExerciseAirway(room,care,target,Check);
                    else PracticeProcedureQa.Exercise(care,target);
                    care.Release();
                }
                if(action=="call") yield return PracticeSpatialQa.ConfirmHandset(room,Check);
                if(action=="preserve")
                {
                    Check(care.RecoveryReady && care.RecoveryPacked,"Separate sealed compartment and closed lid");
                    PracticeSpatialQa.Approach(room.patients[0].transform);
                }
                yield return new WaitForSeconds(.4f);
            }
            if(room.Assessment) room.Complete();
            Check(room.result!=null && room.result.completed && room.result.mistakes==0 && (room.Assessment || room.result.score==100),"All real treatment handlers finish "+id);
            Check(room.patients[0].GetComponent<PatientManager>().stabilized,"Patient stabilized "+id);
        }
    }
}
#endif
