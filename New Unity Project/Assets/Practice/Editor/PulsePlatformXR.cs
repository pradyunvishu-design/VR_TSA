using System;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.XR.Management;
using UnityEditor.XR.OpenXR.Features;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features;
using UnityEngine.XR.OpenXR.Features.Interactions;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;

namespace First180.Practice.Editor
{
    // Explicit menu operations only. Never initialize an XR session or switch build targets here.
    public static class PulsePlatformXR
    {
        const string GroupMenu = "PULSE/Platforms/";
        const string LoaderAsset = "Assets/XR/Loaders/OpenXRLoader.asset";
        const string PackageAsset = "Assets/XR/Settings/OpenXR Package Settings.asset";
        static readonly BuildTargetGroup[] Groups = { BuildTargetGroup.Standalone, BuildTargetGroup.Android };

        static XRGeneralSettingsPerBuildTarget ProjectSettings()
        {
            if (!EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.k_SettingsKey,
                    out XRGeneralSettingsPerBuildTarget settings) || !settings)
                throw new InvalidOperationException("Restore the project's XR Plug-in Management settings first.");
            return settings;
        }

        [MenuItem(GroupMenu + "Check OpenXR configuration")]
        public static void Check()
        {
            var settings = ProjectSettings();
            var saved = AssetDatabase.LoadAllAssetsAtPath(PackageAsset).OfType<OpenXRSettings>().ToArray();
            foreach (var target in Groups)
            {
                var general = settings.SettingsForBuildTarget(target);
                var xr = saved.SingleOrDefault(x => x.name == target.ToString());
                bool valid = general && general.InitManagerOnStart && general.Manager &&
                    general.Manager.activeLoaders.OfType<OpenXRLoader>().Any() && xr &&
                    Enabled<OculusTouchControllerProfile>(xr) && Enabled<MetaQuestTouchPlusControllerProfile>(xr) &&
                    Enabled<MetaQuestTouchProControllerProfile>(xr);
                if (target == BuildTargetGroup.Android)
                    valid = valid && Enabled<MetaQuestFeature>(xr) &&
                        QuestDevices(xr.GetFeature<MetaQuestFeature>(), false) &&
                        xr.renderMode == OpenXRSettings.RenderMode.SinglePassInstanced;
                if (valid) Debug.Log($"PULSE {target} OpenXR configuration verified. Hardware requires a player test.");
                else Debug.LogWarning($"PULSE {target} OpenXR needs attention. Use PULSE > Platforms > Repair OpenXR configuration.");
            }
            if (!AndroidInstalled)
                Debug.LogWarning("Install Android Build Support for this Editor before preparing the Quest profile.");
            else if (!QuestPlayerReady())
                Debug.LogWarning("Check Android IL2CPP, ARM64, SDK 32/34 and Vulkan. Desktop graphics settings are independent.");
            else
                Debug.Log("Android player settings verified. Use the PULSE Quest input profile for a headset build.");
        }

        static bool Enabled<T>(OpenXRSettings xr) where T : OpenXRFeature
        {
            var feature = xr.GetFeature<T>();
            return feature && feature.enabled;
        }

