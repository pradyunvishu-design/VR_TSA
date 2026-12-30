#if FIRST180_FRAME_BENCHMARK && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.XR;
using Clock = System.Diagnostics.Stopwatch;

namespace First180.Practice
{
    // This host exists only in an explicitly requested diagnostic player process.
    // Everything runs on the normal player loop. No XR camera or time scale is driven.
    [DefaultExecutionOrder(1000)]
    public sealed class PracticeFrameBenchmark : MonoBehaviour
    {
        const string Lobby = "FIRST180_Lobby";
        readonly FrameStudy.Report report = new FrameStudy.Report();
        readonly List<XRDisplaySubsystem> displays = new List<XRDisplaySubsystem>(2);
        readonly List<double> intervals = new List<double>(8192);
        readonly Clock clock = new Clock();
        PracticeSession session;
        IEnumerator steps;
        Camera eye;
        bool pacingChanged, wasBackground, finished, interrupted, foreground;
        double Now => clock.Elapsed.TotalSeconds;

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void Bootstrap()
        {
            var request = FrameStudy.Parse(Environment.GetCommandLineArgs());
            if (request == FrameStudy.Request.Off) return;
            var host = new GameObject("PULSE desktop frame study");
            DontDestroyOnLoad(host);
            host.AddComponent<PracticeFrameBenchmark>().Configure(request);
        }

        void Configure(FrameStudy.Request request)
        {
            clock.Start();
            report.utc = DateTime.UtcNow.ToString("o");
            report.lobbyOnly = request == FrameStudy.Request.Lobby;
            Application.logMessageReceived += CountErrors;
            try
            {
                Require(request != FrameStudy.Request.Unsafe && !Application.isBatchMode &&
                    SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null,
                    "Use -first180-frame-benchmark -no-xr in a visible desktop player.");
                RequireDesktop(Camera.main);
                session = PracticeSession.Get();
                session.BeginFrameStudy();
                report.testMode = session.testMode;
                report.reducedMotion = session.reducedMotion;
                var desktop = Screen.currentResolution;
                report.unity = Application.unityVersion;
                report.platform = Application.platform.ToString();
                report.processor = SystemInfo.processorType;
                report.gpu = SystemInfo.graphicsDeviceName;
                report.api = SystemInfo.graphicsDeviceType.ToString();
                report.quality = QualitySettings.names[QualitySettings.GetQualityLevel()];
                report.desktopWidth = desktop.width;
                report.desktopHeight = desktop.height;
                report.desktopHz = desktop.refreshRateRatio.value;
                report.windowMode = Screen.fullScreenMode.ToString();
                report.originalVSync = QualitySettings.vSyncCount;
                report.originalFrameLimit = Application.targetFrameRate;
                wasBackground = Application.runInBackground;
                pacingChanged = true;
                QualitySettings.vSyncCount = 0;
                Application.targetFrameRate = -1;
                Application.runInBackground = true;
                report.benchmarkVSync = QualitySettings.vSyncCount;
                steps = Traverse();
            }
            catch (Exception error) { Abort(error); }
        }

        void RequireDesktop(Camera camera)
        {
            Require(!XRSettings.isDeviceActive && (!camera || !camera.stereoEnabled),
                "XR or stereo camera detected. Desktop study stopped.");
            displays.Clear();
            SubsystemManager.GetSubsystems(displays);
            foreach (var display in displays)
                Require(!display.running, "XR display detected. Desktop study stopped.");
        }

        // Move one frame at a time so faults in a nested sample cannot strand the player.
        void LateUpdate()
        {
            if (finished || steps == null) return;
            try
            {
                RequireDesktop(eye);
                Require(session && session.testMode && !session.certification && !session.Presenting &&
                    !session.dashboard && Time.timeScale == 1f && QualitySettings.vSyncCount == 0 &&
                    Application.targetFrameRate == -1, "Session or pacing changed.");
                if (!foreground)
                {
                    Require(Now < 20, "Desktop window never acquired focus.");
                    foreground = Application.isFocused;
                    return;
                }
                Require(!interrupted && Application.isFocused, "Focus lost or player paused.");
                Require(!PracticeInput.Down(KeyCode.Escape) && !PracticeInput.Down(KeyCode.H) &&
                    !PracticeInput.MouseDown(0), "Operator input cancelled the desktop study.");
                if (!steps.MoveNext()) Finish(null);
            }
            catch (Exception error) { Abort(error); }
        }

        void OnApplicationFocus(bool focused) { if (!focused && foreground) interrupted = true; }
        void OnApplicationPause(bool paused) { if (paused && foreground) interrupted = true; }

