#if UNITY_STANDALONE_OSX && !UNITY_EDITOR
using System;
using System.Runtime.InteropServices;
using System.Text;

namespace First180.Practice
{
    internal sealed class MacSpeech : ISpeechBackend
    {
        const string Plugin = "PulseSpeech";
        [DllImport(Plugin)] static extern IntPtr PulseSpeechBegin();
        [DllImport(Plugin)] static extern void PulseSpeechStop(IntPtr session);
        [DllImport(Plugin)] static extern int PulseSpeechPoll(IntPtr session, [Out] byte[] text, int capacity);
        [DllImport(Plugin)] static extern void PulseSpeechDispose(IntPtr session);

        IntPtr session;
        Action<SpeechSignal, string> report;
        readonly byte[] buffer = new byte[2048];

        public void Start(string[] phrases, Action<SpeechSignal, string> callback)
        {
            report = callback;
            session = PulseSpeechBegin();
            if (session == IntPtr.Zero) report(SpeechSignal.Unavailable, null);
        }

        public void Stop()
        {
            if (session != IntPtr.Zero) PulseSpeechStop(session);
        }

        public void Poll()
        {
            if (session == IntPtr.Zero) return;
            switch (PulseSpeechPoll(session, buffer, buffer.Length))
            {
                case 0: break;
                case 1: report(SpeechSignal.Listening, null); break;
                case 2:
                    int length = Array.IndexOf(buffer, (byte)0);
                    report(SpeechSignal.Final, length > 0 ? Encoding.UTF8.GetString(buffer, 0, length) : null);
                    break;
                case 3: report(SpeechSignal.Permission, null); break;
                case 4: report(SpeechSignal.NoMatch, null); break;
                case 5: report(SpeechSignal.Unavailable, "Check Mac microphone and speech permissions."); break;
                case 6: report(SpeechSignal.Unavailable, "Offline English speech unavailable. Use controls."); break;
                default: report(SpeechSignal.Unavailable, null); break;
            }
        }

        public void Dispose()
        {
            if (session == IntPtr.Zero) return;
            PulseSpeechDispose(session);
            session = IntPtr.Zero;
        }
    }
}
#endif
