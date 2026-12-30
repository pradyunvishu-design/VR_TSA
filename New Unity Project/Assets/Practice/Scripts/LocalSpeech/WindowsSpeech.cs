#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
using System;
using UnityEngine.Windows.Speech;

namespace First180.Practice
{
    // Windows uses only an installed command grammar. Never switch to dictation.
    internal sealed class WindowsSpeech : ISpeechBackend
    {
        KeywordRecognizer recognizer;
        Action<SpeechSignal, string> report;

        public void Start(string[] phrases, Action<SpeechSignal, string> callback)
        {
            report = callback;
            if (phrases.Length == 0 || !PhraseRecognitionSystem.isSupported)
            {
                report(SpeechSignal.Unavailable, "Check Windows speech settings or use controls.");
                return;
            }
            recognizer = new KeywordRecognizer(phrases, ConfidenceLevel.Medium);
            recognizer.OnPhraseRecognized += OnPhrase;
            PhraseRecognitionSystem.OnError += OnError;
            recognizer.Start();
            report(recognizer.IsRunning ? SpeechSignal.Listening : SpeechSignal.Unavailable, null);
        }

        void OnPhrase(PhraseRecognizedEventArgs args) => report(SpeechSignal.Final, args.text);
        void OnError(SpeechError error) =>
            report(SpeechSignal.Unavailable, "Check Windows microphone access or use controls.");

        public void Stop()
        {
            if (recognizer != null && recognizer.IsRunning) recognizer.Stop();
        }

        public void Poll() { }

        public void Dispose()
        {
            if (recognizer == null) return;
            recognizer.OnPhraseRecognized -= OnPhrase;
            PhraseRecognitionSystem.OnError -= OnError;
            try { Stop(); }
            finally { recognizer.Dispose(); recognizer = null; }
        }
    }
}
#endif
