// Only scene services and label storage are doubles. The test runner supplies
// production ROOK setters, replay and handoff hooks, plus the room decision path.
using System;
using UnityEngine;
namespace First180.Practice
{
    public partial class Phone
    {
        public bool ShowingCaption=>false;
        public void Notify(string text){}
    }
    public partial class TreatmentManager
    {
        public void DeliverRecovery(){} // The test installs a known stand.
    }
    public partial class PracticeRoom
    {
        internal sealed class Presentation : MonoBehaviour
        {
            internal bool certification;
        }
        public class Patient : MonoBehaviour
        {
            public PatientCourse Course;
            public bool stabilized;
            public void Apply(string id,bool ok) { if (ok) Course.Apply(id); else Course.Harm(); }
        }
        internal Presentation session = new();
        internal RookInstructor instructor = new();
        internal bool RevisingPriority, RevisingDiagnosis;
        internal void Attach()
        {
            instructor.room=this;
            session.certification=Assessment;
        }
        public bool earlyResponse=>Visit.earlyResolution;
        public void ReviewDiagnosis()=>RevisingDiagnosis=true;
        float lastActionAt=-1;
        string lastActionId;
        readonly PatientFindings lastFindings=new();
        bool TryGetComponent<T>(out T component) where T:UnityEngine.Object
        {
            component=GetComponent<T>();
            return component;
        }
        public Action<string,bool> ActionCommitted=delegate {};
        class SilentScene : MonoBehaviour
        {
            internal void Care(string action,bool ok){}
            internal void Feedback(bool ok){}
        }
        SilentScene Layer=>null;
        SilentScene audioSystem=>null;
    }
    public partial class RookInstructor : MonoBehaviour
    {
        internal sealed class Label { public string text=""; }
        internal readonly Label caption=new(), title=new();
        internal PracticeRoom room;
        PracticeRoom.Presentation session=>room.session;
        internal RookGesture pending;
        internal int shown;
        internal float elapsed, duration;
        internal bool reposition;
        void Respond(RookGesture cue){ pending=cue; ++shown; }
        internal void Tick()=>RefreshCheckCue();
    }
}
