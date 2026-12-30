// Exercise production arm motion in metres, with the managed transform fixture.
// Inputs and outputs are absolute joint poses, not hand-authored replacements.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using UnityEngine;

namespace First180.Practice
{
    enum Uniform { Everyday, Cafe, Work, Cold }
    class Room { public bool EmergencyActive = true; public int scenarioId = 0; }
    class Patient : MonoBehaviour { public int patientId = 0; }
    class CasePatientAnimation : MonoBehaviour
    {
        public enum Beat { Idle, Onset, Distress, CareReaction, Relief, Monitor, FollowUp }
        public Beat CurrentBeat;
        public float PoseTime;
        public bool DrivesVisual = true;
    }

    public sealed partial class PulseCastActor
    {
        readonly Room room = new();
        readonly Patient patient = new();
        readonly CasePatientAnimation clip = new();
        readonly Dictionary<string, Transform> bones = new();
        readonly Transform root = new();
        readonly string[] keys = { "Hips","Chest","Neck","Head",
            "UpperArm_L","Forearm_L","Hand_L","ColdHandTarget",
            "UpperArm_R","Forearm_R","Hand_R","GripTarget_R" };
        Uniform uniform = Uniform.Everyday;
        string character;
        readonly float standingHeight;
        Transform hips, chest, head, leftHand, rightHand, rightUpperArm, rightForearm;
        (bool Infant, bool Adult) Member = (false,true);
        Vector3 Facing => Vector3.back;
        Transform Bone(string key) => bones[key];
        partial void SettleCafeHand();

        PulseCastActor(string name, float height)
        {
            character = name;
            standingHeight = height;
            patient.transform.parts.Add(clip);
            for (int i=0; i<keys.Length; i++)
                bones[keys[i]] = new Transform { parent = i>4 && i!=8 ? Bone(keys[i-1]) : root };
            hips = Bone("Hips"); chest = Bone("Chest"); head=Bone("Head");
            leftHand = Bone("Hand_L"); rightHand = Bone("Hand_R");
            rightUpperArm = Bone("UpperArm_R"); rightForearm = Bone("Forearm_R");
        }

        static void Require(bool pass, string message)
        {
            if (!pass) throw new InvalidDataException(message);
        }

        void Read(string[] words, bool mirror)
        {
            Require(words.Length == 2+7*keys.Length, "missing joint");
            int i=2;
            float Next() => float.Parse(words[i++]);
            float sign = mirror ? -1 : 1;
            foreach (string key in keys)
            {
                Vector3 point = new Vector3(sign*Next(),Next(),Next());
                Quaternion rot = new Quaternion(Next(),sign*Next(),sign*Next(),Next());
                Bone(key).SetPositionAndRotation(point,rot);
            }
        }

        static float Error(Quaternion q, Quaternion p)
        {
            var d = Quaternion.Inverse(p)*q;
            return d.x*d.x+d.y*d.y+d.z*d.z;
        }

        (Vector3 p, Quaternion q)[] Save()
        {
            var pose = new (Vector3, Quaternion)[keys.Length];
            for (int i=0; i<keys.Length; i++)
            {
                var t=Bone(keys[i]);
                pose[i]=(t.position,t.rotation);
            }
            return pose;
        }

        void Check((Vector3 p, Quaternion q)[] original, bool locked)
        {
            for (int i=0; i<keys.Length; i++)
            {
                var t=Bone(keys[i]);
                if (i==5 || i==6 || i==7)
                    Require(Math.Abs(Vector3.Distance(t.position,t.parent.position) -
                        Vector3.Distance(original[i].p,original[i-1].p))<.00001f,"arm stretched");
                if (!locked && i>=5 && i<=7) continue;
                Require(Vector3.Distance(t.position,original[i].p)<.00001f,"moved " + keys[i]);
                if (!locked && i==4) continue;
                Require(Error(t.rotation,original[i].q)<.00000001f, "rotated " + keys[i]);
            }
        }

