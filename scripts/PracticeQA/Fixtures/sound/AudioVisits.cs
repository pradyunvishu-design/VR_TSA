using System;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    public enum PatientStage { Ordinary, Struggling, Declining, Critical, Responding, Holding, Escalated }
    public class PatientCourse { public bool ObstructionCleared; }
    public class PatientManager:MonoBehaviour
    {
        public PatientStage Stage;
        public PatientCourse Course=new();
        public float stability=85f,breathing=.6f,heartRate=78f;
    }
    public partial class PracticeSession:MonoBehaviour
    {
        public bool dashboard,loading,certification;
        internal readonly PracticeOptions options=new();
        public float MasterGain=>options.Mix(Choice.Master);
        public static PracticeSession active;
        public static PracticeSession Get()=>active;
    }
    public partial class RoomTalk:MonoBehaviour { public bool ShowingCaption; }
    public class VisitPlan { public int seed=77; }
    public class PracticeRoom:MonoBehaviour
    {
        public int scenarioId;
        public bool Paused,EmergencyActive;
        public bool Suspended=>Paused || result!=null || PracticeSession.Get().loading;
        public bool Assessment=>PracticeSession.Get().certification;
        public object result;
        public float elapsed;
        public RoomTalk Talk;
        public PatientManager Primary;
        public PatientManager[] patients;
        public VisitPlan Visit=new();
        public event Action<string, Vector3> LocalCue;
        public event Action<string, bool> ActionCommitted;
        public void Touch(string key,Vector3 p)=>LocalCue?.Invoke(key,p);
        public void Action(string key,bool ok)=>ActionCommitted?.Invoke(key,ok);
    }

    public partial class PracticeAudio
    {
        static int pass;
        static void Check(bool yes,string message)
        {
            if (!yes) throw new InvalidOperationException(message);
            pass++;
        }

        static PracticeAudio Build(int id,bool art=true,bool review=false)
        {
            Resources.store.Clear();
            Physics.barrier=null;
            Camera.main.transform.position=new Vector3(0,1.55f,0);
            var body=new GameObject("Room");
            PracticeSession.active=body.AddComponent<PracticeSession>();
            PracticeSession.active.dashboard=review;
            var room=body.AddComponent<PracticeRoom>();
            room.scenarioId=id;
            room.Talk=body.AddComponent<RoomTalk>();
            if (id>=0)
            {
                var lead=new GameObject("Lead");
                lead.transform.position=new Vector3(0,0,5);
                room.Primary=lead.AddComponent<PatientManager>();
                room.patients=new[] {room.Primary};
            }
            var place=new GameObject("Location art");
            if (art) new GameObject("Venue finishes").transform.SetParent(place.transform);
            body.scene=new Scene{roots=new[] {body,place}};
            SceneManager.gallery=new Scene{isLoaded=art};
            var audio=body.AddComponent<PracticeAudio>();
            audio.robot=new GameObject("Silent").transform;
            Resources.store.Add("PulseAudio/PulseMix",new AudioMixer());
            return audio;
        }
        void Frames(int n)
        {
            for(int i=0;i<n;i++)
            {
                if (!room.Suspended && room.EmergencyActive) room.elapsed+=Time.deltaTime;
                Update();
            }
        }
        void Enter()
        {
            room.EmergencyActive=true;
            room.Primary.Stage=PatientStage.Struggling;
            SignalIncident(room.Primary.transform);
            Frames(1);
        }
        void Open()
        {
            Awake();
            Frames(3);
            Check(!robot.gameObject.activeInHierarchy && ambience.isPlaying && ambience.volume>0,"room");
        }
        void Visit(int id)
        {
            Open();
            Check(effects.Length==8 && spots.Length==SoundSpots.For(id).Length,"source budget");
            Check(ambience.outputAudioMixerGroup.name=="World" &&
                buttons.outputAudioMixerGroup.name=="Controls","mixer routes");
            foreach(var spot in spots)
            {
                var s=spot.point.source;
                var m=spot.mark;
                Check(s.maxDistance==m.radius && s.spatialBlend==1 &&
                    (s.transform.position-m.position).sqrMagnitude==0,"location "+m.clip);
                Camera.main.transform.position=m.position;
                Frames(m.loop?24:(int)(m.maxDelay/Time.deltaTime)+5);
                Check(s.isPlaying && s.volume>0 && s.volume<=m.volume,"local "+m.clip);
                room.Paused=true;
                Frames(4);
                Check(s.volume==0 && s.paused,"freeze");
                room.Paused=false;
                Frames(16);
                Check(s.isPlaying,"resume");
                Camera.main.transform.position=new Vector3(0,50,0);
                Frames(18);
                Check(!s.isPlaying && s.volume==0,"outer edge");
            }
            if (id<0) { OnDestroy(); return; }
            Check(heart.source.outputAudioMixerGroup.name=="Patient" && heart.source.shots==0 &&
                breath.source.volume==0 && !onset.dead && incident==null,"ordinary silence");
            var eye=Camera.main.transform;
            eye.position=new Vector3(0,1.5f,0);
            Physics.barrier=new GameObject("Partition").AddComponent<Collider>();
            Physics.barrier.bounds.size=new Vector3(1,2,1);
            Physics.rays=0;
            Enter();
            var hit=incident.source;
            var filter=hit.GetComponent<AudioLowPassFilter>();
            Check(filter.enabled && Math.Abs(hit.volume-.85f*.74f)<.001f &&
                Math.Abs(filter.cutoffFrequency-4700)<1,"damped onset");
            Check(hit.transform.parent==room.Primary.transform && hit.maxDistance==48 &&
                hit.starts==1 && hit.clip.data.Take(hit.clip.frequency/3).Any(x=>Math.Abs(x)>.08f),"onset location");
            SignalIncident(room.Primary.transform);
            Check(hit.starts==1 && room.Primary.transform.children.Count==3,"no duplicate");
            Check(heart.source.shots==1 && heart.source.volume>0,"first beat");
            Check((breath.source.volume==0)==(id==1),"no breath through obstruction");
            Frames(12);
            Check(Physics.rays<=10,"limited probes");
            Physics.barrier=null;
            Frames(27);
            Check(!filter.enabled && hit.volume==.85f,"open onset");
            float original=heart.source.volume;
            room.Primary.Stage=PatientStage.Critical;
            room.Primary.stability=13;
            room.Primary.heartRate=148;
            Frames(5);
            Check(heart.source.volume>original,"intensity");
            room.Paused=true;
            int before=heart.source.shots;
            Frames(120);
            Check(before==heart.source.shots && hit.paused && breath.source.paused && ambience.volume==0,"hold incident");
            room.Paused=false;
            Frames(300);
            Check(heart.source.shots-before>=12 && heart.source.shots-before<=13 && !hit.paused,"rate");
            Check(hit.volume==0 && (breath.source.volume==0)==(id==1),"no false recovery");
            room.Primary.Course.ObstructionCleared=true;
            room.Primary.Stage=PatientStage.Responding;
            Frames(4);
            Check(breath.source.volume>0 && breath.source.pitch<1f,"recovery");
            float bed=ambience.volume;
            room.Talk.ShowingCaption=true;
            Frames(12);
            Check(ambience.volume<bed,"conversation duck");
            room.Talk.ShowingCaption=false;
            foreach(var spot in spots.Where(p=>p.mark.stopAtIncident))
            {
                eye.position=spot.mark.position;
                Frames(120);
                Check(spot.point.source.volume==0 && !spot.point.source.isPlaying,"remove rival texture");
            }
            eye.position=new Vector3(0,1.5f,0);
            room.Touch("footstep",new Vector3(0,0,30));
            room.Touch("nonsense",eye.position);
            Check(!effects.Any(e=>e.left>0),"out of range");
            for(int i=0;i<20;i++) room.Touch("footstep",eye.position);
            Check(effects.Count(e=>e.left>0)==1,"footfall limit");
            for(int i=0;i<11;i++) room.Touch("kit.open",eye.position);
            Check(effects.All(e=>e.rank==3 && e.point.source.outputAudioMixerGroup.name=="Action"),"action routing");
            room.Touch("patient.relief",eye.position);
            int total=effects.Sum(s=>s.point.source.starts);
            for(int i=0;i<50;i++) room.Touch("cafe_ticket_press",eye.position);
            Check(total==effects.Sum(s=>s.point.source.starts) && effects.Any(s=>s.rank==4),"no stealing");
            Frames(1);
            room.Paused=true;
            Frames(85);
            Check(effects.All(e=>e.left>0 && e.point.source.paused),"held touches");
            room.Paused=false;
            session.options.Restore(Choice.Action,0);
            Frames(1);
            Check(effects.All(e=>e.rank==4 ? e.point.source.volume>0 : e.point.source.volume==0),"independent stems");
            session.options.Restore(Choice.Patient,0);
            Frames(2);
            Check(heart.source.volume==0 && breath.source.volume==0 && ambience.volume>0,"patient fader");
            session.options.Restore(Choice.Master,0);
            Frames(1);
            Check(AudioListener.volume==0f,"master mute");
            Frames(100);
            Check(effects.All(e=>e.left==0 && !e.point.source.isPlaying),"expired");
            session.certification=true;
            int buttonsBefore=buttons.shots;
            Feedback(true);
            Feedback(false);
            Check(buttons.shots==buttonsBefore,"assessment silence");
            session.certification=false;
            Feedback(false);
            Check(buttons.shots==buttonsBefore+1,"practice only");
            room.Action("call",true);
            Check(buttons.last.name.EndsWith("phone_connect"),"call");
            room.result=new object();
            Frames(2);
            Check(heart.source.volume==0 && breath.source.volume==0,"handoff");
            OnDestroy();
            Check(shelf.Rehearsals==0 && air.dead && onset.dead,"destroy local clips");
            room.Action("call",true);
            Check(buttons.shots==buttonsBefore+2,"unsubscribed");
        }

        void Overrides()
        {
            var patient=AudioClip.Create("breath_strained",40,1,48,false);
            var background=AudioClip.Create("room_cafe",320,2,48,false);
            Resources.store.Add("PulseAudio/Person/breath_strained",patient);
            Resources.store.Add("PulseAudio/Ambience/room_cafe",background);
            Check(CueDirectory.Find("footstep",out var info),"table");
            Resources.store.Add(info.Resource(0),background); // malformed stereo
            Resources.store.Add(info.Resource(1),patient);
            Resources.store.Add(info.Resource(3),AudioClip.Create("other",60,1,48,false));
            Open();
            Enter();
            Check(ambience.clip==background && breath.source.clip==patient &&
                breath.source.pitch==1f,"recordings first");
            Check(shelf.Take("footstep",out bool temporary)==patient && !temporary,"skip malformed");
            int reads=Resources.gets;
            Check(shelf.Take("footstep").name=="other" && shelf.Take("footstep")==patient &&
                reads==Resources.gets,"take rotation");
            OnDestroy();
            Check(!patient.dead && !background.dead,"retain team media");
        }

        public static void Main()
        {
            for(int i=-1;i<5;i++)
            {
                Build(i).Visit(i);
                var missing=Build(i,false);
                missing.Open(); Check(missing.spots==null,"no phantom textures");
                missing.OnDestroy();
            }
            var studio=Build(-1,true,true);
            studio.Open(); Check(studio.spots==null,"quiet studio"); studio.OnDestroy();
            Build(0).Overrides();
            NavigationChecks();
            DialogueChecks();
            Console.WriteLine($"PASS {pass:N0} sound routing checks on the actual mixer logic with audio source and geometry doubles");
        }
    }
}
