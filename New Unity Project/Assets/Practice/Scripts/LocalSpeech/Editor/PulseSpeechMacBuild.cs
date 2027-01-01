using System.IO;
using System.Xml;
#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Callbacks;
#endif

namespace First180.Practice
{
    internal static class PulseSpeechMacBuild
    {
#if UNITY_EDITOR
        // Unity creates and signs the standalone player before this callback.
        // Only change the new .app, never the Editor or an exported Xcode project.
        [PostProcessBuild(0)]
        internal static void AddDescriptions(BuildTarget target, string output)
        {
            if (target != BuildTarget.StandaloneOSX || !output.EndsWith(".app",
                System.StringComparison.OrdinalIgnoreCase)) return;
            string file = Path.Combine(output, "Contents", "Info.plist");
            if (!File.Exists(file) || !UpdatePlist(file)) return;
#if UNITY_EDITOR_OSX
            UnityEditor.OSXStandalone.MacOSCodeSigning.CodeSignAppBundle(output);
#else
            UnityEngine.Debug.LogWarning("Sign the updated macOS player on a Mac before running it.");
#endif
        }
#endif

        internal static bool UpdatePlist(string file)
        {
            var doc = new XmlDocument { XmlResolver = null };
            doc.Load(file);
            XmlNode dict = doc.SelectSingleNode("/plist/dict");
            if (dict == null) throw new InvalidDataException("Expected a macOS player Info.plist.");
            bool changed = Fill(dict, "NSMicrophoneUsageDescription",
                "PULSE uses the microphone only when you choose to speak to a witness.");
            changed |= Fill(dict, "NSSpeechRecognitionUsageDescription",
                "PULSE recognizes short commands on this Mac. You can use controls instead.");
            if (changed)
            {
                // XmlDocument.Save can add a UTF-8 BOM and an empty [] subset to
                // Apple's DTD. Unity's bundle signer and plutil reject that output.
                var settings = new XmlWriterSettings {
                    Encoding = new System.Text.UTF8Encoding(false), Indent = true
                };
                using (var writer = XmlWriter.Create(file, settings))
                {
                    writer.WriteStartDocument();
                    if (doc.DocumentType != null)
                        writer.WriteDocType("plist", doc.DocumentType.PublicId, doc.DocumentType.SystemId, null);
                    doc.DocumentElement.WriteTo(writer);
                    writer.WriteEndDocument();
                }
            }
            return changed;
        }

        static bool Fill(XmlNode dict, string key, string message)
        {
            var doc = dict.OwnerDocument;
            XmlNode name = dict.SelectSingleNode("key[.='" + key + "']");
            if (name == null)
            {
                name = doc.CreateElement("key");
                name.InnerText = key;
                dict.AppendChild(name);
            }
            var value = name.SelectSingleNode("following-sibling::*[1]");
            if (value == null || value.Name == "key")
                value = dict.InsertAfter(doc.CreateElement("string"), name);
            if (!string.IsNullOrWhiteSpace(value.InnerText)) return false;
            value.InnerText = message;
            return true;
        }
    }
}
