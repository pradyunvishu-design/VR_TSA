using System;
using System.IO;
using System.Linq;
using System.Reflection;
using UnityEditor;
using UnityEditor.Build.Profile;
using UnityEngine;

namespace First180.Practice.Editor
{
    // Profile-local input override. A desktop checkout must never need Both switched
    // off globally or have its current build target changed by the setup menu.
    public static class PulsePlatformQuestProfile
    {
        internal const string ProfileName = "PULSE Quest 3 and 3S";
        const string Manual = "In Build Profiles, add Player Settings to the inactive PULSE Android profile " +
            "and select Input System Package (New) under Active Input Handling. Leave global settings unchanged.";

        [MenuItem("PULSE/Platforms/Prepare Quest input profile")]
        public static void Prepare()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Prepare the profile outside Play Mode and active builds.");
            if (!PulsePlatformXR.AndroidInstalled || !PulsePlatformXR.QuestPlayerReady())
            {
                Debug.LogWarning("Check Android Build Support and the Android player settings first.");
                return;
            }
            var profiles = BuildProfile.GetAllBuildProfiles().Where(p => p && IsNamedProfile(p)).ToArray();
            if (profiles.Length > 1)
            {
                Debug.LogWarning("Multiple PULSE Quest profiles found. Resolve duplicate names in Build Profiles first.");
                return;
            }
            if (profiles.Length == 1)
            {
                PrepareOverride(profiles[0]);
                return;
            }
            var android = BuildProfile.GetInstalledPlatformModules().Where(p =>
                string.Equals(p.displayName, "Android", StringComparison.OrdinalIgnoreCase)).ToArray();
            if (android.Length != 1)
            {
                Debug.LogWarning("Create a single Android build profile named " + ProfileName + ". " + Manual);
                return;
            }
            BuildProfile.CreateBuildProfile(android[0].platformGuid, ProfileName, PrepareOverride);
        }

        static bool IsNamedProfile(BuildProfile profile) =>
            Path.GetFileNameWithoutExtension(AssetDatabase.GetAssetPath(profile)) == ProfileName;

        static void PrepareOverride(BuildProfile profile)
        {
            if (!profile || !IsNamedProfile(profile) || BuildProfile.GetActiveBuildProfile() == profile)
            {
                Debug.LogWarning("Select a different active profile before preparing the PULSE Quest profile.");
                return;
            }
            using (var asset = new SerializedObject(profile))
            {
                var target = asset.FindProperty("m_BuildTarget");
                if (target == null || target.intValue != (int)BuildTarget.Android)
                {
                    Debug.LogWarning("Only the dedicated PULSE Android profile can be updated.");
                    return;
                }
            }

            try
            {
                if (!SetProfileInput(profile))
                {
                    Debug.LogWarning(Manual, profile);
                    return;
                }
                Selection.activeObject = profile;
                Debug.Log("Quest profile ready. Activate it in Build Profiles before building, then accept any " +
                    "Unity restart prompt. Return to a desktop profile for keyboard and mouse testing.", profile);
            }
            catch (Exception error)
            {
                Debug.LogWarning($"Could not verify the Quest input override ({error.GetType().Name}). " + Manual, profile);
            }
        }

        // Unity 6000.5 GetComponent<PlayerSettings>() returns global settings if an override
        // is missing. Use the same clone and serialization methods as its Build Profiles UI.
        // Refuse unknown editor layouts and confirm isolation before touching the input field.
        static bool SetProfileInput(BuildProfile profile)
        {
            if (!Application.unityVersion.StartsWith("6000.5.", StringComparison.Ordinal)) return false;
            const BindingFlags local = BindingFlags.Instance | BindingFlags.NonPublic;
            var type = typeof(BuildProfile);
            var clone = type.GetMethod("CreatePlayerSettingsFromGlobal", local);
            var save = type.GetMethod("SerializePlayerSettings", local);
            var getter = type.GetProperty("playerSettings", local);
            var global = type.GetMethod("GetGlobalPlayerSettings", BindingFlags.Static | BindingFlags.NonPublic)
                ?.Invoke(null, null) as PlayerSettings;
            if (!global || clone == null || save == null || getter == null) return false;

            if (!(getter.GetValue(profile) is PlayerSettings)) clone.Invoke(profile, null);
            var settings = getter.GetValue(profile) as PlayerSettings;
            if (!settings || settings == global || settings != profile.GetComponent<PlayerSettings>()) return false;
            using var serialized = new SerializedObject(settings);
            var input = serialized.FindProperty("activeInputHandler");
            if (input == null) return false;
            if (input.intValue != 1)
            {
                input.intValue = 1;
                serialized.ApplyModifiedPropertiesWithoutUndo();
                save.Invoke(profile, null);
                EditorUtility.SetDirty(profile);
            }
            AssetDatabase.SaveAssetIfDirty(profile);
            using var saved = new SerializedObject(profile);
            var yaml = saved.FindProperty("m_PlayerSettingsYaml.m_Settings");
            if (yaml == null || !yaml.isArray) return false;
            for (int i = 0; i < yaml.arraySize; i++)
            {
                var line = yaml.GetArrayElementAtIndex(i).FindPropertyRelative("line");
                if (line != null && line.stringValue.TrimStart('|', ' ').TrimEnd() == "activeInputHandler: 1")
                    return true;
            }
            return false;
        }
    }
}
