using UnityEngine;

namespace First180.Practice
{
    // One jaw shape, paired horizontal eye shapes and a blink. Articulation
    // follows the line's intensity. These models do not have phoneme visemes.
    public sealed partial class PulseCastActor
    {
        struct Beat
        {
            public float at, span, opening;
        }

        Beat[] rhythm;
        int beatCount;
        float beatLength, speechStarted, eyeSign, eyeOffset, glanceAt, nextGlanceAt, glanceSide, speechNod, lastFaceAt;
        float[] speechLevels;
        internal int SpeechToken { get; private set; }
        static bool SpeechReduced => PracticeSession.Instance && PracticeSession.Instance.reducedMotion;
        internal bool VoiceAllowed => CanVoice;
        bool CanVoice => Member != null && !Member.Infant && (!condition || condition.CanSpeak) &&
            !(patient && patient.patientId == 0 && room && room.EmergencyActive && room.scenarioId == 1 &&
                (!condition || condition.Course == null));

        // Prepare before the Still / nonverbal early exits. Reusing the array
        // keeps the text path out of the per-frame update.
        void PrepareSpeech(Reply line)
        {
            StopSpeech(SpeechToken);
            if (!line.Voiced || !CanVoice) return;
            var text = line.text;
            if (rhythm == null || rhythm.Length < text.Length) rhythm = new Beat[Mathf.Max(64, text.Length)];
            speechStarted = localSeconds;
            beatLength = .18f;
            bool word = false, sound = false, vowel = false;
            for (int i = 0; i <= text.Length; i++)
            {
                char c = i == text.Length ? ' ' : char.ToLowerInvariant(text[i]);
                if (c == '\'' || c == '’') continue;
                if (char.IsLetterOrDigit(c))
                {
                    word = true;
                    bool voiced = "aeiouy".IndexOf(c) >= 0;
                    bool quietE = c == 'e' && sound && (i + 1 == text.Length || !char.IsLetter(text[i + 1]));
                    if ((voiced && !vowel && !quietE) || char.IsDigit(c))
                    {
                        AddBeat(c == 'a' || c == 'o' ? .87f : .68f, i);
                        sound = true;
                    }
                    else if (c is 'm' or 'p' or 'b') beatLength += .13f;
                    vowel = voiced;
                    continue;
                }
                if (word && !sound) AddBeat(.52f, i);
                beatLength += c switch
                {
                    '.' or '!' or '?' => .85f,
                    '…' => 1.45f,
                    ',' or '—' or ':' or ';' => .60f,
                    _ => word ? .16f : 0f
                };
                word = vowel = sound = false;
            }
        }

        void AddBeat(float opening, int i)
        {
            float accent = Mathf.Sin(i * 7.13f + phase + SpeechToken * .83f);
            float span = .91f + accent * .16f;
            rhythm[beatCount++] = new Beat { at = beatLength, span = span, opening = opening + .09f * accent };
            beatLength += span;
        }

        // Levels are a shared read-only, uniformly spaced [0, 1] envelope.
        // Token checks reject late playback from a cut-off or superseded reply.
        internal bool StartSpeechEnvelope(int token, float[] levels, float seconds, float elapsedSeconds = 0f)
        {
            if (token != SpeechToken || !CanVoice || !IsTalking || beatCount == 0 ||
                levels == null || levels.Length == 0 || !float.IsFinite(seconds) || seconds <= 0f ||
                !float.IsFinite(elapsedSeconds) || elapsedSeconds < 0f || elapsedSeconds >= seconds) return false;
            speechLevels = levels;
            speechStarted = localSeconds - elapsedSeconds;
            speakUntil = replyEnds = speechStarted + seconds;
            return true;
        }

        internal void StopSpeech(int token)
        {
            if (token != SpeechToken) return;
            SpeechToken = unchecked(SpeechToken + 1);
            speechLevels = null;
            beatCount = 0;
            speakUntil = replyEnds = localSeconds;
            talking = 0f;
            if (nearView && talkIndex >= 0) nearView.SetBlendShapeWeight(talkIndex, 0f);
        }

