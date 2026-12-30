using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    // Local push-to-talk. No mic work occurs on construction or when the lobby loads.
    [DisallowMultipleComponent]
    public sealed class PulseSpeechInput : MonoBehaviour
    {
        public event Action<string> FinalTranscript;
        public event Action<string> StatusChanged;
        public string Status { get; private set; } = "";
        public bool IsListening => capture != null && capture.Listening;
        public bool IsBusy => capture != null;

        static PulseSpeechInput owner;
        SpeechCapture capture;
        int generation;
        string[] phrases = Array.Empty<string>();

        public void SetPhrases(string[] values)
        {
            var list = new List<string>();
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            if (values != null)
                foreach (string value in values)
                {
                    string phrase = value?.Trim();
                    if (!string.IsNullOrEmpty(phrase) && seen.Add(phrase)) list.Add(phrase);
                }
            phrases = list.ToArray();
        }

        public bool Begin()
        {
            if (IsBusy || !isActiveAndEnabled || !Application.isFocused) return false;
            if (owner && owner != this) return false;
            ISpeechBackend backend = CreateBackend();
            if (backend == null)
            {
#if UNITY_EDITOR_OSX
                Report("For voice, use the Mac player. Controls work here.");
#else
                Report("Voice unavailable. Use controls.");
#endif
                return false;
            }
            owner = this;
            generation++;
            capture = new SpeechCapture(backend, phrases, Time.realtimeSinceStartupAsDouble);
            Pump();
            return IsBusy;
        }

        public void End()
        {
            if (!IsBusy) return;
            capture.End(Time.realtimeSinceStartupAsDouble);
            Pump();
        }

        public void Cancel()
        {
            generation++;
            capture?.Dispose();
            capture = null;
            if (owner == this) owner = null;
            Report("");
        }

        void Update() { if (IsBusy) Pump(); }
        void OnDisable() => Cancel();
        void OnApplicationFocus(bool focused) { if (!focused) Cancel(); }
        void OnApplicationPause(bool paused) { if (paused) Cancel(); }

        void Pump()
        {
            int attempt = generation;
            capture.Tick(Time.realtimeSinceStartupAsDouble);
            var current = capture;
            if (current.Closed)
            {
                capture = null;
                if (owner == this) owner = null;
            }
            Report(current.Status);
            // A status subscriber can synchronously close this interaction.
            if (attempt == generation && !string.IsNullOrEmpty(current.FinalText))
                FinalTranscript?.Invoke(current.FinalText);
        }

        void Report(string message)
        {
            if (Status == message) return;
            Status = message;
            StatusChanged?.Invoke(message);
        }

        static ISpeechBackend CreateBackend()
        {
#if UNITY_EDITOR_WIN || (UNITY_STANDALONE_WIN && !UNITY_EDITOR)
            return new WindowsSpeech();
#elif UNITY_STANDALONE_OSX && !UNITY_EDITOR
            // The Editor is signed by Unity and lacks the Apple speech privacy key.
            return new MacSpeech();
#elif UNITY_ANDROID && !UNITY_EDITOR
            return new QuestSpeech();
#else
            return null;
#endif
        }
    }
}
