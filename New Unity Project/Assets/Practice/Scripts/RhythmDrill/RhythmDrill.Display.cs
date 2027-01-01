using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public sealed partial class RhythmDrill
    {
        const float Width = 1280, Height = 832, Axis = 516, Span = 690;
        PulseSurface panel;
        FocusSurface focus;
        readonly SpatialButton[] hover = new SpatialButton[2];
        SpatialButton option, sound, main, exit;
        Text mainText, optionText, soundText, exitText, guideText, rateText, timing, status, current,
            accuracy, streak, sampleText, tallyLabel, rateLabel, pulseLabel, paceLabel;
        RhythmGraphic trace, pad;
        Image needle, clock, targetBeat;
        int lastSeconds = -1, lastRate = -1;
        bool pulseOn, padOn;
        bool CanHear => session.MasterGain > 0 && guide.volume > 0;

        void Place()
        {
            const float distance = 1.45f;
            var head = eye.transform;
            var root = panel.root;
            float h = 2f * distance * Mathf.Tan(eye.fieldOfView * .5f * Mathf.Deg2Rad);
            float scale = xr ? .00149f : Mathf.Min(h / Height, h * eye.aspect / Width) * .915f;
            root.localScale = Vector3.one * scale;
            root.SetPositionAndRotation(head.position + head.forward * distance, head.rotation);
        }

        SpatialButton Control(string name, float x, float w, bool bright, System.Action action, out Text label)
        {
            var button = panel.Press(name, x, 727, w, 77, bright ? Mint : Sea, action);
            button.GetComponent<BoxCollider>().enabled = false;
            label = panel.Print(name + " label", name, x, 727, w, 77, 26, bright ? Ink : Paper,
                true, TextAnchor.MiddleCenter);
            return button;
        }

        void Build()
        {
            panel = new PulseSurface(transform, "CPR • cadence station", Vector3.zero, .001f, Width, Height);
            panel.Frame("Rim", 2);
            panel.Strip("Practice desk", 27, 117, 410, 510, Rail);
            panel.Strip("Title rule", 28, 91, 1224, 2, Hairline);
            panel.Strip("Time track", 28, 91, 1224, 4, Deep);
            clock = panel.Strip("Round time", 28, 91, 1224, 4, Mint);
            panel.Print("Title", "CPR rhythm", 40, 12, 269, 66, 42, Paper, true);
            panel.Print("Scope", "Adult practice    /    Timing only", 330, 17, 524, 60, 26, Dim);
            status = panel.Print("State", "", 860, 17, 216, 60, 25, Mint, true, TextAnchor.MiddleRight);
            timing = panel.Print("Timer", "0:30", 1086, 12, 150, 66, 43, Paper, true, TextAnchor.MiddleRight);

            RhythmGraphic.Place(panel, RhythmGraphic.Part.Manikin, 53, 128, 360, 416, round);
            pad = RhythmGraphic.Place(panel, RhythmGraphic.Part.Disc, 193,352,80,80,round);
            pad.color = Mint;
            pad.enabled = false;
            pulseLabel = panel.Print("Beat label", "", 53, 553, 360, 44, 24, Dim, true, TextAnchor.MiddleCenter);
            targetBeat = panel.Strip("Beat flash", 112, 604, 241, 6, Mint);

            rateText = panel.Print("Rate", "", 489, 106, 157, 101, 78, Paper, true);
            rateLabel = panel.Print("Units", "", 662, 134, 288, 52, 26, Dim);
            paceLabel = panel.Print("Feedback", "", 942, 128, 284, 62, 29, Mint, true, TextAnchor.MiddleRight);
            panel.Strip("Gauge", Axis, 236, Span, 18, Sea);
            panel.Strip("100 to 120", Axis+Span*.4f, 236, Span*.2f, 18, Mint);
            for (int i=0; i<=10; i++)
            {
                float x = Axis + i*Span/10;
                bool major = i%2 == 0;
                panel.Strip("Graduation", x-1.5f, 257, 3, major ? 14 : 7, major ? Dim : Hairline);
                if (major)
                    panel.Print("Dial", (60+i*10).ToString(), x-40, 275, 80, 38, 24,
                        i == 4 || i == 6 ? Mint : Dim, true, TextAnchor.MiddleCenter);
            }
            needle = panel.Strip("Rate needle", Axis, 215, 8, 56, Paper);
            panel.Print("Trace label", "Interval history", 490, 320, 288, 37, 24, Dim, true);
            panel.Print("Target", "Target    100 – 120 / min", 780, 320, 448, 37, 24, Mint, false, TextAnchor.MiddleRight);
            panel.Strip("Graph background", Axis-13, 373, Span+26, 130, Rail);
            trace = RhythmGraphic.Place(panel, RhythmGraphic.Part.Trace, Axis, 378, Span, 120, round);
            sampleText = panel.Print("No samples", "", Axis, 378, Span, 120, 25, Paper, true, TextAnchor.MiddleCenter);
            for (int i = 0; i <= 3; i++)
                panel.Print("Seconds", i*10+" s", Axis + i*Span/3f - 38, 506, 76, 35, 20, Dim, false, TextAnchor.MiddleCenter);
            panel.Print("Accuracy", "In range", 493, 548, 211, 32, 23, Dim);
            accuracy = panel.Print("Accuracy value", "", 492, 579, 218, 51, 37, Paper, true);
            panel.Print("Streak", "Best streak", 747, 548, 241, 32, 23, Dim);
            streak = panel.Print("Streak value", "", 747, 579, 232, 51, 37, Paper, true);
            tallyLabel = panel.Print("Tally label", "Intervals", 1004, 548, 217, 32, 23, Dim);
            current = panel.Print("Tally", "", 1004, 579, 218, 51, 37, Paper, true);
            guideText = panel.Print("Instructions", "", 32, 635, 1216, 84, 25, Paper, false, TextAnchor.MiddleCenter, true);

            exit = Control("Back to hub", 28, 230, false, Close, out exitText);
            option = Control("Input", 276, 310, false, ChangeInput, out optionText);
            sound = Control("Click", 604, 280, false, ToggleSound, out soundText);
            main = Control("Start round", 902, 350, true, MainAction, out mainText);
            focus = FocusSurface.Mount(panel, true);
        }

        void ChangeInput()
        {
            if (page == Page.Running) return;
            if (page == Page.Paused || page == Page.Finished) { ResetReady(); return; }
            if (!xr) return;
            motion = !motion;
            Refresh();
        }

        void ToggleSound()
        {
            if (!CanHear) return;
            click = !click;
            if (page == Page.Running)
            {
                if (!click) guide.Stop();
                else
                {
                    guide.timeSamples = (int)(round.Elapsed * sample.frequency % sample.samples);
                    guide.Play();
                }
            }
            Refresh();
        }

        void Refresh()
        {
            bool running = page == Page.Running;
            bool paused = page == Page.Paused;
            bool done = page == Page.Finished;
            status.text = paused ? "Paused" : done ? "Round complete" : running ? "Time left" : "Ready";
            mainText.text = paused ? "Resume" : done ? "Try again" : running ? "Pause" : "Start round";
            optionText.text = done || paused ? "Round setup" : xr ?
                motion ? "Grip + motion" : "Trigger taps" : "Space or click";
            option.SetAvailable(!running && (done || paused || xr));
            soundText.text = !CanHear ? "Audio muted" : click ? "Click   110 BPM" : "Click off";
            sound.SetAvailable(CanHear);
            pulseLabel.text = done ? "Practice only" : "Beat     110 / min";
            string prompt = xr ? motion ? "Hold grip. Move one hand down and back up in open air." :
                "Squeeze and release one trigger with the pulse." :
                "Tap Space or click with the pulse. Use the same input all round.";
            if (done)
            {
                int best = session.testMode || input == Source.None ? round.Longest : PlayerPrefs.GetInt(BestKey, 0);
                string result = round.Count == 0 ? "No intervals recorded. Try a new round with at least two taps." :
                    round.Matched + " of " + round.Count + " intervals on pace.    " +
                    (session.testMode ? "Practice preview" : input + " best streak    " + best);
                guideText.text = result + "\nTiming only. Depth, force and recoil are not measured.";
            }
            else if (paused)
                guideText.text = lost ? "Tracking interrupted. Resume when ready. The next tap starts a fresh interval." :
                    "Your time is paused. Resume or choose Round setup to change controls.";
            else if (running)
                guideText.text = prompt + (xr ? "\nUpper button pauses. Lower button recenters." : "\nEsc pauses the round.");
            else guideText.text = prompt + (xr ? "\nUse the input button to switch methods. Stay clear of nearby surfaces." :
                "\nFollow the visual beat for 30 seconds. Enter starts the round.");
            bool standby = running && xr;
            if (standby) mainText.text = "Upper button  /  Pause";
            exitText.text = standby ? "In practice" : "Back to hub";
            // While tapping with a controller the same trigger cannot accidentally exit.
            exit.SetAvailable(!standby);
            main.SetAvailable(!standby);
            if (standby) sound.SetAvailable(false);
            rateLabel.text = done ? "mean / min" : "beats / min";
            tallyLabel.text = done ? "Intervals" : "Current streak";
            lastSeconds = lastRate = -1;
            trace.SetVerticesDirty();
        }

        void Paint(bool changed)
        {
            bool running = page == Page.Running;
            bool done = page == Page.Finished;
            if (changed)
            {
                accuracy.text = round.Count == 0 ? "–" : round.Percent + "%";
                streak.text = round.Longest.ToString();
                current.text = (done ? round.Count : round.Streak).ToString();
                sampleText.text = round.Count > 0 ? "" : done ? "No timing data" :
                    round.SinceTap < double.PositiveInfinity ? "One more tap" : "Your rhythm will appear here";
                trace.SetVerticesDirty();
            }
            int sec = Mathf.CeilToInt((float)(CadenceRound.Duration-round.Elapsed));
            if (lastSeconds != sec)
            {
                timing.text = "0:" + sec.ToString("00");
                lastSeconds = sec;
            }
            float value = (float)round.Rate;
            if (done && round.Count > 0)
            {
                double sum = 0;
                for (int i=0; i<round.Count; i++) sum += round.Intervals[i];
                value = (float)(60 * round.Count / sum);
            }
            int number = Mathf.RoundToInt(value);
            if (number != lastRate)
            {
                lastRate = number;
                rateText.text = number > 0 ? number.ToString() : "–";
                bool match = CadenceRound.OnPace(number);
                paceLabel.text = number <= 0 ? (done ? "No reading" : "Find the beat") : match ? "In range" : number < 100 ? "Slow" : "Fast";
                paceLabel.color = number <= 0 ? Dim : match ? Mint : Brass;
            }
            needle.enabled = number > 0;
            if (needle.enabled)
                needle.rectTransform.anchoredPosition = new Vector2(Axis-4 + Span * RhythmGraphic.Normalize(value), -215);
            ResizeBar(clock, (float)(1224 * (1 - round.Elapsed / CadenceRound.Duration)));
            bool flash = running && round.Elapsed * CadenceRound.ClickRate / 60d % 1 < .24;
            if (flash != pulseOn || changed)
            {
                targetBeat.color = flash ? Mint : Sea;
                pulseLabel.color = flash ? Mint : Dim;
                pulseOn = flash;
            }
            bool contact = running && round.SinceTap < .19;
            if (contact != padOn || changed)
            {
                pad.enabled = contact;
                padOn = contact;
            }
            if (contact && !session.reducedMotion)
                pad.rectTransform.localScale = Vector3.one * (.72f + .25f * (float)(round.SinceTap / .19));
        }

        void ClearPointer(int index)
        {
            if (hover[index]) hover[index].SetHover(index, false);
            hover[index] = null;
            focus.Hide(index);
        }

        bool Point(int index, Ray ray, bool down, LineRenderer line)
        {
            SpatialButton target;
            if (line)
            {
                target = focus.Point(index, ray, out var end);
                line.SetPosition(0, ray.origin);
                line.SetPosition(1, end);
            }
            else target = focus.MouseTarget(ray);
            if (hover[index] != target)
            {
                if (hover[index]) hover[index].SetHover(index, false);
                hover[index] = target;
                if (target) target.SetHover(index, true);
            }
            if (down && target && target.Available)
            {
                // Reserve both controllers for a single selection, even if the
                // action did not change pages (sound and method switches).
                inhibit = Time.frameCount;
                target.Invoke();
            }
            return target;
        }
    }
}