        float SpeechEnergy()
        {
            float elapsed = localSeconds - speechStarted;
            float duration = Mathf.Max(.001f, speakUntil - speechStarted);
            if (speechLevels != null)
            {
                float k = Mathf.Clamp01(elapsed / duration) * (speechLevels.Length - 1);
                int i = (int)k;
                float low = speechLevels[i], high = speechLevels[Mathf.Min(i + 1, speechLevels.Length - 1)];
                if (!float.IsFinite(low) || !float.IsFinite(high)) return 0f;
                return Mathf.Lerp(Mathf.Clamp01(low), Mathf.Clamp01(high), k - i);
            }

            // A one-word caption can linger after the last syllable closes.
            float unit = elapsed * Mathf.Max(3.1f, beatLength / duration);
            for (int i = 0; i < beatCount; i++)
            {
                var b = rhythm[i];
                if (unit < b.at) return 0f;
                if (unit > b.at + b.span) continue;
                float t = (unit - b.at) / b.span;
                return b.opening * Ease(Mathf.Min(t / .34f, (1f - t) / .51f));
            }
            return 0f;
        }

        void ApplySpeechFace(float dt, bool distressed, float angle, float sway, float blink)
        {
            if ((IsTalking || (talking > 0f && room.scenarioId == 1)) && !CanVoice)
                StopSpeech(SpeechToken);
            if (!IsTalking) speechLevels = null;
            bool speaking = IsTalking && (!distressed || PatientAnswer);
            float jaw = speaking ? .83f * SpeechEnergy() :
                distressed && room.scenarioId == 0 ? .18f + .08f * sway : 0f;
            // Returning from the distant, unanimated face must not replay a
            // syllable or nod that finished outside the expression radius.
            bool fresh = localSeconds - lastFaceAt > .12f;
            if (fresh)
            {
                talking = jaw;
                speechNod = 0f;
            }
            lastFaceAt = localSeconds;
            talking = Mathf.Lerp(talking, jaw, 1f - Mathf.Exp(-(jaw > talking ? 46f : 34f) * dt));
            if (talking < .001f) talking = 0f;

            // Identify the authored _R side rather than assuming importer parity.
            bool firstLook = eyeSign == 0f;
            if (firstLook)
                eyeSign = venueLeft.upper && Vector3.Dot(Vector3.Cross(Vector3.up, Facing),
                    rightUpperArm.position - venueLeft.upper.position) < 0f ? -1f : 1f;
            bool engaged = speaking || activity == VenueActivity.Listening || lookAt && localSeconds < glanceUntil;
            bool free = !SpeechReduced && !(patient && room.EmergencyActive) &&
                localSeconds - acknowledgementAt >= acknowledgementLength &&
                activity is VenueActivity.Idle or VenueActivity.Listening or VenueActivity.Talking;
            float glance = 0f;
            if (free && engaged)
            {
                if (localSeconds >= nextGlanceAt)
                {
                    glanceAt = localSeconds + .29f;
                    float variation = Mathf.Sin(localSeconds * 2.83f + phase);
                    glanceSide = variation < 0f ? -1f : 1f;
                    nextGlanceAt = localSeconds + 2.34f + .94f * variation;
                }
                float d = localSeconds - glanceAt;
                glance = glanceSide * Ease(Mathf.Min(d / .085f, (.48f - d) / .15f));
            }
            float cue = engaged ? (speaking ? talking : Mathf.Abs(glance)) : 0f;
            speechNod = free ? Mathf.Lerp(speechNod, cue, 1f - Mathf.Exp(-6.3f * dt)) : 0f;
            if (speechNod > .001f)
            {
                var pitch = Quaternion.AngleAxis(1.55f * speechNod, Vector3.Cross(Vector3.up, Facing));
                var tilt = Quaternion.AngleAxis(.72f * speechNod * glanceSide, Facing);
                head.rotation = pitch * tilt * head.rotation;
            }

            blink = Ease(1.04f * blink);
            float target = (angle - glanceYaw) / 48f + .055f * sway + .24f * glance;
            float response = firstLook || fresh || SpeechReduced ? 1f : 1f - Mathf.Exp(-28f * dt);
            eyeOffset = Mathf.Lerp(eyeOffset, Mathf.Clamp(target, -.68f, .68f), response);
            float eyes = eyeSign * eyeOffset * (1f - .90f * blink);
            nearView.SetBlendShapeWeight(blinkIndex, 100f * blink);
            nearView.SetBlendShapeWeight(talkIndex, 100f * talking);
            nearView.SetBlendShapeWeight(gazeLeftIndex, Mathf.Max(0f, -eyes * 100f));
            nearView.SetBlendShapeWeight(gazeRightIndex, Mathf.Max(0f, eyes * 100f));
        }
    }
}
