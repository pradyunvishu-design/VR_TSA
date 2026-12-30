// Managed references for the production speech partial. The dialogue, reply
// policy, patient course, intensity sampler and acknowledgement code are real.
using System;
using System.Globalization;
using System.IO;
using System.Linq;
using UnityEngine;

namespace First180.Practice
{
    sealed class PracticeSession : MonoBehaviour
    {
        public static PracticeSession Instance = new();
        public bool reducedMotion;
    }
    sealed class PracticeRoom : MonoBehaviour
    {
        public bool EmergencyActive;
        public int scenarioId;
    }
    sealed class PracticePatient : MonoBehaviour { public int patientId=0; }
    sealed class PatientManager : MonoBehaviour
    {
        public PatientCourse Course;
        public bool CanSpeak => Course==null || Course.CanSpeak;
        public PatientStage Stage => Course?.Stage ?? PatientStage.Ordinary;
    }
    sealed class Face
    {
        public readonly float[] weights={0,0,0,0,67,36};
        public void SetBlendShapeWeight(int index,float value)
        {
            if (!float.IsFinite(value) || value<0 || value>100) throw new Exception("Channel out of range");
            weights[index]=value;
        }
        public static implicit operator bool(Face x) => x!=null;
    }
    enum VenueActivity { Idle, Listening, Talking, Phone, Eating, Drinking, Working, Reading, ReturningTray, Startle, MakeSpace }
    public sealed partial class PulseCastActor
    {
        const int talkIndex=0, blinkIndex=1, gazeLeftIndex=2, gazeRightIndex=3;
        readonly Face nearView=new();
        readonly Transform head=new(), rightUpperArm=new() { position=Vector3.right };
        readonly Arm venueLeft=new();
        sealed class Arm { public Transform upper=new() { position=Vector3.left }; }
        readonly PracticeRoom room=new();
        PracticePatient patient;
        PatientManager condition;
        CastMember Member=CastRoster.Members[0];
        VenueActivity activity=VenueActivity.Idle;
        Transform lookAt;
        float localSeconds,glanceUntil,glanceYaw=0,phase=.7f,speakUntil,talking;
        bool IsTalking=>localSeconds<speakUntil;
        Vector3 Facing=>Vector3.forward;
        static float Ease(float x) { x=Mathf.Clamp01(x); return x*x*(3f-2f*x); }
        void SpeakFor(float duration) => speakUntil=localSeconds+Mathf.Clamp(duration,0,14);
        void LookAt(Transform subject,float duration) { lookAt=subject; glanceUntil=localSeconds+duration; }
        static readonly Reply phrase=Exchange.Accepted(WitnessDuty.Call,true);
        static readonly float[] intensity={0,0,1,1,0,0,0,.75f,0};
        static int frames,assertions;
        static StreamWriter trace;
        float Mouth=>nearView.weights[0];
        float Eye=>nearView.weights[3]-nearView.weights[2];
        float HeadTravel=>2f*MathF.Acos(Math.Clamp(Math.Abs(head.rotation.w),0,1))*Mathf.Rad2Deg;
        static void Expect(bool value,string detail)
        {
            if (!value) throw new Exception(detail);
            assertions++;
        }

        void Tick(float dt,float angle=0,float blink=0,bool distress=false)
        {
            localSeconds+=dt;
            head.rotation=Quaternion.identity;
            ApplySpeechFace(dt,distress,angle,0,blink);
            var w=nearView.weights;
            Expect(w[4]==67 && w[5]==36,"Concern and lip swelling must not change");
            Expect(w[2]*w[3]==0 && Math.Abs(Eye)<68.1f,"Eyes compete or exceed gaze limit");
            frames++;
        }

        void Save(string label)
        {
            var q=head.rotation;
            trace.WriteLine(FormattableString.Invariant($"{label}\t{localSeconds:F5}\t{Mouth:F5}\t{nearView.weights[1]:F5}\t{Eye:F5}\t{q.w:F6}\t{q.x:F6}\t{q.y:F6}\t{q.z:F6}"));
        }

        void TextCheck(string text,int rate)
        {
            Respond(new Reply("fallback",text),new Transform());
            Expect(beatCount>0 && speechLevels==null,"Caption missing text rhythm");
            float max=0,dt=1f/rate;
            for (int k=0; k<rate*7; k++)
            {
                Tick(dt);
                max=Math.Max(Mouth,max);
                if (!IsTalking && Mouth==0) break;
            }
            Expect(max>14 && max<=83 && Mouth==0,"Fallback peak or release");
        }

        static void Punctuation()
        {
            float Rest(string text)
            {
                var a=new PulseCastActor();
                a.Respond(new Reply("punctuation",text),null);
                return a.rhythm[1].at-a.rhythm[0].at-a.rhythm[0].span;
            }
            float plain=Rest("I see"), comma=Rest("I, see"), stop=Rest("I. See");
            Expect(plain>0 && comma>plain && stop>comma,"Punctuation pauses");
            var actor=new PulseCastActor();
            actor.Respond(phrase,new Transform());
            float length=actor.rhythm[0].span;
            actor.Respond(phrase,new Transform());
            Expect(Math.Abs(length-actor.rhythm[0].span)>.0001,"Repeated line had identical cadence");
        }

