using System;
using UnityEngine;
using Numerics = System.Numerics;

// Managed fixtures only. Visibility, person transforms, actor occupancy and
// dispatch hits are deliberately independent from play-mode camera output.
namespace UnityEngine
{
    public partial class Transform
    {
        public bool IsChildOf(Transform owner) => this == owner;
    }

    public partial struct Vector3
    {
        public Vector3 normalized => new() { data = Numerics.Vector3.Normalize(data) };
        public static float Dot(Vector3 a, Vector3 b) => Numerics.Vector3.Dot(a.data,b.data);
    }

    public partial class Camera
    {
        public float nearClipPlane = .05f;
        public bool turned;
        public Vector3 WorldToViewportPoint(Vector3 point)
        {
            var d = point - transform.position;
            float z = turned ? -d.z : d.z;
            float size = MathF.Tan(35f * MathF.PI / 180f) * 2f * MathF.Max(.05f,z);
            return new Vector3(.5f+d.x*9f/(size*16f),.5f+d.y/size,z);
        }
    }

    public enum QueryTriggerInteraction { Ignore }
    public static class Physics
    {
        public const int DefaultRaycastLayers = -5;
        public static bool obstructed;
        static readonly Transform wall = new GameObject("Wall").transform;
        public static bool Linecast(Vector3 from, Vector3 to, out Transform hit, int mask, QueryTriggerInteraction mode)
        {
            hit=wall;
            return obstructed;
        }
    }
}

namespace First180.Practice
{
    public partial class PracticeSession { public bool Presenting, landingPreview; }
    public class RoomTalk : UnityEngine.Object { public bool BusyAtArrival, ReservedForReply; }
    public partial class PracticeRoom
    {
        public RoomTalk Talk = new();
        public string observation = "";
    }

    public partial class ScenarioRoutine { public bool ReadyForIncident; }

    public partial class PulseCastActor
    {
        internal Transform head;
        internal CastMember Member;
        internal int drinks, glances, signals, presses, eyeLooks, ends;
        internal float duration, elevation;
        internal bool Released => duration<=.218f;

        internal void Move(Vector3 point)
        {
            transform.position = point;
            head.position = point + Vector3.up * elevation;
        }
        internal void Elapse(float dt)
        {
            if ((duration -= dt) <= 0) Activity = VenueActivity.Idle;
        }
        internal void Record(VenueActivity act, float seconds, Transform target)
        {
            if (IsTalking) throw new Exception("Ambient gesture interrupted direct speech");
            Activity = act;
            duration = seconds + .218f;
            focus = target;
            if (act == VenueActivity.Working) presses++;
            if (act == VenueActivity.Drinking) drinks++;
            if (act == VenueActivity.Listening)
            {
                glances++;
                if (Camera.main && target==Camera.main.transform) signals++;
            }
        }
        public void EndActivity()
        {
            if (IsTalking) throw new Exception("Interrupted direct speech");
            ends++;
            duration = MathF.Min(duration,.218f);
        }
    }
}
