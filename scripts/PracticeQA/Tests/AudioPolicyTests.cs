using System;
using System.Collections.Generic;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void AudioPolicy()
    {
        var noise=new HashSet<string>();
        for (int room=-1;room<=5;room++)
        foreach (float t in new[] {-1f,0f,1.5f,2.599f,2.6f,4f,float.NaN})
        for (int flags=0;flags<16;flags++)
        {
            bool incident=(flags&1)!=0,cues=(flags&2)!=0,busy=(flags&4)!=0,talking=(flags&8)!=0;
            bool seen=Transcript.Read(room,t,incident,cues,busy?"Listening":" ","Guest",
                talking?"Words":"",out var title,out var caption);
            bool sound=cues && incident && t>=0 && t<2.6f && (uint)room<5;
            Check(seen==(busy||talking||sound),"Only show a timely caption");
            if (busy) Check(title=="PULSE" && caption=="Listening","Visible controls first");
            else if (talking) Check(title=="Guest" && caption=="Words","A person takes priority over sound");
            else if (sound)
            {
                Check(title=="Nearby sound" && caption.Length>0 && caption.Length<=53 &&
                    !caption.Contains(ScenarioCatalog.All[room].title,StringComparison.OrdinalIgnoreCase),
                    "Describe only the sound");
                noise.Add(caption);
            }
            else Check(caption=="" && title=="","No stale text");
        }
        Check(noise.Count==5,"Different onset sounds");
        var paths=new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        Check(!CueDirectory.Find("Rook",out _) && !CueDirectory.Find(null,out _) &&
            !CueDirectory.Find("../../external",out _),"Unreviewed audio key");
        foreach (var cue in CueDirectory.All)
        {
            var samples=RehearsalFoley.Samples(cue);
            if (RehearsalFoley.Supports(cue))
            {
                Check(samples.Length>0 && samples[0]==0 && samples[^1]==0 &&
                    samples.All(s=>float.IsFinite(s) && Math.Abs(s)<.8f),"Bad placeholder envelope "+cue.key);
                double energy=samples.Average(s=>(double)s*s);
                Check(energy>.00005 && energy<.22,"Silent or excessive placeholder "+cue.key+" "+energy);
            }
            else Check(samples.Length==0,"Unsupported placeholder generated");
            Check(CueDirectory.Find(cue.key,out var found) && found.path==cue.path,"Cue registry");
            for (int take=0;take<cue.takes;take++)
            {
                string path=cue.Resource(take);
                Check(path.StartsWith("PulseAudio/") && !path.Contains(".") &&
                    !path.Contains("Voice") && paths.Add(path),"Ambiguous resource path");
            }
            Check(cue.Resource(-1)==cue.path && cue.Resource(cue.takes)==cue.path,"Bad variation fallback");
            Check(cue.loop==(cue.key.StartsWith("breath_") || cue.key.StartsWith("room_") ||
                cue.path.StartsWith("PulseAudio/Ambience/") && cue.seconds>5),"Loop assignment");
        }
        Check(paths.Count==173 && CueDirectory.All.Length==96 &&
            CueDirectory.All.Count(c=>c.RecordingOnly)==3,"Cue list changed without delivery review");
        foreach (var group in Enum.GetValues<SoundGroup>())
        {
            Check(CueDirectory.Priority(group)>0 && CueDirectory.Priority(group)<256,"Mix priority");
            Check((int)CueDirectory.Slider(group)>=(int)Choice.Speech,"Missing volume control");
            Check(ClinicalSound.Obstruction(0,group)==1,"Open path muffled");
            Check(ClinicalSound.Obstruction(1,group)>.1f && ClinicalSound.Obstruction(1,group,true)>.7f,
                "Obstruction silenced a mandatory event");
        }
        Check(ClinicalSound.Underlay(false,false,false)>ClinicalSound.Underlay(true,false,false) &&
            ClinicalSound.Underlay(true,true,false)<ClinicalSound.Underlay(true,false,false),"Speech masking");
        for (int id=-1;id<5;id++)
        {
            Check(CueDirectory.Find("room_"+CueDirectory.Place(id),out _),"Missing room");
            if (id>=0) Check(CueDirectory.Find("incident_"+CueDirectory.Place(id),out _),"Missing incident");
            foreach (bool report in new[]{true,false})
            {
                bool ready=ScoreRegion.TryGet(id,report,2,48000,4608000,out int start,out int count);
                Check(ready==(id==-1),"Music outside the gallery");
                if (ready) Check((start,count)==(report ? (3456000,1152000) : (0,3456000)),"Music wrap");
            }
        }
        Check(!ScoreRegion.TryGet(-1,false,1,48000,4608000,out _,out _) &&
            !ScoreRegion.TryGet(-1,true,2,44100,4608000,out _,out _) &&
            !ScoreRegion.TryGet(-1,true,2,48000,4607999,out _,out _),"Invalid score");
        foreach (var stage in Enum.GetValues<PatientStage>())
        {
            Check(ClinicalSound.Breath(1,stage,true,1)==BreathSound.None,"Breathing during obstruction");
            Check(ClinicalSound.Breath(0,stage,false,0)==BreathSound.None,"Silent stage");
        }
        Check(ClinicalSound.Breath(1,PatientStage.Responding,false,1)==BreathSound.Recovery &&
            ClinicalSound.Breath(0,PatientStage.Struggling,false,.45f)==BreathSound.Strained,
            "Missing respiratory change");
        Check(ClinicalSound.PulseGain(21,PatientStage.Critical)>
            ClinicalSound.PulseGain(90,PatientStage.Holding),"Progression not audible");
        foreach (int hz in new[]{15,24,30,60,72,80,90,120,144})
        foreach (int bpm in new[]{44,76,115,152,178})
        {
            BeatClock clock=default;
            int pulses=0;
            for (int n=0;n<hz*65;n++)
            {
                bool pause=n>=10*hz && n<15*hz;
                if (!clock.Advance(1f/hz,bpm,!pause)) continue;
                Check(!pause,"Beat while suspended");
                pulses++;
            }
            Check(Math.Abs(pulses-bpm)<=1,"Pulse over 60 active seconds");
            Check(!clock.Advance(0,bpm,true) && !clock.Advance(.1f,float.NaN,true),"Invalid beat");
        }
    }
}
