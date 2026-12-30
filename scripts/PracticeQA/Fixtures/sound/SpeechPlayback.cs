using System;
using System.IO;
using System.Linq;
using System.Threading;
using UnityEngine;

namespace First180.Practice
{
    public class CastMember
    {
        public string name="Olivia";
        public bool Adult=true;
    }

    public class PulseCastActor:MonoBehaviour
    {
        public CastMember Member=new();
        public bool VoiceAllowed=true, IsTalking=true;
        public int SpeechToken=1;
        public Transform Head;
        internal float[] levels;
        internal float duration;
        internal bool StartSpeechEnvelope(int token,float[] levels,float seconds)
        {
            if (token!=SpeechToken || !IsTalking || !VoiceAllowed || levels==null) return false;
            this.levels=levels;
            duration=seconds;
            return true;
        }
        internal void StopSpeech(int token)
        {
            if (token==SpeechToken) { SpeechToken++; IsTalking=false; }
        }
    }

    internal struct Reply
    {
        internal string key;
        internal bool Voiced;
    }

    public partial class RoomTalk
    {
        public int Utterance;
        public bool MicrophoneActive;
        internal event Action<PulseCastActor,Transform,Reply,bool> Line;
        internal float played;
        internal void Playback(int token,float seconds)
        {
            if (token==Utterance) played=seconds;
        }
        internal void Speak(PulseCastActor actor,string key,bool direct=true)
        {
            ShowingCaption=true;
            Utterance++; played=0;
            actor.IsTalking=true;
            actor.SpeechToken++;
            Line?.Invoke(actor,actor.transform,new Reply { key=key, Voiced=true },direct);
        }
    }

    public partial class PracticeAudio
    {
        static byte[] SampleWave(int count=24000)
        {
            using var buffer=new MemoryStream();
            using var outp=new BinaryWriter(buffer);
            outp.Write(0x46464952); outp.Write(36+2*count);
            outp.Write(0x45564157); outp.Write(0x20746d66); outp.Write(16);
            outp.Write((short)1);outp.Write((short)1);outp.Write(24000);outp.Write(48000);
            outp.Write((short)2);outp.Write((short)16);
            outp.Write(0x61746164);outp.Write(count*2);
            for(int i=0;i<count;i++)
                outp.Write((short)(i>count/4 && i<count*3/4 ? .26f*Math.Sin(i*.24)*32767 : 0));
            return buffer.ToArray();
        }

        static void MeterChecks(string root)
        {
            foreach (var s in new[] {"",null,".","/tmp","../clip","a\\b","bad.key","%2f","a b",new string('x',65)})
                Check(!VoiceEnvelope.Label(s),"label guard");
            Check(VoiceEnvelope.Label("dialing_a") && VoiceEnvelope.Label("Olivia"),"safe labels");
            var bytes=SampleWave();
            var example=EditorTake.Parse(bytes);
            Check(example!=null && example.samples.Length==24000 && example.rate==24000,"mono PCM decode");
            Check(example.levels.Length==61 && example.levels.Take(14).All(b=>b==0) &&
                example.levels.Skip(17).Take(26).All(b=>b>.95f && b<=1f) &&
                example.levels.Skip(47).All(b=>b==0),"speech and pause");
            foreach(int pos in new[]{0,4,8,12,16,20,22,24,28,32,34,36,40})
            {
                var copy=(byte[])bytes.Clone();
                copy[pos]^=255;
                Check(EditorTake.Parse(copy)==null,"corrupt header at "+pos);
            }
            var random=new System.Random(77821);
            for(int index=0;index<1200;index++)
            {
                var corrupt=(byte[])bytes.Clone();
                int offset=random.Next(44);
                corrupt[offset]^=(byte)random.Next(1,256);
                Check(EditorTake.Parse(corrupt)==null,"fuzz header "+offset);
            }
            Check(EditorTake.Parse(bytes.Take(bytes.Length-1).ToArray())==null,"truncated");
            Check(EditorTake.Parse(null)==null && EditorTake.Parse(SampleWave(50))==null,"short");
            var left=new float[26000];
            Check(VoiceEnvelope.Measure(left,24000)==null,"empty recording");
            left[1000]=float.NaN;
            Check(VoiceEnvelope.Measure(left,24000)==null,"invalid sample");
            Check(EditorTake.Read(root,"../escape","dialing_a")==null,"file traversal");
        }

