using System;
using System.Collections.Generic;

namespace First180.Practice
{
    // Output categories are independent of the personal volume controls. The
    // player can mix a complete room with just four faders and one master.
    internal enum SoundGroup { World, Patient, Action, Speech, Controls, Music }
    internal enum BreathSound { None, Rest, Strained, Recovery }

    internal readonly struct CueSpec
    {
        internal readonly string key, path;
        internal readonly SoundGroup group;
        internal readonly int takes;
        internal readonly float seconds;
        internal readonly bool loop;
        internal CueSpec(string key, string relative, SoundGroup group, float seconds, int takes, bool loop)
        {
            this.key = key;
            path = "PulseAudio/"+relative;
            this.group = group;
            this.takes = takes;
            this.seconds = seconds;
            this.loop = loop;
        }
        internal bool RecordingOnly => group == SoundGroup.Music ||
            key == "case_end" || key == "results";
        internal string Resource(int take) => take <= 0 || take >= takes ? path :
            path + "_" + (take+1).ToString("00",System.Globalization.CultureInfo.InvariantCulture);
    }

    internal static partial class CueDirectory
    {
        static readonly Dictionary<string,CueSpec> cues;
        static CueDirectory()
        {
            cues = new Dictionary<string,CueSpec>(All.Length,StringComparer.Ordinal);
            foreach (var cue in All) cues.Add(cue.key,cue);
        }
        internal static bool Find(string key,out CueSpec spec) => cues.TryGetValue(key ?? "",out spec);
        internal static string Place(int id) => id switch
        {
            -1 => "hub", 0 => "cafe", 1 => "dining", 2 => "parcel", 3 => "workshop", 4 => "trail", _ => ""
        };
        internal static Choice Slider(SoundGroup group) => group switch
        {
            SoundGroup.Speech => Choice.Speech,
            SoundGroup.Patient => Choice.Patient,
            SoundGroup.Action or SoundGroup.Controls => Choice.Action,
            _ => Choice.World
        };
        internal static int Priority(SoundGroup group) => group switch
        {
            SoundGroup.Speech => 16, SoundGroup.Patient => 32,
            SoundGroup.Controls => 56, SoundGroup.Action => 72,
            SoundGroup.World => 120, _ => 155
        };
    }

    // Sound never selects the patient or changes a score. Every decision here
    // is a performance cue driven by an already computed simulation state.
    internal struct BeatClock
    {
        double phase;
        bool started;
        internal bool Advance(float dt,float bpm,bool active)
        {
            if (!active || !(dt > 0f) || !float.IsFinite(dt) || !float.IsFinite(bpm)) return false;
            phase += Math.Min(dt,.2f)*Math.Clamp(bpm,35f,195f)/60d;
            if (started && phase < 1) return false;
            started = true;
            phase -= Math.Floor(phase);
            return true;
        }
    }

    internal static class ClinicalSound
    {
        internal static BreathSound Breath(int id,PatientStage stage,bool obstructed,float breathing)
        {
            // Severe obstruction is staged silently. Do not imply an effective
            // breath while a diner can neither cough nor speak.
            if (stage is PatientStage.Ordinary or PatientStage.Escalated ||
                id==1 && obstructed || !(breathing>.04f)) return BreathSound.None;
            if (stage is PatientStage.Responding or PatientStage.Holding) return BreathSound.Recovery;
            if (stage is PatientStage.Critical or PatientStage.Declining || id==0 || breathing<.65f)
                return BreathSound.Strained;
            return BreathSound.Rest;
        }

        internal static string BreathKey(BreathSound sound) => sound switch
        {
            BreathSound.Rest => "breath_rest", BreathSound.Strained => "breath_strained",
            BreathSound.Recovery => "breath_recovery", _ => ""
        };

        internal static float PulseGain(float stability,PatientStage stage)
        {
            if (!float.IsFinite(stability) || stage is PatientStage.Ordinary or PatientStage.Escalated) return 0f;
            float tension = Math.Clamp((90f-stability)/75f,0f,1f);
            return .21f+.39f*tension;
        }

        internal static float Underlay(bool emergency,bool speech,bool nearOnset)
        {
            float level=emergency ? .64f : 1f;
            if (speech) level *= .44f;
            if (nearOnset) level *= .5f;
            return level;
        }

        internal static float Obstruction(float wall,SoundGroup group,bool incident=false)
        {
            // A wall can muffle the local cue but must not silently convert an
            // assessable sound-only arrival to an undiscoverable event.
            float damp = incident ? .26f :
                group==SoundGroup.Speech ? .38f : group==SoundGroup.Patient ? .43f : .73f;
            return 1f-Math.Clamp(wall,0f,1f)*damp;
        }
    }

    internal static class Transcript
    {
        static readonly string[] Noise =
        {
            "A cup clatters against the tile.",
            "A chair scrapes sharply across the floor.",
            "A metal latch rattles on a cart.",
            "A motor spins down suddenly.",
            "Two short whistles carry across the snow."
        };

        internal static bool Read(int venue,float seconds,bool incident,bool cues,
            string status,string who,string words,out string title,out string text)
        {
            title=text="";
            if (!string.IsNullOrWhiteSpace(status)) { title="PULSE"; text=status; return true; }
            if (!string.IsNullOrWhiteSpace(words)) { title=who; text=words; return true; }
            if (!cues || !incident || !(seconds>=0 && seconds<2.6f) || (uint)venue>=Noise.Length) return false;
            title="Nearby sound";
            text=Noise[venue];
            return true;
        }
    }

    internal static class ScoreRegion
    {
        // One stereo recording delivered by the team. No automatic music
        // generation or fallback. A frame includes both channels.
        internal const int Rate=48000, Cut=3456000, End=4608000;
        internal static bool TryGet(int venue,bool results,int channels,int rate,int frames,
            out int start,out int count)
        {
            start=count=0;
            if (venue!=-1 || channels!=2 || rate!=Rate || frames!=End) return false;
            start=results ? Cut : 0;
            count=results ? End-Cut : Cut;
            return true;
        }
    }
}
