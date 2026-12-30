using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice.Editor
{
    // The diagnostics share an Editor with the learner. Never rely on just the
    // active scene's dirty flag or close a prefab stage to service a checkpoint.
    internal static class PracticeSceneSafety
    {
        internal static string PathFor(string name)
        {
            if (name == "TrainingHub") return "Assets/Practice/Scenes/TrainingHub.unity";
            if (name == "FIRST180_Lobby") return "Assets/Scenes/FIRST180_Lobby.unity";
            foreach (var item in ScenarioCatalog.All)
                if (item.scene == name) return "Assets/Practice/Scenes/" + item.scene + ".unity";
            throw new InvalidOperationException("Choose TrainingHub, FIRST180_Lobby or a saved PULSE scenario.");
        }

        internal static void RequireClean()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isPlaying)
                throw new InvalidOperationException("Wait for Edit Mode before switching scenes.");
            if (StageUtility.GetCurrentStageHandle() != StageUtility.GetMainStageHandle())
                throw new InvalidOperationException("Finish editing the prefab and return to the main stage first.");
            for (int i = 0; i < SceneManager.sceneCount; ++i)
            {
                var scene = SceneManager.GetSceneAt(i);
                if (scene.isDirty)
                    throw new InvalidOperationException("Save or resolve edits in " + scene.name + " first. No scene was closed.");
            }
        }

        // Only for the explicit editor verification menu. If a check throws,
        // the saved scene set and the original active scene still come back.
        internal static void WithSavedSetup(Action checks)
        {
            RequireClean();
            var before = EditorSceneManager.GetSceneManagerSetup();
            bool restore = before.Length != 0 && Array.TrueForAll(before, s => !string.IsNullOrEmpty(s.path));
            if (!restore && !Application.isBatchMode)
                throw new InvalidOperationException("Open a saved scene before running a multi-scene verification.");
            try { checks(); }
            finally
            {
                if (restore)
                {
                    RequireClean();
                    EditorSceneManager.RestoreSceneManagerSetup(before);
                }
            }
        }

        // SessionState survives script reloads but clears when Unity exits.
        // Remember the last local request across launches as well. Both files
        // live outside Assets and are ignored by Git. Never poll in batch mode.
        internal static bool Claim(string path, string id)
        {
            if (Application.isBatchMode || string.IsNullOrWhiteSpace(id)) return false;
            string receipt = Path.ChangeExtension(path, ".last");
            if (File.Exists(receipt) && File.ReadAllText(receipt) == id) return false;
            File.WriteAllText(receipt, id);
            return true;
        }
    }
}
