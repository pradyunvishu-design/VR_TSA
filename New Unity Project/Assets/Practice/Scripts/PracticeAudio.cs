using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeAudio : MonoBehaviour
    {
        static readonly string[] LocationLoops = { "Cafe", "Commons", "Road", "Workshop" };
        public Transform robot;
        readonly ClipShelf shelf=new ClipShelf();
        PracticeSession session;
        PracticeRoom room;
        AudioSource ambience, buttons;
        RoomBus bus;
        PointSound heart, breath, incident;
        BeatClock clock;
        BreathSound previous;
        AudioClip pulse, air, onset;
        bool hushing, finished;

        void Awake()
        {
            room=GetComponent<PracticeRoom>();
            if (!room) { enabled=false; return; }
            session=PracticeSession.Get();
            session.uiSounds=this;
            bus=new RoomBus();
            bus.Read(session,false,false,false,false,0f);
            InstallSources();
            room.LocalCue+=AtPoint;
            room.ActionCommitted+=ActionSound;
            int id=room.scenarioId;
            string place=CueDirectory.Place(id);
            ambience=FlatSource(SoundGroup.World);
            buttons=FlatSource(SoundGroup.Controls);
            ambience.clip=shelf.Take("room_"+place);
            if (!ambience.clip && (uint)id<LocationLoops.Length)
                ambience.clip=Resources.Load<AudioClip>("LocationSound/"+LocationLoops[id]);
            if (!ambience.clip) ambience.clip=shelf.Keep(MakeAmbience());
            ambience.loop=true;
            ambience.Play();

            if ((uint)id<IncidentNames.Length && room.patients!=null && room.patients.Length>0 && room.patients[0])
            {
                var patient=room.patients[0].transform;
                heart=bus.Point(PatientSource("Patient heartbeat",patient,1.05f,14f),SoundGroup.Patient);
                breath=bus.Point(PatientSource("Patient breathing",patient,1.45f,10f),SoundGroup.Patient);
                air=shelf.Keep(MakeBreath());
                breath.source.clip=air;
                breath.source.loop=true;
                breath.source.volume=0;
                breath.source.Play();
                onset=shelf.Take("incident_"+place);
                if (!onset) onset=shelf.Keep(MakeIncidentSound(id));
            }
            if (robot) robot.gameObject.SetActive(false);
        }

        AudioSource FlatSource(SoundGroup group)
        {
            var s=gameObject.AddComponent<AudioSource>();
            s.playOnAwake=false;
            s.volume=0f;
            s.spatialBlend=0;
            bus.Send(s,group);
            return s;
        }

        void Update()
        {
            if (!room || !session) return;
            float dt=Mathf.Clamp(Time.unscaledDeltaTime,0f,.2f);
            bool active=room.EmergencyActive && room.result==null;
            hushing=active && room.elapsed<1.55f;
            bool talking=room.Talk && room.Talk.ShowingCaption;
            bus.Read(session,room.Paused || session.loading,active,talking,hushing,dt);
            buttons.volume=bus.Gain(SoundGroup.Controls);
            ambience.volume=(bus.Ready ? room.scenarioId==4 ? .28f : .07f : 0f) *
                bus.Bed*bus.Gain(SoundGroup.World);
            UpdateScore(dt);
            UpdateSpots(dt);
            UpdateTouches(dt);
            UpdatePatient(dt,active,talking);
            if (!finished && room.result!=null)
            {
                finished=true;
                ButtonSound("case_end",.24f);
            }
        }

        void UpdatePatient(float dt,bool active,bool talking)
        {
            if (heart==null) return;
            if (incident!=null) incident.Mix(dt,active && room.elapsed<=onset.length+.1f ? .85f : 0f);
            var state=room.Primary;
            if (!active || !state || !bus.Ready)
            {
                heart.Mix(dt,0f);
                breath.Mix(dt,0f);
                return;
            }
            float pulseTrim=ClinicalSound.PulseGain(state.stability,state.Stage);
            heart.Mix(dt,pulseTrim*(talking ? .68f : 1f));
            if (clock.Advance(Time.deltaTime,state.heartRate,pulseTrim>0f))
            {
                var clip=shelf.Take("heartbeat");
                if (!clip && !pulse) pulse=shelf.Keep(MakePulse());
                heart.source.PlayOneShot(clip ? clip : pulse);
            }

            bool blocked=room.scenarioId==1 && (state.Course==null || !state.Course.ObstructionCleared);
            var next=ClinicalSound.Breath(room.scenarioId,state.Stage,blocked,state.breathing);
            if (previous!=next)
            {
                previous=next;
                if (next!=BreathSound.None)
                {
                    var clip=shelf.Take(ClinicalSound.BreathKey(next));
                    var s=breath.source;
                    if (s.clip!=(clip ? clip : air))
                    {
                        s.clip=clip ? clip : air;
                        s.Play();
                    }
                    s.pitch=clip ? 1f : next==BreathSound.Strained ? 1.27f : next==BreathSound.Rest ? 1f : .8f;
                }
            }
            float trim=next==BreathSound.None ? 0 : next==BreathSound.Strained ? .22f : .13f;
            breath.Mix(dt,trim*(talking ? .6f : 1f));
        }

        public void SignalIncident(Transform patient)
        {
            if (!patient || !onset || incident!=null) return;
            var source=PatientSource("Incident sound", patient, .85f, 48f);
            incident=bus.Point(source,SoundGroup.World,true);
            source.clip=onset;
            incident.Mix(0f,.85f);
            source.Play();
        }

        public void Feedback(bool correct)
        {
            if (room && !room.Assessment)
                ButtonSound(correct ? "training_success" : "training_retry",correct ? .32f : .28f);
        }

        void ActionSound(string action,bool correct)
        {
            if (correct && action=="call") ButtonSound("phone_connect",.36f);
        }

        void ButtonSound(string key,float trim)
        {
            if (!buttons || !session || !CueDirectory.Find(key,out var spec) || spec.group!=SoundGroup.Controls) return;
            var clip=shelf.Take(key);
            buttons.volume=bus.Gain(SoundGroup.Controls);
            if (clip) buttons.PlayOneShot(clip,trim);
        }

        static AudioSource PatientSource(string name, Transform patient, float height, float range)
        {
            var source = new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(patient, false);
            source.transform.localPosition = Vector3.up * height;
            source.playOnAwake = false;
            source.spatialBlend = 1f;
            source.dopplerLevel = 0f;
            source.rolloffMode = AudioRolloffMode.Linear;
            source.minDistance = 3f;
            source.maxDistance = range;
            return source;
        }

        static readonly string[] IncidentNames = {
            "Cup striking tile", "Chair scraping the dining floor", "Cart latch rattling",
            "Spindle winding down", "Hiker's double whistle"
        };

        // Original mono foley. Spatialization happens on the patient in the scene.
        static AudioClip MakeIncidentSound(int scenario)
        {
            const int sampleRate = 22050;
            float[] samples = new float[(int)(sampleRate * 1.35f)];
            var noise = new System.Random(173 + scenario);
            float filtered = 0f, phase = 0f;
            for (int i = 0; i < samples.Length; i++)
            {
                float t = i / (float)sampleRate;
                float grit = (float)(noise.NextDouble() * 2 - 1);
                filtered = .86f * filtered + .14f * grit;
                switch (scenario)
                {
                    case 0:
                        float ring = .45f * Mathf.Sin(2f * Mathf.PI * 845f * t)
                            + .22f * Mathf.Sin(2f * Mathf.PI * 2256f * t);
                        samples[i] = (Impact(t, 15f) + .48f * Impact(t - .21f, 19f)) * (ring + .19f * grit);
                        break;
                    case 1:
                        float scrape = Burst(t, .04f, .53f) + .65f * Burst(t, .63f, .89f);
                        phase += 2f * Mathf.PI * (305f + 44f * Mathf.Sin(31f * t)) / sampleRate;
                        samples[i] = scrape * (.26f * Mathf.Sin(phase) + .08f * Mathf.Sin(3f * phase) + .64f * filtered);
                        break;
                    case 2:
                        float latch = Impact(t, 14f) + .7f * Impact(t - .17f, 17f) + .45f * Impact(t - .29f, 23f);
                        samples[i] = latch * (.43f * Mathf.Sin(2f * Mathf.PI * 185f * t) + .21f * Mathf.Sin(2f * Mathf.PI * 634f * t) + .27f * grit);
                        break;
                    case 3:
                        phase += 2f * Mathf.PI * Mathf.Lerp(410f, 64f, t) / sampleRate;
                        samples[i] = Burst(t, 0f, 1.18f) * (.38f * Mathf.Sin(phase) + .13f * Mathf.Sin(phase * 2f) + .38f * filtered);
                        break;
                    default:
                        float whistle = Burst(t, .02f, .38f) + .86f * Burst(t, .56f, 1.16f);
                        phase += 2f * Mathf.PI * (1160f + 160f * whistle + 15f * Mathf.Sin(t * 30f)) / sampleRate;
                        samples[i] = whistle * (.46f * Mathf.Sin(phase) + .16f * filtered);
                        break;
                }
            }
            var clip = AudioClip.Create(IncidentNames[scenario], samples.Length, 1, sampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }
        static float Impact(float t, float decay) => t < 0f ? 0f : Mathf.Exp(-t * decay);
        static float Burst(float t, float start, float end) =>
            t <= start || t >= end ? 0f : Mathf.Sin(Mathf.PI * (t - start) / (end - start));
        static AudioClip MakeBreath()
        {
            const int rate=22050;float[] samples=new float[rate*3];var random=new System.Random(22);float last=0;
            for(int i=0;i<samples.Length;i++){float t=(float)i/rate;last=last*.75f+(float)(random.NextDouble()*2-1)*.25f;samples[i]=last*Mathf.Max(0,Mathf.Sin(t/3*Mathf.PI*2));}
            var clip=AudioClip.Create("Procedural breathing",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        static AudioClip MakePulse()
        {
            const int rate=22050;
            var samples=new float[(int)(rate*.36f)];
            for (int i=0;i<samples.Length;i++)
            {
                float t=(float)i/rate;
                float env=Mathf.Exp(-t*40)+.65f*Mathf.Exp(-Mathf.Abs(t-.15f)*50);
                samples[i]=Mathf.Sin(2f*Mathf.PI*60*t)*env*.65f;
            }
            var clip=AudioClip.Create("Heartbeat",samples.Length,1,rate,false);
            clip.SetData(samples,0);
            return clip;
        }
        static AudioClip MakeAmbience()
        {
            int rate=22050;float[] samples=new float[rate*4];var random=new System.Random(91);
            float last=0;
            for(int i=0;i<samples.Length;i++) { last=last*0.97f+(float)(random.NextDouble()*2-1)*0.03f;samples[i]=last; }
            var clip=AudioClip.Create("Room air",samples.Length,1,rate,false);clip.SetData(samples,0);return clip;
        }
        void OnDestroy()
        {
            if (room)
            {
                room.LocalCue-=AtPoint;
                room.ActionCommitted-=ActionSound;
            }
            LeaveDialogue();
            LeaveAudio();
            shelf.Dispose();
        }
    }
}
