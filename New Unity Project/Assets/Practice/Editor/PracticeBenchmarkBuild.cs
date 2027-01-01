using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace First180.Practice.Editor
{
    public static class PracticeBenchmarkBuild
    {
        [MenuItem("PULSE/Diagnostics/Build Windows frame benchmark")]
        public static void Build()
        {
            string folder = Path.Combine(Path.GetTempPath(), "FIRST180-PracticeBenchmark");
            BuildDesktop(BuildTarget.StandaloneWindows64, Path.Combine(folder, "FIRST180-Benchmark.exe"), true);
        }

        [MenuItem("PULSE/Diagnostics/Build Mac frame benchmark")]
        public static void BuildMac()
        {
            string folder = Path.Combine(Path.GetTempPath(), "Pulse-MacBenchmark");
            BuildDesktop(BuildTarget.StandaloneOSX, Path.Combine(folder, "Pulse-Benchmark.app"), true);
        }

        [MenuItem("PULSE/Build Windows practice player")]
        public static void BuildRelease()
        {
            var repository = Directory.GetParent(Application.dataPath).Parent.FullName;
            BuildDesktop(BuildTarget.StandaloneWindows64, Path.Combine(repository,"output","Windows","FIRST180.exe"), false);
        }

        [MenuItem("PULSE/Build Mac practice player")]
        public static void BuildMacRelease()
        {
            var repository = Directory.GetParent(Application.dataPath).Parent.FullName;
            var folder = Path.Combine(repository, "output", "Mac");
            if (Directory.Exists(Path.Combine(folder, "PULSE.app")) || File.Exists(Path.Combine(folder, "PULSE.app")))
                folder = Path.Combine(folder, DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            BuildDesktop(BuildTarget.StandaloneOSX, Path.Combine(folder, "PULSE.app"), false);
        }

        static void BuildDesktop(BuildTarget target, string outputPath, bool diagnostic)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Finish Play mode and any other build first.");
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Standalone, target))
                throw new InvalidOperationException("Missing Unity platform support for " + target);
            var scenes = EditorBuildSettings.scenes.Where(x => x.enabled).Select(x => x.path).ToArray();
            var ids = scenes.Select(path => Path.GetFileNameWithoutExtension(path)).ToArray();
            if (ids.FirstOrDefault() != ScenarioCatalog.Hub || !ids.Contains("FIRST180_Lobby") ||
                ScenarioCatalog.All.Any(s => !ids.Contains(s.scene)) || scenes.Any(path => !File.Exists(path)))
                throw new InvalidOperationException("Enable TrainingHub first, FIRST180_Lobby and all five scenario scenes.");
            Directory.CreateDirectory(Path.GetDirectoryName(outputPath));
            var build = BuildPipeline.BuildPlayer(new BuildPlayerOptions
            {
                scenes = scenes,
                target = target,
                locationPathName = outputPath,
                options = BuildOptions.None,
                extraScriptingDefines = diagnostic ? new[] {"FIRST180_FRAME_BENCHMARK"} : Array.Empty<string>()
            });
            if (build.summary.result != BuildResult.Succeeded)
                throw new InvalidOperationException(target + " player build " + build.summary.result + " (" + build.summary.totalErrors + " errors).");
#if UNITY_EDITOR_OSX
            // A successful Unity build can still contain a failed post-build signature.
            if (target == BuildTarget.StandaloneOSX)
            {
                var verify = new System.Diagnostics.ProcessStartInfo("/usr/bin/codesign", "--verify --deep --strict .")
                {
                    WorkingDirectory = outputPath, UseShellExecute = false, RedirectStandardError = true
                };
                using (var process = System.Diagnostics.Process.Start(verify))
                {
                    string error = process.StandardError.ReadToEnd();
                    process.WaitForExit();
                    if (process.ExitCode != 0)
                        throw new InvalidOperationException("Mac player signature check failed. " + error);
                }
            }
#endif
            string marker = diagnostic ? "FIRST180_FRAME_BENCHMARK_BUILT=" :
                target == BuildTarget.StandaloneOSX ? "PULSE_MAC_RELEASE_BUILT=" : "FIRST180_WINDOWS_RELEASE_BUILT=";
            Debug.Log(marker + build.summary.outputPath);
        }
    }
}
