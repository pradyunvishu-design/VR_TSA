#if UNITY_ANDROID && !UNITY_EDITOR
using System;
using UnityEngine;
using UnityEngine.Android;
using UnityEngine.Scripting;

namespace First180.Practice
{
    // Android SpeechRecognizer lifecycle must stay on the Activity's UI thread.
    // A native callback can outlive its Unity object. It can only write to its old mailbox.
    internal sealed class QuestSpeech : ISpeechBackend
    {
        AndroidJavaObject recognizer;
        Listener listener;
        Action<SpeechSignal, string> report;
        volatile bool stopped, disposed;

        public void Start(string[] phrases, Action<SpeechSignal, string> callback)
        {
            report = callback;
            using (var version = new AndroidJavaClass("android.os.Build$VERSION"))
            {
                if (version.GetStatic<int>("SDK_INT") < 31)
                {
                    report(SpeechSignal.Unavailable, "Offline speech unavailable. Use controls.");
                    return;
                }
            }
            if (!Permission.HasUserAuthorizedPermission(Permission.Microphone))
            {
                Permission.RequestUserPermission(Permission.Microphone);
                report(SpeechSignal.Permission, null);
                return; // Never start recording when a delayed permission prompt resolves.
            }
            AndroidApplication.InvokeOnUIThread(StartOnUI);
        }

        void StartOnUI()
        {
            if (disposed || stopped) return;
            try
            {
                using var speech = new AndroidJavaClass("android.speech.SpeechRecognizer");
                var activity = AndroidApplication.currentActivity;
                if (!speech.CallStatic<bool>("isOnDeviceRecognitionAvailable", activity))
                {
                    report(SpeechSignal.Unavailable, "Offline speech unavailable. Use controls.");
                    return;
                }
                recognizer = speech.CallStatic<AndroidJavaObject>("createOnDeviceSpeechRecognizer", activity);
                listener = new Listener(report);
                recognizer.Call("setRecognitionListener", listener);
                using var request = new AndroidJavaObject("android.content.Intent",
                    "android.speech.action.RECOGNIZE_SPEECH");
                request.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE_MODEL", "free_form").Dispose();
                request.Call<AndroidJavaObject>("putExtra", "android.speech.extra.LANGUAGE", "en-US").Dispose();
                request.Call<AndroidJavaObject>("putExtra", "android.speech.extra.PREFER_OFFLINE", true).Dispose();
                if (!disposed && !stopped) recognizer.Call("startListening", request);
            }
            catch (Exception) { report(SpeechSignal.Unavailable, null); }
        }

        public void Stop()
        {
            stopped = true;
            AndroidApplication.InvokeOnUIThread(() =>
            {
                if (disposed) return;
                try
                {
                    if (recognizer != null) recognizer.Call("stopListening");
                    else report(SpeechSignal.NoMatch, null);
                }
                catch (Exception) { report(SpeechSignal.NoMatch, null); }
            });
        }

        public void Poll() { }

        public void Dispose()
        {
            disposed = true;
            AndroidApplication.InvokeOnUIThread(() =>
            {
                if (recognizer == null) return;
                try { recognizer.Call("cancel"); } catch (Exception) { }
                try { recognizer.Call("destroy"); } catch (Exception) { }
                recognizer.Dispose();
                recognizer = null;
                listener = null;
            });
        }

        [Preserve]
        sealed class Listener : AndroidJavaProxy
        {
            readonly Action<SpeechSignal, string> report;

            public Listener(Action<SpeechSignal, string> report)
                : base("android.speech.RecognitionListener") { this.report = report; }

            [Preserve] public void onReadyForSpeech(AndroidJavaObject args) => report(SpeechSignal.Listening, null);
            [Preserve] public void onEndOfSpeech() => report(SpeechSignal.Processing, null);
            [Preserve] public void onError(int error)
            {
                if (error == 6 || error == 7) report(SpeechSignal.NoMatch, null);
                else report(SpeechSignal.Unavailable, "Check offline speech and mic access or use controls.");
            }
            [Preserve] public void onResults(AndroidJavaObject results)
            {
                try
                {
                    using var list = results?.Call<AndroidJavaObject>("getStringArrayList", "results_recognition");
                    if (list != null && list.Call<int>("size") > 0)
                    {
                        float[] scores = results.Call<float[]>("getFloatArray", "confidence_scores");
                        if (scores == null || scores.Length == 0 || scores[0] < 0 || scores[0] >= .5f)
                        {
                            using var first = list.Call<AndroidJavaObject>("get", 0);
                            report(SpeechSignal.Final, first.Call<string>("toString"));
                            return;
                        }
                    }
                }
                catch (Exception) { }
                report(SpeechSignal.NoMatch, null);
            }

            [Preserve] public void onBeginningOfSpeech() { }
            [Preserve] public void onRmsChanged(float rms) { }
            [Preserve] public void onBufferReceived(object buffer) { }
            [Preserve] public void onPartialResults(AndroidJavaObject partial) { }
            [Preserve] public void onEvent(int type, AndroidJavaObject parameters) { }
            [Preserve] public void onSegmentResults(AndroidJavaObject segment) { }
            [Preserve] public void onEndOfSegmentedSession() { }
            [Preserve] public void onLanguageDetection(AndroidJavaObject results) { }
        }
    }
}
#endif
