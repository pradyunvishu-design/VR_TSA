using System;
using System.IO;
using System.Threading.Tasks;
using System.Xml;
using First180.Practice;

// Executed outside Unity. Every speech event comes from a fake recognizer.
internal static class SpeechTests
{
    sealed class Fake : ISpeechBackend
    {
        public Action<SpeechSignal, string> Emit;
        public int Stops, Disposals;
        public bool Fails;
        public void Start(string[] phrases, Action<SpeechSignal, string> callback)
        {
            if (Fails) throw new InvalidOperationException();
            Emit = callback;
        }
        public void Poll() { }
        public void Stop() { Stops++; }
        public void Dispose() { Disposals++; }
    }

    static int checks;
    static void Expect(bool condition, string name)
    {
        if (!condition) throw new Exception(name);
        checks++;
    }

    static SpeechCapture Open(Fake input) => new SpeechCapture(input, new[] { "hello" }, 0);

    public static void Main(string[] args)
    {
        var input = new Fake();
        var active = Open(input);
        Expect(!active.Closed && !active.Listening, "startup");
        input.Emit(SpeechSignal.Listening, null);
        active.Tick(.1);
        Expect(active.Listening, "microphone ready");
        active.End(.2);
        active.End(.3);
        Expect(!active.Listening && input.Stops == 1, "release is idempotent");
        Task.Run(() =>
        {
            input.Emit(SpeechSignal.Listening, null);
            input.Emit(SpeechSignal.Final, " hello ");
            input.Emit(SpeechSignal.Final, "duplicate");
        }).Wait();
        active.Tick(.4);
        active.Dispose();
        Expect(active.Closed && active.FinalText == "hello" && input.Disposals == 1,
            "accept a single final result and free the backend");

        var old = new Fake();
        var cancelled = Open(old);
        cancelled.Dispose();
        var next = Open(new Fake());
        old.Emit(SpeechSignal.Final, "late command");
        cancelled.Tick(.5);
        next.Tick(.5);
        Expect(cancelled.FinalText == null && next.FinalText == null, "stale callback ignored");
        next.Dispose();

        var stalled = new Fake();
        var timeout = Open(stalled);
        timeout.Tick(8.01);
        Expect(stalled.Stops == 1 && !timeout.Listening, "bounded capture");
        timeout.Tick(10.52);
        Expect(timeout.Closed && timeout.FinalText == null && stalled.Disposals == 1, "bounded final wait");
        var failed = new Fake { Fails = true };
        Expect(Open(failed).Closed && failed.Disposals == 1, "startup error");

        foreach (SpeechSignal end in new[] { SpeechSignal.NoMatch, SpeechSignal.Permission,
                 SpeechSignal.Unavailable, SpeechSignal.Final })
        {
            var fake = new Fake();
            var interrupted = Open(fake);
            fake.Emit(end, null);
            fake.Emit(SpeechSignal.Final, "ignored");
            interrupted.Tick(.1);
            Expect(interrupted.Closed && string.IsNullOrEmpty(interrupted.FinalText) &&
                interrupted.Status.Length > 0 && fake.Disposals == 1, $"fallback on {end}");
        }
        var auto = new Fake();
        var autoEnd = Open(auto);
        auto.Emit(SpeechSignal.Processing, null);
        autoEnd.Tick(.1);
        autoEnd.End(.2);
        autoEnd.Tick(2.8);
        Expect(autoEnd.Closed && auto.Stops == 0, "end-of-speech does not double-stop the OS");

        string file = Path.Combine(args[0], "Fixture.plist");
        File.WriteAllText(file, "<?xml version=\"1.0\" encoding=\"UTF-8\"?>\n" +
            "<!DOCTYPE plist PUBLIC \"-//Apple//DTD PLIST 1.0//EN\" \"http://www.apple.com/DTDs/PropertyList-1.0.dtd\">\n" +
            "<plist version=\"1.0\"><dict><key>NSMicrophoneUsageDescription</key>" +
            "<string>Custom message</string><key>CFBundleVersion</key><string>123</string></dict></plist>");
        Expect(PulseSpeechMacBuild.UpdatePlist(file), "add missing privacy message");
        Expect(!PulseSpeechMacBuild.UpdatePlist(file), "repeat build preserves the plist");
        Expect(File.ReadAllBytes(file)[0] == (byte)'<', "Unity bundle signer accepts XML without a BOM");
        Expect(!File.ReadAllText(file).Contains("[]>"), "Apple plist has no empty internal subset");
        var doc = new XmlDocument { XmlResolver = null };
        doc.Load(file);
        Expect(doc.SelectSingleNode("//key[.='NSMicrophoneUsageDescription']/following-sibling::*[1]").InnerText ==
            "Custom message", "existing microphone message preserved");
        Expect(doc.SelectSingleNode("//key[.='NSSpeechRecognitionUsageDescription']/following-sibling::*[1]")
            .InnerText.Contains("PULSE"), "speech privacy message");
        Expect(doc.SelectSingleNode("//key[.='CFBundleVersion']/following-sibling::*[1]").InnerText == "123",
            "unrelated player settings preserved");
        Console.WriteLine($"{checks} offline session and plist checks passed.");
    }
}