        [MenuItem(GroupMenu + "Repair OpenXR configuration")]
        public static void Configure()
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || BuildPipeline.isBuildingPlayer)
                throw new InvalidOperationException("Leave Play Mode and finish active builds first.");
            var settings = ProjectSettings();
            var loader = AssetDatabase.LoadAssetAtPath<OpenXRLoader>(LoaderAsset);
            if (!loader) throw new InvalidOperationException("Restore " + LoaderAsset + " before repairing OpenXR.");

            foreach (var target in Groups)
            {
                bool android = target == BuildTargetGroup.Android;
                if (android && !AndroidInstalled) continue; // Preserve serialized Quest data on desktop-only machines.
                if (!settings.HasManagerSettingsForBuildTarget(target))
                {
                    settings.CreateDefaultManagerSettingsForBuildTarget(target);
                    EditorUtility.SetDirty(settings);
                }
                var general = settings.SettingsForBuildTarget(target);
                if (!general.InitManagerOnStart)
                {
                    general.InitManagerOnStart = true;
                    EditorUtility.SetDirty(general);
                }
                var manager = general.Manager;
                if (!manager.activeLoaders.OfType<OpenXRLoader>().Any())
                {
                    if (!manager.TryAddLoader(loader))
                        throw new InvalidOperationException($"Could not add OpenXR to {target}.");
                    EditorUtility.SetDirty(manager);
                }

                var xr = OpenXRSettings.GetSettingsForBuildTargetGroup(target);
                if (!xr || AssetDatabase.GetAssetPath(xr) != PackageAsset)
                    throw new InvalidOperationException($"Check the active OpenXR settings for {target}.");
                if (!xr.GetFeature<OculusTouchControllerProfile>() || !xr.GetFeature<MetaQuestTouchPlusControllerProfile>() ||
                    !xr.GetFeature<MetaQuestTouchProControllerProfile>() || (android && !xr.GetFeature<MetaQuestFeature>()))
                    FeatureHelpers.RefreshFeatures(target);

                Enable<OculusTouchControllerProfile>(xr);
                Enable<MetaQuestTouchPlusControllerProfile>(xr);
                Enable<MetaQuestTouchProControllerProfile>(xr);
                if (android)
                {
                    var quest = Enable<MetaQuestFeature>(xr);
                    if (!QuestDevices(quest, true)) throw new InvalidOperationException("Check the Quest support target list.");
                    if (xr.renderMode != OpenXRSettings.RenderMode.SinglePassInstanced ||
                        xr.latencyOptimization != OpenXRSettings.LatencyOptimization.PrioritizeInputPolling)
                    {
                        xr.renderMode = OpenXRSettings.RenderMode.SinglePassInstanced;
                        xr.latencyOptimization = OpenXRSettings.LatencyOptimization.PrioritizeInputPolling;
                        EditorUtility.SetDirty(xr);
                    }
                }
                else if (xr.GetFeature<ValveIndexControllerProfile>()) Enable<ValveIndexControllerProfile>(xr);
                AssetDatabase.SaveAssetIfDirty(manager);
                AssetDatabase.SaveAssetIfDirty(general);
                AssetDatabase.SaveAssetIfDirty(xr);
            }
            AssetDatabase.SaveAssetIfDirty(settings);
            Check();
        }

        static T Enable<T>(OpenXRSettings xr) where T : OpenXRFeature
        {
            var feature = xr.GetFeature<T>();
            if (!feature) throw new InvalidOperationException($"{typeof(T).Name} is missing for {xr.name}.");
            if (!feature.enabled)
            {
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
                AssetDatabase.SaveAssetIfDirty(feature);
            }
            return feature;
        }

        static bool QuestDevices(MetaQuestFeature feature, bool repair)
        {
            // Names match OpenXR 1.16.1 MetaQuestFeature.DeviceManifestName.
            if (repair)
            {
                feature.AddTargetDevice("eureka", "Quest 3", true);
                feature.AddTargetDevice("quest3s", "Quest 3S", true);
            }
            using var serialized = new SerializedObject(feature);
            var list = serialized.FindProperty("targetDevices");
            if (list == null || !list.isArray) return false;
            bool quest3 = false, quest3S = false;
            for (int i = 0; i < list.arraySize; i++)
            {
                var entry = list.GetArrayElementAtIndex(i);
                string name = entry.FindPropertyRelative("manifestName").stringValue;
                if (name == "eureka") quest3 = true;
                if (name == "quest3s") quest3S = true;
                bool supported = name == "eureka" || name == "quest3s";
                if (!supported && name != "quest" && name != "quest2" && name != "cambria") continue;
                var flag = entry.FindPropertyRelative("enabled");
                if (flag.boolValue == supported) continue;
                if (!repair) return false;
                flag.boolValue = supported;
            }
            if (repair && serialized.ApplyModifiedPropertiesWithoutUndo()) AssetDatabase.SaveAssetIfDirty(feature);
            return quest3 && quest3S;
        }

        internal static bool AndroidInstalled =>
            BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android);

        internal static bool QuestPlayerReady()
        {
            var apis = PlayerSettings.GetGraphicsAPIs(BuildTarget.Android);
            return PlayerSettings.GetScriptingBackend(NamedBuildTarget.Android) == ScriptingImplementation.IL2CPP &&
                PlayerSettings.Android.targetArchitectures == AndroidArchitecture.ARM64 &&
                (int)PlayerSettings.Android.minSdkVersion == 32 && (int)PlayerSettings.Android.targetSdkVersion == 34 &&
                !PlayerSettings.GetUseDefaultGraphicsAPIs(BuildTarget.Android) && apis.Length == 1 &&
                apis[0] == GraphicsDeviceType.Vulkan;
        }
    }
}
