using System;
using System.IO;
using System.Linq;
using System.Reflection.Metadata;
using System.Reflection.PortableExecutable;
using System.Xml;
using First180.Practice.Editor;

static class ManifestChecks
{
    const string Android = "http://schemas.android.com/apk/res/android";

    static void Require(bool ok, string check)
    {
        if (!ok) throw new InvalidDataException(check);
    }

    static void Fixture(string file, string before, string after, bool expected)
    {
        var body = before == null ? "" :
            $"<meta-data a:name='com.oculus.supportedDevices' a:value='{before}'/>";
        File.WriteAllText(file, $"<manifest xmlns:a='{Android}'><application>" +
            $"<meta-data a:name='other' a:value='eureka'/>{body}</application></manifest>");
        string original = File.ReadAllText(file);
        Require(QuestManifest.Normalize(file) == expected, "wrong status for " + before);
        string once = File.ReadAllText(file);
        if (before == after) Require(once == original, "rewrote unrelated data");
        Require(QuestManifest.Normalize(file) == expected && File.ReadAllText(file) == once,
            "second manifest pass was not idempotent");
        var xml = new XmlDocument();
        xml.Load(file);
        var nodes = xml.SelectNodes("/manifest/application/meta-data");
        Require(((XmlElement)nodes[0]).GetAttribute("value", Android) == "eureka", "unrelated metadata");
        if (after != null)
            Require(((XmlElement)nodes[1]).GetAttribute("value", Android) == after, "unexpected device names");
    }

    public static void Main(string[] args)
    {
        Fixture(args[0], "eureka|quest3s", "quest3|quest3s", true);
        Fixture(args[0], "quest3|quest3s", "quest3|quest3s", true);
        Fixture(args[0], "quest3|eureka|quest3s", "quest3|quest3s", true);
        Fixture(args[0], "quest2|eureka|quest3s", "quest2|quest3|quest3s", true);
        Fixture(args[0], "quest3s", "quest3s", false);
        Fixture(args[0], null, null, false);
        Console.WriteLine("PASS six generated-Gradle manifest fixtures, including repeat processing");

        // Read the pinned assembly's metadata. No Unity code is invoked.
        using var pe = new PEReader(File.OpenRead(args[1]));
        var md = pe.GetMetadataReader();
        var type = md.TypeDefinitions.Select(x => md.GetTypeDefinition(x)).Single(t =>
            md.GetString(t.Namespace) == "UnityEditor.Build.Profile" && md.GetString(t.Name) == "BuildProfile");
        var methods = type.GetMethods().Select(x => md.GetString(md.GetMethodDefinition(x).Name)).ToArray();
        foreach (var name in new[] { "CreatePlayerSettingsFromGlobal", "SerializePlayerSettings",
            "GetGlobalPlayerSettings", "get_playerSettings" })
            Require(methods.Contains(name), "missing profile method " + name);
        var fields = type.GetFields().Select(x => md.GetString(md.GetFieldDefinition(x).Name)).ToArray();
        Require(fields.Contains("m_BuildTarget") && fields.Contains("m_PlayerSettingsYaml"), "profile schema changed");
        Console.WriteLine("PASS pinned BuildProfile method and field guards");
    }
}
