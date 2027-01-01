using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR;

namespace First180.Practice
{
    // One opt-in desktop run on the existing persistent session. No additional
    // save slot, scene rig, time scaling or privileged path to a case result.
    [DefaultExecutionOrder(490)]
    internal sealed partial class RecordingDirector : MonoBehaviour
    {
        readonly List<XRDisplaySubsystem> displays=new List<XRDisplaySubsystem>(2);
        readonly RecordingRun run=new RecordingRun();
        readonly RecordingTimeline timeline=new RecordingTimeline();
        PracticeSession session;
        PracticeRoom room;
        Camera lens;
        RecordingView view;
        RecordingSequence inputs;
        RecordingResponder responder;
        double requested,exitSince;
        bool leaving,completed,returnFault,started;
        string reason;
        int retries;
        internal bool NeedsRetry=>returnFault;
        static double Now=>Time.realtimeSinceStartupAsDouble;

        internal static bool TryBegin(PracticeRoom hub)
        {
            if (!hub || hub.scenarioId>=0 || !Application.isFocused || VRInteractionManager.Active ||
                XRSettings.isDeviceActive || !Camera.main || Camera.main.stereoEnabled) return false;
            var owner=PracticeSession.Get();
            if (owner.Presenting || owner.loading || owner.GetComponent<RecordingDirector>()) return false;
            if (!Application.CanStreamedLevelBeLoaded(ScenarioCatalog.Hub) ||
                !Application.CanStreamedLevelBeLoaded("FIRST180_Lobby")) return false;
            foreach (var location in ScenarioCatalog.All)
                if (!Application.CanStreamedLevelBeLoaded(location.scene)) return false;
            var driver=owner.gameObject.AddComponent<RecordingDirector>();
            driver.session=owner;
            if (!driver.Flat(Camera.main) || !owner.ReserveRecording(driver.run))
            {
                Destroy(driver);
                return false;
            }
            if (hub.Paused) hub.TogglePause();
            var player=FindAnyObjectByType<PracticePlayer>();
            if (player) player.ReleaseView();
            driver.started=true;
            driver.Next();
            return true;
        }

        bool Flat(Camera eye)
        {
            if (VRInteractionManager.Active || XRSettings.isDeviceActive || eye && eye.stereoEnabled) return false;
            displays.Clear();
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays) if (display.running) return false;
            return true;
        }

        void Next()
        {
            ClearPart();
            requested=Now;
            if (!session.LoadPart(run)) Stop("Could not open the next rehearsal scene.");
        }

        partial void ClearEvidence();
        partial void ObserveEvidence();

        void ClearPart()
        {
            ClearEvidence();
            inputs?.Dispose();
            inputs=null;
            responder=null;
            view=null;
            room=null;
            lens=null;
        }

        void OnApplicationFocus(bool focused)
        {
            if (started && !focused) Stop("The desktop window lost focus.");
        }

        void OnApplicationPause(bool paused)
        {
            if (started && paused) Stop("The application paused.");
        }

        void Stop(string note)
        {
            if (leaving) return;
            leaving=true;
            exitSince=Now;
            reason=note;
            ClearPart();
        }

        // Always finish an ongoing load before requesting the return. Do not
        // unlock a leftover practice scene after a failed or missing gallery.
        void Leave()
        {
            if (session.LoadingScene) return;
            bool unbound=session.loading;
            if (unbound && Now-exitSince<12) return;
            if (session.OutOfTake)
            {
                if (session.RestoreRecordingSession())
                {
                    started=false;
                    Report();
                    Destroy(this);
                    return;
                }
                if (Now-exitSince<1.0) return;
                if (retries>=2 || session.LastLoadComplete)
                {
                    returnFault=true;
                    if (!PracticeInput.Down(KeyCode.Return)) return;
                    retries=0;
                }
                ++retries;
            }
            returnFault=false;
            exitSince=Now;
            if (!session.ReturnFromRecording(unbound)) returnFault=true;
        }

        bool Bind(double now)
        {
            if (!session.LastLoadComplete)
                throw new InvalidOperationException("The scene loader did not return a new scene.");
            var candidate=FindAnyObjectByType<PracticeRoom>();
            var camera=Camera.main;
            if (!candidate || candidate.scenarioId!=run.Part.place || !camera) return false;
            if (!Flat(camera)) { Stop("The headset took control.");return false; }
            TreatmentManager manager=null;
            if (run.Part.place>=0)
            {
                if (candidate.encounter==null || !candidate.Talk || !candidate.Primary ||
                    !candidate.TryGetComponent(out manager)) return false;
                if (!ReferenceEquals(run.Plan,candidate.Visit))
                    throw new InvalidOperationException("Unexpected rehearsal visitor.");
            }
            if (run.Part.kind==RecordingKind.Results)
            {
                var board=FindAnyObjectByType<SpatialPanel>();
                if (!board || !board.DesktopReport) return false;
            }
            room=candidate;
            lens=camera;
            view=new RecordingView(lens,room,manager);
            if (run.Part.ExpectsRecord)
            {
                responder=new RecordingResponder(room,manager,view);
                inputs=new RecordingSequence(run.Plan,responder);
            }
            timeline.Enter(run,now);
            return true;
        }

        void LateUpdate()
        {
            if (!started || !session) return;
            try
            {
                if (!leaving && (PracticeInput.Down(KeyCode.Escape) || !Application.isFocused))
                    Stop("Rehearsal cancelled.");
                if (!leaving && !Flat(Camera.main)) Stop("Headset connected. Rehearsal stopped.");
                if (!leaving && Time.timeScale!=1f) Stop("Restore normal simulation speed.");
                if (!leaving && !session.LoadingScene && session.GalleryUnavailable)
                    Stop("The gallery is unavailable.");
                if (leaving) { Leave();return; }
                double now=Now;
                if (session.loading)
                {
                    if (!session.LoadingScene && now-requested>60) Stop("The gallery did not finish connecting.");
                    return;
                }
                if (view==null && !Bind(now))
                {
                    if (now-requested>60) Stop("The next scene was not ready.");
                    return;
                }
                if (!room || !lens || Camera.main!=lens || room.Paused)
                {
                    Stop("The active view changed.");
                    return;
                }
                if (timeline.Tick(run,now))
                {
                    if (!run.Last) Next();
                    else { completed=true; Stop(""); }
                    return;
                }
                Play();
                ObserveEvidence();
            }
            catch(Exception error)
            {
                Debug.LogException(error,this);
                if (!leaving) Stop("Unable to continue this rehearsal.");
                else returnFault=true;
            }
        }
    }
}