        static void Envelope(int hz)
        {
            var a=new PulseCastActor();
            float dt=1f/hz;
            a.Respond(phrase,new Transform());
            int token=a.SpeechToken;
            Expect(!a.StartSpeechEnvelope(token,null,1) && !a.StartSpeechEnvelope(token,Array.Empty<float>(),1)
                && !a.StartSpeechEnvelope(token,intensity,float.NaN) && !a.StartSpeechEnvelope(token,intensity,1,1),"Invalid track accepted");
            Expect(a.StartSpeechEnvelope(token,intensity,2),"Current track rejected");
            for(int i=1;i<=3*hz;i++)
            {
                a.Tick(dt);
                if (i<hz*.23f) Expect(a.Mouth==0,"Leading silence");
                if (i>=hz*.57f && i<=hz*.75f) Expect(a.Mouth>80,"Missed recorded peak");
                if (i>=hz*1.22f && i<=hz*1.49f) Expect(a.Mouth<.2f,"Gap did not close");
                if (i>=hz*2.19f) Expect(a.Mouth==0,"Trailing silence");
            }
            a.Respond(phrase,null);
            Expect(!a.StartSpeechEnvelope(token,intensity,1),"Superseded audio started");
            Expect(a.StartSpeechEnvelope(a.SpeechToken,intensity,2,.5f),"Playback offset rejected");
            a.StopSpeech(token);
            a.Tick(.08f);
            Expect(a.Mouth>75,"Old stop cut off a new line");
            a.StopSpeech(a.SpeechToken);
            Expect(a.Mouth==0 && !a.IsTalking,"Stop did not clear mouth");
            a.Respond(phrase,null);
            Expect(a.StartSpeechEnvelope(a.SpeechToken,new[]{float.NaN,float.NegativeInfinity},1),"Nonfinite guard");
            a.Tick(.2f);
            Expect(a.Mouth==0,"Nonfinite sample reached face");
            foreach(var gesture in new[]{ReplyGesture.Look,ReplyGesture.Nod,ReplyGesture.Shake,ReplyGesture.Still})
            {
                a.Respond(phrase,null);
                a.StartSpeechEnvelope(a.SpeechToken,intensity,2,.5f);
                a.Tick(.09f);
                var previous=a.SpeechToken;
                a.Respond(Reply.Observe("Observation",gesture),null);
                a.Tick(dt);
                Expect(!a.IsTalking && a.Mouth==0 && !a.StartSpeechEnvelope(previous,intensity,2),"Voiced observation");
            }
        }

        static void PatientSafety()
        {
            foreach (int venue in Enumerable.Range(0,5))
            {
                var visit=EmergencyDirector.Rehearse(venue,true,29);
                var patient=new PatientCourse(visit);
                var a=new PulseCastActor { patient=new(),condition=new(){Course=patient} };
                a.room.scenarioId=venue;
                a.Respond(phrase,null);
                a.StartSpeechEnvelope(a.SpeechToken,intensity,2,.5f);
                a.Tick(.08f);
                Expect(a.Mouth>70,"Ordinary reply");
                a.room.EmergencyActive=true;
                patient.Begin();
                float start=patient.Stability;
                a.Tick(.01f,distress:true);
                if (venue==1)
                {
                    Expect(!a.IsTalking && a.Mouth==0,"An interrupted speaking diner must stop immediately");
                    var nod=Exchange.Patient(VoiceCommand.AskChoking,venue,patient.Stage,patient.CanSpeak);
                    a.Respond(nod,new Transform());
                    a.Tick(.435f,distress:true);
                    Expect(a.HeadTravel<.01 && a.Mouth==0,"Micro-motion replaced the silent clinical pose");
                    a.Acknowledge();
                    Expect(a.HeadTravel>8 && a.Mouth==0,"Required silent nod lost");
                    a.Save("Diner nod");
                    patient.Apply(visit.earlyResolution?"backblows":"thrusts");
                    a.Respond(phrase,null);
                    Expect(a.IsTalking,"Recovered patient's voice blocked");
                    continue;
                }
                a.StopSpeech(a.SpeechToken);
                for (int i=0;i<100;i++) a.Tick(.016f,distress:true);
                Expect(a.HeadTravel<.01 && patient.Stability==start,"Patient pose or condition was modified");
                Expect(venue==0 ? Math.Abs(a.Mouth-18f)<.2f : a.Mouth==0,"Distress cue changed");
                patient.Advance(900f);
                if (!patient.CanSpeak)
                {
                    a.Respond(phrase,new Transform());
                    Expect(!a.IsTalking,"Nonresponsive patient speaking");
                }
            }
            var infant=new PulseCastActor{Member=CastRoster.Members.Single(m=>m.Infant)};
            infant.Respond(phrase,new Transform());
            Expect(!infant.IsTalking && !infant.StartSpeechEnvelope(infant.SpeechToken,intensity,2),"Infant speaking");
        }