        // These cases must leave even the left arm on its original animation.
        void Guards()
        {
            clip.CurrentBeat=CasePatientAnimation.Beat.Distress;
            clip.PoseTime=2f;
            var original=Save();
            void NoChange() { SettleCafeHand(); Check(original,true); }
            room.EmergencyActive=false; NoChange(); room.EmergencyActive=true;
            for (int i=1; i<=4; i++) { room.scenarioId=i; NoChange(); }
            room.scenarioId=0;
            patient.patientId=1; NoChange(); patient.patientId=0;
            for (int i=1; i<=3; i++) { uniform=(Uniform)i; NoChange(); }
            uniform=Uniform.Everyday;
            var arm=venueLeft; venueLeft=default; NoChange(); venueLeft=arm;
            patient.transform.parts.Clear(); NoChange(); patient.transform.parts.Add(clip);
            var name=character; character="Unfitted"; NoChange(); character=name; cafeDriver=null;
            clip.DrivesVisual=false; NoChange(); clip.DrivesVisual=true;
            foreach (var beat in new[] { CasePatientAnimation.Beat.Idle, CasePatientAnimation.Beat.Onset,
                CasePatientAnimation.Beat.CareReaction, CasePatientAnimation.Beat.Monitor,
                CasePatientAnimation.Beat.FollowUp, CasePatientAnimation.Beat.Relief })
            {
                clip.CurrentBeat=beat; NoChange();
            }
        }

        void Profile()
        {
            // Construct and warm the delegate before the allocation measurement.
            var t=venueLeft;
            Quaternion a=t.upper.localRotation, b=t.elbow.localRotation, c=t.wrist.localRotation;
            void Sample()
            {
                t.upper.localRotation=a; t.elbow.localRotation=b; t.wrist.localRotation=c;
                SettleCafeHand();
            }
            for(int i=0; i<6000; i++) Sample();
            long before=GC.GetAllocatedBytesForCurrentThread();
            long at=Stopwatch.GetTimestamp();
            const int n=20000;
            for(int i=0; i<n; i++) Sample();
            long ticks=Stopwatch.GetTimestamp()-at;
            long bytes=GC.GetAllocatedBytesForCurrentThread()-before;
            Require(bytes==0, "allocation " + bytes);
            Console.Error.WriteLine($"Managed warm solve, {n} passes, {bytes} B, {ticks*1e6/n/Stopwatch.Frequency:F2} us per call");
        }

        void Print(bool mirror)
        {
            float sign = mirror ? -1 : 1;
            for(int i=4; i<=7; i++)
            {
                var t=Bone(keys[i]); var p=t.position; var q=t.rotation;
                Console.Write(FormattableString.Invariant($" {sign*p.x:R} {p.y:R} {p.z:R} {q.x:R} {sign*q.y:R} {sign*q.z:R} {q.w:R}"));
            }
        }

        public static void Main()
        {
            CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
            var bind = Console.ReadLine().Split();
            var rig = new PulseCastActor(bind[0],float.Parse(bind[1]));
            var opposite = new PulseCastActor(bind[0],float.Parse(bind[1]));
            var neutral = Console.ReadLine().Split();
            rig.Read(neutral,false);
            opposite.Read(neutral,true);
            rig.CaptureVenueArms(); opposite.CaptureVenueArms();
            rig.Guards(); opposite.Guards();
            bool profiled=false;
            string line;
            while((line=Console.ReadLine())!=null)
            {
                var row=line.Split();
                var beat=Enum.Parse<CasePatientAnimation.Beat>(row[0]);
                float time=float.Parse(row[1]);
                foreach (var a in new[]{rig,opposite})
                {
                    bool mirror=a==opposite;
                    a.Read(row,mirror);
                    a.clip.CurrentBeat=beat;
                    a.clip.PoseTime=time;
                    a.ClearTorso();
                    var before=a.Save();
                    if (!mirror) a.Print(false);
                    a.SettleCafeHand();
                    a.Check(before,beat!=CasePatientAnimation.Beat.Distress &&
                        (beat!=CasePatientAnimation.Beat.Relief || time>=.4f));
                    a.Print(mirror);
                }
                Console.WriteLine();
                if (!profiled && beat==CasePatientAnimation.Beat.Distress && time>1f)
                {
                    rig.Profile();
                    profiled=true;
                }
            }
            Require(profiled, "missing loop");
        }
    }
}
