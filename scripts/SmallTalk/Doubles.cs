// Extra fields for the existing isolated chat fixture, no Unity or audio process.
using System;
using UnityEngine;
using V = System.Numerics.Vector3;

namespace UnityEngine
{
    public partial struct Vector3
    {
        public float x=>value.X;
        public float y { get=>value.Y; set=>this.value.Y=value; }
        public float z=>value.Z;
        public Vector3 normalized=>new(){value=V.Normalize(value)};
        public float magnitude=>value.Length();
        public static Vector3 MoveTowards(Vector3 a,Vector3 b,float distance) =>
            (b-a).magnitude<=distance?b:a+(b-a).normalized*distance;
    }

    public partial class Camera
    {
        public float nearClipPlane=.05f;
        public int cullingMask=~0;
        public Vector3 WorldToViewportPoint(Vector3 p)
        {
            var forward=V.Normalize(transform.forward.value);
            var right=V.Normalize(V.Cross(V.UnitY,forward));
            var up=V.Cross(forward,right);
            var delta=(p-transform.position).value;
            float distance=V.Dot(delta,forward);
            float vertical=2*distance*MathF.Tan(35f*MathF.PI/180f);
            return new(.5f+V.Dot(delta,right)*9f/(vertical*16f),.5f+V.Dot(delta,up)/vertical,distance);
        }
    }

    public class SkinnedMeshRenderer:MonoBehaviour
    {
        public bool enabled=true,isVisible=true,forceRenderingOff;
    }
}

namespace First180.Practice
{
    public enum VenueActivity { Idle,Listening,Talking,Eating,Drinking,Working,Reading,Phone }

    public partial class PulseCastActor
    {
        public SkinnedMeshRenderer CloseView=new(),FarView=new(){enabled=false};
        public int Slot;
        public VenueActivity Activity;
        public bool IsTalking;
        public bool Seated=>Slot>CastRoster.Nursery;
        public Vector3 Facing;
        public Transform Gaze;
        public void LookAt(Transform subject,float duration)=>Gaze=subject;
    }

    public sealed partial class ScenarioRoutine
    {
        internal enum ContactState { Normal }
        internal class Witness
        {
            public bool returning=false,yielding=false,stationed=true,turn;
            public ContactState stage=ContactState.Normal;
            public Vector3 first,second;
            public float speed,dwell,remaining,blockedTime=0;
        }
        readonly System.Collections.Generic.Dictionary<CrowdBystander,Witness> visitors=new();
        internal bool forCare=false;
        internal Witness Person(CrowdBystander role)
        {
            if (!visitors.ContainsKey(role)) visitors.Add(role,new Witness());
            return visitors[role];
        }
    }

    public partial class PracticeRoom
    {
        public string observation="";
        public float calmTime=6f;
        public bool CaseOpen=>EmergencyActive && (!Visit.certification || Acknowledged ||
            encounter.SelectedPatient>=0 || encounter.Has("call"));
    }
}