        static void Attention()
        {
            foreach(float parity in new[]{-1f,1f})
            {
                var a=new PulseCastActor { activity=VenueActivity.Listening };
                a.rightUpperArm.position=Vector3.right*parity;
                a.venueLeft.upper.position=Vector3.left*parity;
                a.Tick(.01f,angle:24f);
                Expect(Math.Abs(a.Eye-50f*parity)<.05f,"Inverted eye direction");
                a.Tick(.01f,angle:24f,blink:1f);
                Expect(a.nearView.weights[1]>99 && Math.Abs(a.Eye)<6f,"Blink over gaze");
                if (parity==1)a.Save("Blink");
                float excursion=0;
                for (int i=0;i<72*10;i++)
                {
                    a.Tick(1f/72);
                    excursion=Math.Max(excursion,a.HeadTravel);
                    if(i==38 && parity==1)a.Save("Listen");
                }
                Expect(excursion>.5f && excursion<2f,"Listener movement outside envelope");
                PracticeSession.Instance.reducedMotion=true;
                for(int i=0;i<100;i++)
                {
                    a.Tick(1f/60);
                    Expect(a.HeadTravel<.01f && a.Eye==0,"Incidental reduced-motion cue");
                }
                PracticeSession.Instance.reducedMotion=false;
            }
            foreach(var action in new[]{VenueActivity.Phone,VenueActivity.Eating,VenueActivity.Reading,VenueActivity.Drinking,VenueActivity.Working,VenueActivity.Startle,VenueActivity.MakeSpace})
            {
                var a=new PulseCastActor{activity=action};
                a.Respond(phrase,new Transform());
                for(int i=0;i<144;i++)
                {
                    a.Tick(1f/72f);
                    Expect(a.HeadTravel<.01f,"Interference with fixed grip or authored gesture");
                }
            }
        }

        static void Allocation()
        {
            foreach(bool playback in new[]{true,false})
            {
                var a=new PulseCastActor();
                a.Respond(phrase,null);
                if(playback)a.StartSpeechEnvelope(a.SpeechToken,intensity,12f);
                float dt=playback?.0001f:.000015f;
                for(int i=0;i<1000;i++) a.Tick(dt);
                long before=GC.GetAllocatedBytesForCurrentThread();
                for(int i=0;i<50000;i++) a.Tick(dt);
                long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
                Expect(a.IsTalking && bytes==0,"Steady playback or text rhythm allocated managed memory");
            }
        }

        static void Reentry()
        {
            // localSeconds runs while the distant model skips face updates.
            foreach(int hz in new[]{24,30,60,72,90})
            foreach(float resume in new[]{1.32f,3.1f})
            {
                var a=new PulseCastActor();
                a.Respond(phrase,null);
                a.StartSpeechEnvelope(a.SpeechToken,intensity,2f);
                float dt=1f/hz;
                while(a.localSeconds<.6f) a.Tick(dt);
                Expect(a.Mouth>78 && a.HeadTravel>.1f,"Expected a voiced pose before losing visibility");
                a.localSeconds=resume-dt;
                a.Tick(dt);
                Expect(a.Mouth==0 && a.HeadTravel<.01f,$"Old jaw {a.Mouth} or nod {a.HeadTravel} on return at {resume}s / {hz}Hz");
            }
        }

        static void Capture()
        {
            var a=new PulseCastActor();
            a.Respond(Exchange.Accepted(WitnessDuty.Call,true),new Transform());
            for(int i=0;i<180;i++)
            {
                a.Tick(1f/72);
                if(i==0)a.Save("Ready");
                if(i==28)a.Save("Speaking");
                if(i==46)a.Save("Pause");
            }
            var track=new PulseCastActor();
            track.Respond(phrase,null);
            track.StartSpeechEnvelope(track.SpeechToken,intensity,2);
            for(int i=0;i<144;i++)
            {
                track.Tick(1f/72);
                if(i==41) track.Save("Peak");
                if(i==94) track.Save("Silence");
            }
        }

        public static void Main(string[] args)
        {
            CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
            using var output=trace=new StreamWriter(args[1]);
            string[] text=File.ReadAllLines(args[0]);
            foreach (int hz in new[]{24,30,60,72,90})
            {
                var a=new PulseCastActor();
                foreach(var line in text) a.TextCheck(line,hz);
                Envelope(hz);
            }
            Punctuation();
            PatientSafety();
            Attention();
            Allocation();
            Reentry();
            Capture();
            Console.WriteLine($"PASS {text.Length} source captions, {frames} frames, {assertions} assertions. Zero playback-loop allocations.");
        }
    }
}
