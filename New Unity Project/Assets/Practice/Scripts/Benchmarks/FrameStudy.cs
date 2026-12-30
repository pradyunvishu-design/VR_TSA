#if FIRST180_FRAME_BENCHMARK && (UNITY_STANDALONE_WIN || UNITY_STANDALONE_OSX) && !UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Numerics;

namespace First180.Practice
{
    // Portable rules shared by the opt-in diagnostic player and the offline QA fixture.
    internal static class FrameStudy
    {
        internal const int Seed = 842, Places = 5, ViewCount = 12;
        internal const double Warmup = 3, Duration = 12, Budget = 1000d / 60;
        internal enum Request { Off, Unsafe, Lobby, Full }

        internal static Request Parse(string[] args)
        {
            bool Has(string key) => Array.IndexOf(args, key) >= 0;
            if (!Has("-first180-frame-benchmark")) return Request.Off;
            if (!Has("-no-xr") || Has("-nographics") || Has("-batchmode") || Has("-quit")) return Request.Unsafe;
            return Has("-first180-lobby-only") ? Request.Lobby : Request.Full;
        }

        // Try the central aisle first. Alternate left/right before trying a reverse angle.
        // The fixed eye stays within the authored 3.2 m inspection distance.
        internal static Vector3 Eye(float x, float z, int choice)
        {
            if ((uint)choice >= ViewCount) throw new ArgumentOutOfRangeException(nameof(choice));
            int step = (choice + 1) / 2 * ((choice & 1) == 1 ? 1 : -1);
            double angle = Math.Atan2(-x * .5, 3) + step * Math.PI / 6;
            return new Vector3(x + 2.75f * (float)Math.Sin(angle), 1.67f, z - 2.75f * (float)Math.Cos(angle));
        }

        [Serializable]
        internal sealed class Sample
        {
            public string scene;
            public int id = -1, visitSeed, mark = -1, variant, view = -1, castCount;
            public bool concourse;
            public float eyeX, eyeY, eyeZ;
            public int width, height, samples, probes, leadSeen, peakNear, peakFar;
            public double loadSeconds, arrivalSeconds, elapsedSeconds, averageFps, p50ms, p95ms, p99ms,
                peakMs, framesWithinBudgetPercent, focusedFramePercent;
            public bool pass60AtP95, valid;
            public string problem;

            internal void Summarize(List<double> ms, int focused, bool sameWindow)
            {
                if (problem != null) throw new InvalidOperationException("Sample already closed.");
                int within = 0;
                samples = ms.Count;
                foreach (double interval in ms)
                {
                    if (!(interval > 0) || !double.IsFinite(interval))
                        throw new InvalidOperationException("Nonpositive or invalid frame interval.");
                    elapsedSeconds += interval / 1000;
                    if (interval <= Budget) ++within;
                }
                if (samples > 0)
                {
                    ms.Sort();
                    double Rank(int pct) => ms[(int)Math.Ceiling(pct * (double)samples / 100) - 1];
                    averageFps = samples / elapsedSeconds;
                    p50ms = Rank(50);
                    p95ms = Rank(95);
                    p99ms = Rank(99);
                    peakMs = ms[samples - 1];
                    framesWithinBudgetPercent = 100d * within / samples;
                    focusedFramePercent = 100d * focused / samples;
                }
                problem = samples < 120 || elapsedSeconds < Duration - .000001 ? "Incomplete frame window." :
                    focused != samples ? "Application focus changed." :
                    !sameWindow || width < 1 || height < 1 ? "Window changed." :
                    probes < 36 ? "Incomplete coverage probes." :
                    id >= 0 && (leadSeen > probes || leadSeen * 4 < probes * 3)
                        ? "Insufficient sight of the patient." : "";
                valid = problem.Length == 0;
                pass60AtP95 = valid && p95ms <= Budget;
            }
        }

        // 0 = requested scope within budget, 2 = invalid/incomplete, 3 = valid timing miss.
        // A lobby-only capture cannot be represented as a five-room pass.
        [Serializable]
        internal sealed class Report
        {
            public string schema = "pulse.desktop.frames.v2";
            public string utc, unity, platform, processor, gpu, api, quality, windowMode, exitReason;
            public int desktopWidth, desktopHeight, originalVSync, benchmarkVSync, originalFrameLimit, errors;
            public int seed = Seed, exitCode = 2;
            public double desktopHz, warmupSeconds = Warmup, sampleSeconds = Duration, targetMs = Budget;
            public bool testMode, lobbyOnly, reducedMotion, complete, valid, fullPass;
            public Sample lobby;
            public List<Sample> rooms = new List<Sample>(Places * 2);

            internal int Close(string failure)
            {
                complete = string.IsNullOrEmpty(failure) && lobby != null && lobby.id == -1 &&
                    rooms.Count == (lobbyOnly ? 0 : Places * 2);
                if (!complete) return Invalid(failure ?? "Incomplete traversal.");
                if (!testMode || errors != 0 || benchmarkVSync != 0)
                    return Invalid("Non-isolated session, Unity error or invalid pacing configuration.");
                if (!lobby.valid) return Invalid(lobby.problem);
                bool within = lobby.pass60AtP95;
                for (int i = 0; i < rooms.Count; ++i)
                {
                    var run = rooms[i];
                    if (run == null || run.id != i / 2 || run.concourse != (run.mark == 3) ||
                        (uint)run.mark > 3u || (uint)run.variant > 1u || (uint)run.view >= ViewCount ||
                        ((i & 1) != 0 && rooms[i - 1].concourse == run.concourse))
                        return Invalid("Room or paired wing missing.");
                    if (!run.valid) return Invalid(run.scene + " / " + run.problem);
                    if (run.width != lobby.width || run.height != lobby.height)
                        return Invalid("Resolution changed between samples.");
                    within &= run.pass60AtP95;
                }
                valid = true;
                fullPass = !lobbyOnly && within;
                exitReason = (lobbyOnly ? "Lobby only. " : "Gallery and both wings of all five rooms. ") +
                    (within ? "P95 within desktop budget." : "Desktop P95 budget missed.");
                return exitCode = within ? 0 : 3;
            }

            int Invalid(string cause)
            {
                valid = fullPass = false;
                exitReason = cause;
                return exitCode = 2;
            }
        }

        internal static string WriteOnce(string cacheRoot, string json)
        {
            if (string.IsNullOrEmpty(cacheRoot) || !Path.IsPathRooted(cacheRoot))
                throw new IOException("No temporary directory.");
            string directory = Path.Combine(cacheRoot, "PulseFrameStudy", Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(directory);
            string file = Path.Combine(directory, "frame-results.json");
            using (var stream = new FileStream(file, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            using (var writer = new StreamWriter(stream)) writer.Write(json);
            return file;
        }
    }
}
#endif