        IEnumerator Traverse()
        {
            double limit = Now + 60;
            while (session.loading && Now < limit) yield return null;
            var hub = FindAnyObjectByType<PracticeRoom>();
            Require(!session.loading && SceneManager.GetActiveScene().name == ScenarioCatalog.Hub &&
                SceneManager.GetSceneByName(Lobby).isLoaded && hub && hub.scenarioId < 0 && hub.GalleryVisible &&
                hub.CastStage && hub.CastStage.BoundCount == 5, "Training gallery or visitor cast failed to load.");
            int portals = 0;
            foreach (var portal in FindObjectsByType<PracticePortal>())
                if (portal.gameObject.scene.name == Lobby && !portal.returnToHub && !portal.certification &&
                    (uint)portal.scenarioId < FrameStudy.Places)
                    portals |= 1 << portal.scenarioId;
            Require(portals == (1 << FrameStudy.Places) - 1, "Gallery scenario entrance missing.");
            foreach (var tick in Sample(hub, new FrameStudy.Sample {scene = Lobby, loadSeconds = Now}))
                yield return null;
            if (report.lobbyOnly) yield break;

            Require(ScenarioCatalog.All.Length == FrameStudy.Places, "Unexpected scenario catalog.");
            foreach (var scenario in ScenarioCatalog.All)
            {
                for (int visit = 0; visit < 2; ++visit)
                {
                    double start = Now;
                    session.StartTraining(scenario.id);
                    Require(session.loading, "Training visit not scheduled.");
                    do { yield return null; } while (session.loading && Now - start < 60);
                    var room = FindAnyObjectByType<PracticeRoom>();
                    Require(!session.loading && SceneManager.GetActiveScene().name == scenario.scene &&
                        room && room.scenarioId == scenario.id && room.Visit != null && !room.Visit.certification &&
                        room.Visit.pairedReturn == (visit == 1) && room.Routine && room.CastStage &&
                        room.CastStage.BoundCount == room.Visit.cast.Length + VenueSeats.For(scenario.id).Length &&
                        room.patients.Length == 3 &&
                        room.CastStage.BySlot(0), "Room, visit or cast invalid: " + scenario.scene);
                    double loaded = Now;
                    var current = new FrameStudy.Sample
                    {
                        scene = scenario.scene, id = scenario.id, loadSeconds = loaded - start,
                        visitSeed = room.Visit.seed, mark = room.Visit.marks[0], variant = room.Visit.variants[0],
                        concourse = room.Visit.InConcourse
                    };
                    while (!room.Routine.ReadyForIncident && Now - loaded < 75) yield return null;
                    var mark = room.Routine.TreatmentMark;
                    Require(room.Routine.ReadyForIncident && (mark.z < -11f) == current.concourse &&
                        (room.Routine.Lead.position - mark).sqrMagnitude < .09f &&
                        (room.PatientMark(current.mark, current.variant) - mark).sqrMagnitude < .001f,
                        "Lead failed to reach the intended wing: " + current.scene);
                    current.arrivalSeconds = Now - loaded;
                    foreach (var tick in Sample(room, current)) yield return null;
                }
            }
        }

        void ChooseEye(PracticeRoom room, FrameStudy.Sample sample)
        {
            var mark = room.Routine.TreatmentMark;
            var actor = room.CastStage.BySlot(0);
            Vector3 focus = Vector3.Lerp(actor.Head.position, actor.Chest.position, .5f);
            Physics.SyncTransforms();
            for (int i = 0; i < FrameStudy.ViewCount; ++i)
            {
                var v = FrameStudy.Eye(mark.x, mark.z, i);
                Vector3 pos = new Vector3(v.X, v.Y, v.Z);
                if (Physics.CheckCapsule(pos - Vector3.up * 1.34f, pos, .21f, ~0, QueryTriggerInteraction.Ignore))
                    continue;
                eye.transform.SetPositionAndRotation(pos, Quaternion.LookRotation(focus - pos));
                if (!room.LeadVisibleForStudy(eye)) continue;
                sample.view = i;
                return;
            }
            throw new StudyFault("No clear desktop view of the patient: " + sample.scene);
        }

