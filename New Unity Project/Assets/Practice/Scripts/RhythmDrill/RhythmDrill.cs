using UnityEngine;

namespace First180.Practice
{
    /// <summary>A local cadence exercise. Never creates a case or modifies training credit.</summary>
    public sealed partial class RhythmDrill : MonoBehaviour
    {
        enum Page { Ready, Running, Paused, Finished }
        enum Source { None, Keyboard, Mouse, Trigger, Motion }

        sealed class Controller
        {
            internal Transform aim, hand;
            internal LineRenderer line;
            internal HandInput sample;
            internal int frame = -1;
            internal bool current => frame == Time.frameCount && sample.tracked && aim && hand && line;
            internal bool trigger, upper, lower, neutral;
            internal AirStroke air;
        }

        static RhythmDrill live;
        static int releaseFrame = -1;
        public static bool Active => live;
        public static bool BlockInput => Active || Time.frameCount == releaseFrame ||
            (releaseFrame >= 0 && Time.frameCount == releaseFrame + 1);

        PracticeRoom room;
        PracticeSession session;
        Camera eye;
        readonly Controller[] controllers = { new(), new() };
        readonly CadenceRound round = new();
        Page page;
        Source input;
        int primary = -1, inhibit;
        bool xr, motion, click = true, lost, desktopRest;
        double lastTime;
        AudioSource guide;
        AudioClip sample;
        CursorLockMode oldLock;
        bool oldCursor;

        public static void Open(PracticeRoom room)
        {
            var session = PracticeSession.Instance;
            if (Active || !room || room.scenarioId >= 0 || room.Paused || !session ||
                session.loading || session.Presenting || session.dashboard || !Camera.main) return;
            var host = new GameObject("PULSE • CPR rhythm practice");
            host.transform.SetParent(room.transform, true);
            var drill = host.AddComponent<RhythmDrill>();
            live = drill;
            drill.room = room;
            drill.session = session;
            drill.eye = Camera.main;
            drill.xr = VRInteractionManager.Active;
            drill.oldLock = Cursor.lockState;
            drill.oldCursor = Cursor.visible;
            drill.FreeCursor();
            try
            {
                drill.ClickTrack();
                drill.Build();
                drill.Place();
                drill.SetPage(Page.Ready);
            }
            catch
            {
                Close();
                throw;
            }
        }

        public static void Close()
        {
            if (!live) return;
            var host = live.gameObject;
            host.SetActive(false);
            Destroy(host);
        }

        internal static void Track(int index, HandInput sample, Transform aim, Transform hand, LineRenderer line)
        {
            if (line && hand)
            {
                line.SetPosition(0, hand.position);
                line.SetPosition(1, hand.position);
            }
            if (!live || (uint)index > 1) return;
            var controller = live.controllers[index];
            controller.frame = Time.frameCount;
            controller.sample = sample;
            controller.aim = aim;
            controller.hand = hand;
            controller.line = line;
        }