        static void SpeechRoute()
        {
            var sound=Build(0);
            sound.Open();
            var talk=sound.room.Talk;
            sound.Connect(talk); sound.Connect(talk);
            var actor=new GameObject("Visitor").AddComponent<PulseCastActor>();
            var head=new GameObject("Face").transform;
            head.position=new Vector3(1,1.4f,1);
            actor.Head=head;
            var team=AudioClip.Create("Original",24000,1,24000,false);
            team.SetData(EditorTake.Parse(SampleWave()).samples,0);
            Resources.store["PulseAudio/Dialogue/Olivia/thanks"]=team;
            var source=sound.voice.source;
            void Said(string key,bool direct=true)=>talk.Speak(actor,key,direct);
            void Tick(float dt=.016f)
            {
                Time.deltaTime=dt;
                sound.Update();
                sound.LateUpdate();
            }
            void ReadPending()
            {
                Check(SpinWait.SpinUntil(()=>{
                    sound.UpdateVoice(0f);
                    return !sound.dialogue.Waiting;
                },2000),"editor read completed");
            }
            actor.Member.Adult=false;
            Said("thanks"); Check(!source.isPlaying && talk.played==0,"no young voice");
            actor.Member.Adult=true;
            actor.VoiceAllowed=false;
            Said("thanks"); Check(!source.isPlaying && talk.played==0,"cannot speak");
            actor.VoiceAllowed=true;
            Said("thanks"); Tick();
            Check(source.isPlaying && source.starts==1 && source.outputAudioMixerGroup.name=="Speech" &&
                source.clip==team && actor.levels[30]>.6f && talk.played==1f,"team audio and jaw");
            float directVolume=source.volume;
            head.position=new Vector3(0,1.7f,-2f);
            Tick();
            Check((source.transform.position-head.position).sqrMagnitude<.00001f,"head tracking");
            Said("thanks",false); Tick();
            Check(source.isPlaying && source.starts==2 && source.volume<directVolume,"newer turn protected");
            sound.room.Paused=true;
            Tick();
            Check(source.paused && source.volume==0 && talk.played==1f,"pause holds line");
            sound.room.Paused=false;
            Tick();
            Check(source.isPlaying && source.starts==2,"continue without replay");
            sound.session.options.Restore(Choice.Speech,0);
            Tick();
            Check(source.volume==0f && sound.ambience.volume>0,"speech bus");
            sound.session.options.Restore(Choice.Speech,5);
            talk.MicrophoneActive=true;
            Tick();
            Check(!source.isPlaying && !actor.IsTalking && talk.played==0,"no loopback");
            talk.MicrophoneActive=false;
            Said("thanks"); Tick();
            actor.VoiceAllowed=false;
            Tick(); Check(!source.isPlaying && talk.played==0,"loss of speech");
            actor.VoiceAllowed=true;
            Said("thanks");
            source.Stop();
            for(int i=0;i<10;i++) Tick();
            Check(talk.played==0 && !actor.IsTalking,"early mixer interruption restores text");
            Said("thanks"); head.position=new Vector3(22,2,0);
            Tick(); Check(!source.isPlaying && talk.played==0,"outside audible range");
            head.position=new Vector3(1,1,1);
            Said("absent");
            ReadPending();
            Check(!source.isPlaying && talk.played==0 && actor.IsTalking,"missing keeps default rhythm");
            Said("queued");
            Check(sound.dialogue.Waiting,"background file");
            Said("thanks");
            Tick();
            Check(source.clip==team && source.isPlaying,"late completion cannot take over");
            Said("queued");
            sound.UpdateVoice(.31f);
            Check(!source.isPlaying && talk.played==0,"late load fallback");
            Said("interrupted");
            talk.Utterance++;
            ReadPending();
            Check(!source.isPlaying && talk.played==0,"cancellation before playback");

            AudioClip oldest=null;
            for(int i=0;i<16;i++)
            {
                Said("line_"+i);
                ReadPending(); Tick();
                Check(source.isPlaying && talk.played==1f && source.clip.name.EndsWith("line_"+i),
                    "local Editor preview");
                if (i==0) oldest=source.clip;
                Check(sound.dialogue.Count<=12,"bounded shelf");
            }
            Check(oldest.dead && !team.dead,"private eviction only");
            var current=source.clip;
            sound.room.result=new object();
            Tick();
            Check(!source.isPlaying,"handoff");
            sound.OnDestroy();
            Check(current.dead && !team.dead,"release local rehearsal");
            Time.deltaTime=1f/60;
        }

        static void DialogueChecks()
        {
            var path=Path.Combine(Path.GetTempPath(),"pulse-speech-test-"+Guid.NewGuid().ToString("N"));
            var folder=Path.Combine(path,"tmp","PulsePreviewSpeech","Olivia");
            Application.dataPath=Path.Combine(path,"New Unity Project","Assets");
            try
            {
                Directory.CreateDirectory(folder);
                var samples=SampleWave();
                foreach(var name in new[]{"queued","interrupted","thanks"}.Concat(Enumerable.Range(0,16).Select(i=>"line_"+i)))
                    File.WriteAllBytes(Path.Combine(folder,name+".wav"),samples);
                MeterChecks(path);
                SpeechRoute();
            }
            finally
            {
                if (Directory.Exists(path)) Directory.Delete(path,true);
            }
            string local=Environment.GetEnvironmentVariable("PULSE_TEST_TAKES");
            if (!string.IsNullOrEmpty(local))
            {
                var files=Directory.GetFiles(local,"*.wav",SearchOption.AllDirectories);
                foreach(string filename in files)
                {
                    var data=EditorTake.Parse(File.ReadAllBytes(filename));
                    Check(data!=null && data.levels.All(f=>f>=0&&f<=1) && data.levels.Max()>.6f,"take "+Path.GetFileName(filename));
                }
                Console.WriteLine("PASS "+files.Length+" local mono cues decoded and measured");
            }
        }
    }
}