        IEnumerable Sample(PracticeRoom room, FrameStudy.Sample trial)
        {
            bool gallery = trial.id < 0;
            eye = Camera.main;
            Require(eye && eye.isActiveAndEnabled, "Main desktop camera missing.");
            RequireDesktop(eye);
            // Even a late XR activation must never receive a scripted pose.
            eye.stereoTargetEye = StereoTargetEyeMask.None;
            var initial = eye.transform.rotation;
            if (!gallery)
            {
                ChooseEye(room, trial);
                double limit = Now + 12;
                while (!room.EmergencyActive && Now < limit) yield return null;
                Require(room.EmergencyActive, "Natural onset missing: " + trial.scene);
            }
            var position = eye.transform.position;
            trial.eyeX = position.x;
            trial.eyeY = position.y;
            trial.eyeZ = position.z;
            trial.castCount = room.CastStage.BoundCount;
            double warm = Now + FrameStudy.Warmup;
            while (Now < warm) yield return null;

            trial.width = Screen.width;
            trial.height = Screen.height;
            intervals.Clear();
            int focus = 0;
            bool stable = true;
            double start = Now, previous = start, nextProbe = start;
            while (previous - start < FrameStudy.Duration)
            {
                Require(eye && eye.isActiveAndEnabled && room && !room.Suspended &&
                    (gallery ? room.GalleryVisible : room.EmergencyActive), "Room or view interrupted.");
                if (gallery && !report.reducedMotion)
                {
                    float angle = (float)((previous - start) / FrameStudy.Duration * 360);
                    eye.transform.rotation = Quaternion.AngleAxis(angle, Vector3.up) * initial;
                }
                if (previous >= nextProbe)
                {
                    ++trial.probes;
                    int near = 0, far = 0;
                    for (int i = 0; i < trial.castCount; ++i)
                    {
                        var actor = room.CastStage.Actors[i];
                        bool close = actor.CloseView.isVisible, distant = actor.FarView.isVisible;
                        if (close) ++near;
                        if (distant) ++far;
                        if (!gallery && actor.Slot == 0 && (close || distant) && room.LeadVisibleForStudy(eye))
                            ++trial.leadSeen;
                    }
                    trial.peakNear = Math.Max(trial.peakNear, near);
                    trial.peakFar = Math.Max(trial.peakFar, far);
                    nextProbe = previous + .25;
                }
                yield return null;
                double now = Now;
                intervals.Add((now - previous) * 1000);
                if (Application.isFocused) ++focus;
                stable &= Screen.width == trial.width && Screen.height == trial.height;
                previous = now;
            }
            trial.Summarize(intervals, focus, stable);
            if (gallery) report.lobby = trial;
            else report.rooms.Add(trial);
            eye = null;
        }

        sealed class StudyFault : Exception { internal StudyFault(string message) : base(message) {} }
        static void Require(bool pass, string message) { if (!pass) throw new StudyFault(message); }
        void CountErrors(string message, string stack, LogType type)
        {
            if (type == LogType.Error || type == LogType.Exception || type == LogType.Assert) ++report.errors;
        }

        void Abort(Exception error)
        {
            // Keep exception details and any local paths out of shareable timing reports.
            if (!(error is StudyFault)) Debug.LogException(error);
            Finish(error is StudyFault ? error.Message : "Unexpected diagnostic error. Check the local player log.");
        }

        void Finish(string failure)
        {
            if (finished) return;
            finished = true;
            Application.logMessageReceived -= CountErrors;
            int code = 2;
            try
            {
                if (pacingChanged)
                {
                    QualitySettings.vSyncCount = report.originalVSync;
                    Application.targetFrameRate = report.originalFrameLimit;
                    Application.runInBackground = wasBackground;
                }
                (steps as IDisposable)?.Dispose();
                steps = null;
                report.Close(failure);
                string file = FrameStudy.WriteOnce(Application.temporaryCachePath, JsonUtility.ToJson(report, true));
                Debug.Log("FIRST180_FRAME_BENCHMARK=" + file);
                code = report.exitCode;
            }
            catch (Exception error) { Debug.LogException(error); }
            finally { Application.Quit(code); }
        }
    }

    public partial class PracticeSession
    {
        internal void BeginFrameStudy()
        {
            if (Presenting || certification || dashboard || testMode || results.Count != 0 || pendingId >= 0)
                throw new InvalidOperationException("Expected a fresh process.");
            testMode = true; // Keep player input and profile writes disabled through process exit.
            best = new int[FrameStudy.Places];
            director = new EmergencyDirector(FrameStudy.Seed);
            UnityEngine.Random.InitState(FrameStudy.Seed);
        }
    }

    public partial class PracticeRoom
    {
        // Use the actual Training gate, including current head/chest, signs, walls and HUD.
        internal bool LeadVisibleForStudy(Camera camera) => LeadInView(camera);
    }
}
#endif
