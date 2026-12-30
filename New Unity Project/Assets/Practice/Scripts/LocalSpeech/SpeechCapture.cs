using System;
using System.Collections.Concurrent;

namespace First180.Practice
{
    internal enum SpeechSignal
    {
        Listening, Processing, Final, Permission, NoMatch, Unavailable
    }

    // One backend per press. Its callbacks only know this attempt's mailbox.
    internal interface ISpeechBackend : IDisposable
    {
        void Start(string[] phrases, Action<SpeechSignal, string> report);
        void Stop();
        void Poll();
    }

    internal sealed class SpeechCapture : IDisposable
    {
        readonly ISpeechBackend backend;
        readonly ConcurrentQueue<(SpeechSignal signal, string text)> pending =
            new ConcurrentQueue<(SpeechSignal, string)>();
        double deadline;
        bool ending;
        public bool Closed { get; private set; }
        public bool Listening { get; private set; }
        public string Status { get; private set; } = "Starting microphone…";
        public string FinalText { get; private set; }

        public SpeechCapture(ISpeechBackend backend, string[] phrases, double now)
        {
            this.backend = backend;
            deadline = now + 8;
            try { backend.Start(phrases, (signal, text) => pending.Enqueue((signal, text))); }
            catch (Exception) { Close("Voice unavailable. Use controls."); }
        }

        public void End(double now)
        {
            if (Closed || ending) return;
            Processing(now);
            try { backend.Stop(); }
            catch (Exception) { Close("Voice unavailable. Use controls."); }
        }

        void Processing(double now)
        {
            if (ending) return;
            ending = true;
            Listening = false;
            Status = "Checking speech…";
            deadline = now + 2.5;
        }

        public void Tick(double now)
        {
            if (Closed) return;
            try { backend.Poll(); }
            catch (Exception) { Close("Voice unavailable. Use controls."); return; }

            while (!Closed && pending.TryDequeue(out var item))
            {
                switch (item.signal)
                {
                    case SpeechSignal.Listening:
                        if (!ending) { Listening = true; Status = "Listening…"; }
                        break;
                    case SpeechSignal.Processing:
                        Processing(now);
                        break;
                    case SpeechSignal.Final:
                        FinalText = item.text?.Trim();
                        if (string.IsNullOrEmpty(FinalText)) Close("No speech heard. Try again or use controls.");
                        else Close("");
                        break;
                    case SpeechSignal.Permission:
                        Close("Allow voice access, then hold again. Or use controls.");
                        break;
                    case SpeechSignal.NoMatch:
                        Close("No speech heard. Try again or use controls.");
                        break;
                    default:
                        Close(string.IsNullOrEmpty(item.text) ? "Voice unavailable. Use controls." : item.text);
                        break;
                }
            }
            if (Closed || now < deadline) return;
            if (!ending) End(now);
            else Close("No speech heard. Try again or use controls.");
        }

        void Close(string message)
        {
            if (Closed) return;
            Closed = true;
            Listening = false;
            Status = message;
            // The OS can disconnect a microphone between Stop and Dispose.
            try { backend.Dispose(); } catch (Exception) { }
        }

        public void Dispose() => Close("");
    }
}
