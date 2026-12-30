using System.IO;
using System.Linq;
using System.Xml;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Android;
using UnityEngine;
using UnityEngine.XR.OpenXR;
using UnityEngine.XR.OpenXR.Features.MetaQuestSupport;
#endif

namespace First180.Practice.Editor
{
#if UNITY_EDITOR
    // XR Management 4.5.3 writes the XR library manifest at callback order 1.
    // Follow it on the generated Gradle project. Never edit package sources.
    public sealed class PulsePlatformManifest : IPostGenerateGradleAndroidProject
    {
        public int callbackOrder => 101;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var settings = OpenXRSettings.GetSettingsForBuildTargetGroup(BuildTargetGroup.Android);
            var feature = settings ? settings.GetFeature<MetaQuestFeature>() : null;
            if (!feature || !feature.enabled) return;
            string file = Path.Combine(path, "xrmanifest.androidlib", "AndroidManifest.xml");
            if (!File.Exists(file))
            {
                Debug.LogWarning("Verify Quest supported devices in the merged Android manifest. The XR library manifest was missing.");
                return;
            }
            if (!QuestManifest.Normalize(file))
                Debug.LogWarning("Check com.oculus.supportedDevices in the merged Android manifest.");
        }
    }
#endif

    internal static class QuestManifest
    {
        const string Android = "http://schemas.android.com/apk/res/android";

        internal static bool Normalize(string file)
        {
            var xml = new XmlDocument { PreserveWhitespace = true, XmlResolver = null };
            xml.Load(file);
            foreach (XmlElement meta in xml.SelectNodes("/manifest/application/meta-data"))
            {
                if (meta.GetAttribute("name", Android) != "com.oculus.supportedDevices") continue;
                var value = meta.GetAttributeNode("value", Android);
                if (value == null) return false;
                // Quest 3 is "eureka" inside OpenXR 1.16.1. Meta's release identifier is "quest3".
                var devices = value.Value.Split('|');
                if (!devices.Contains("eureka"))
                    return devices.Contains("quest3") && devices.Contains("quest3s");
                bool includeAlias = !devices.Contains("quest3");
                var items = devices.Where(name => name != "eureka" || includeAlias)
                    .Select(name => name == "eureka" ? "quest3" : name).ToArray();
                string canonical = string.Join("|", items);
                if (canonical != value.Value)
                {
                    value.Value = canonical;
                    xml.Save(file);
                }
                return items.Contains("quest3") && items.Contains("quest3s");
            }
            return false;
        }
    }
}