        void FreeCursor()
        {
            if (xr) return;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void OnDisable()
        {
            if (live != this) return;
            live = null;
            releaseFrame = Time.frameCount;
            if (guide) guide.Stop();
            foreach (var c in controllers)
                if (c.line) c.line.SetPosition(1, c.line.GetPosition(0));
            Cursor.lockState = oldLock;
            Cursor.visible = oldCursor;
        }

        void OnDestroy()
        {
            if (sample) Destroy(sample);
        }

        // One short, original metronome click. A loop of exactly 12,000 samples at
        // 22 kHz keeps the beat independent of dropped frames and device refresh.
        void ClickTrack()
        {
            const int frequency = 22000;
            var wave = new float[12000];
            uint seed = 47;
            for (int i = 0; i < 750; ++i)
            {
                float t = i / (float)frequency;
                seed = unchecked(1664525u * seed + 1013904223u);
                float knock = (seed >> 16) / 32768f - 1;
                wave[i] = Mathf.Min(1, i / 15f) * Mathf.Exp(-215 * t) *
                    (.65f * Mathf.Sin(t * 5400) + .23f * Mathf.Sin(t * 8970) + knock * .09f);
            }
            sample = AudioClip.Create("Practice click", wave.Length, 1, frequency, false);
            sample.SetData(wave, 0);
            guide = gameObject.AddComponent<AudioSource>();
            guide.playOnAwake = false;
            guide.spatialBlend = 0;
            guide.clip = sample;
            guide.loop = true;
            guide.volume = .4f * session.options.Mix(Choice.Action);
        }

        void RequireRelease()
        {
            inhibit = Time.frameCount;
            desktopRest = false;
            foreach (var c in controllers)
            {
                c.neutral = false;
                c.air = default;
            }
        }

        void SetPage(Page next)
        {
            page = next;
            RequireRelease();
            guide.Stop();
            if (next == Page.Running)
            {
                lastTime = Time.unscaledTimeAsDouble;
                if (click && session.MasterGain > 0 && guide.volume > 0)
                {
                    guide.timeSamples = (int)(round.Elapsed * sample.frequency % sample.samples);
                    guide.Play();
                }
            }
            else if (next == Page.Paused) round.Interrupt();
            else if (next == Page.Finished) SaveBest();
            Refresh();
            Paint(true);
        }

        void MainAction()
        {
            if (page == Page.Running) { SetPage(Page.Paused); return; }
            if (page != Page.Paused)
            {
                round.Reset();
                input = xr ? motion ? Source.Motion : Source.Trigger : Source.None;
            }
            primary = -1;
            lost = false;
            SetPage(Page.Running);
        }

        void ResetReady()
        {
            round.Reset();
            input = Source.None;
            lost = false;
            SetPage(Page.Ready);
        }

        string BestKey => "Pulse.Local.Rhythm.1." + input;
        void SaveBest()
        {
            if (session.testMode || round.Count == 0 || round.Longest <= PlayerPrefs.GetInt(BestKey, 0)) return;
            PlayerPrefs.SetInt(BestKey, round.Longest);
            PlayerPrefs.Save();
        }

        void LostTracking()
        {
            if (page != Page.Running) return;
            lost = true;
            SetPage(Page.Paused);
        }

        void OnApplicationPause(bool paused) => OnApplicationFocus(!paused);
        void OnApplicationFocus(bool focused)
        {
            if (live != this || !eye || panel == null) return;
            RequireRelease();
            if (!focused) LostTracking();
            else { FreeCursor(); Place(); }
        }

        bool ControllerInput()
        {
            bool strike = false;
            if (page == Page.Running && (primary >= 0 ? !controllers[primary].current :
                !controllers[0].current && !controllers[1].current)) LostTracking();
            for (int side = 0; side < 2; ++side)
            {
                var c = controllers[side];
                if (!c.current)
                {
                    c.neutral = false;
                    c.air = default;
                    ClearPointer(side);
                    continue;
                }
                var h = c.sample;
                bool down = h.trigger && !c.trigger;
                bool pause = (h.upper || h.menu) && !c.upper;
                bool center = h.lower && !c.lower;
                c.trigger = h.trigger;
                c.upper = h.upper || h.menu;
                c.lower = h.lower;
                if (h.Neutral) c.neutral = true;
                if (c.neutral && Time.frameCount > inhibit)
                {
                    if (center) Place();
                    if (pause && (page == Page.Running || page == Page.Paused))
                    {
                        MainAction();
                        return false;
                    }
                }
                if (page != Page.Running)
                {
                    Point(side, new Ray(c.aim.position, c.aim.forward), down && c.neutral, c.line);
                    if (!live || inhibit == Time.frameCount) return false;
                    continue;
                }
                ClearPointer(side);
                if (!c.neutral || primary >= 0 && side != primary) continue;
                if (motion ? c.air.Sample(c.hand.position.y, h.grip) : down)
                {
                    primary = side;
                    strike = true;
                }
            }
            return strike;
        }

        bool DesktopInput()
        {
            if (!PracticeInput.Held(KeyCode.Space) && !PracticeInput.MouseHeld(0) &&
                !PracticeInput.Held(KeyCode.Return)) desktopRest = true;
            if (PracticeInput.Down(KeyCode.Escape))
            {
                if (page == Page.Running) MainAction();
                else Close();
                return false;
            }
            bool space = PracticeInput.Down(KeyCode.Space);
            bool mouse = PracticeInput.MouseDown(0);
            bool button = Point(0, eye.ScreenPointToRay(PracticeInput.Pointer), desktopRest && mouse, null);
            if (!live || !desktopRest || Time.frameCount <= inhibit) return false;
            if (PracticeInput.Down(KeyCode.Return) || (page != Page.Running && space))
            {
                MainAction();
                return false;
            }
            if (page != Page.Running) return false;
            if (space && input != Source.Mouse) input = Source.Keyboard;
            else if (mouse && !button && input != Source.Keyboard) input = Source.Mouse;
            else return false;
            return true;
        }

        void Update()
        {
            if (!eye || !room || !session || session.loading || session.Presenting ||
                xr != VRInteractionManager.Active) { Close(); return; }
            if (!Application.isFocused && !session.testMode) { LostTracking(); return; }
            if (!xr) Place();
            if (Time.frameCount <= inhibit) return;
            bool strike = xr ? ControllerInput() : DesktopInput();
            if (!live || page != Page.Running || Time.frameCount <= inhibit) return;
            double now = Time.unscaledTimeAsDouble;
            if (now - lastTime > .5) { LostTracking(); return; }
            bool hit = round.Advance(round.Elapsed + System.Math.Max(0, now - lastTime), strike);
            lastTime = now;
            if (round.Complete) SetPage(Page.Finished);
            else Paint(hit);
        }

#if UNITY_EDITOR
        // Capture an isolated practice attempt using the same timing and display path.
        // No best is saved during a test session.
        public static void Preview(float bpm, float seconds)
        {
            if (!live || !live.session.testMode || !float.IsFinite(bpm) || bpm < 30 || bpm > 300 ||
                !float.IsFinite(seconds)) return;
            var d = live;
            d.ResetReady();
            d.MainAction();
            d.input = Source.Keyboard;
            double end = Mathf.Clamp(seconds, 0, (float)CadenceRound.Duration);
            for (double t = 0; t < end; t += 60d / bpm) d.round.Advance(t, true);
            d.round.Advance(end, false);
            d.SetPage(d.round.Complete ? Page.Finished : Page.Running);
        }
#endif
    }
}
