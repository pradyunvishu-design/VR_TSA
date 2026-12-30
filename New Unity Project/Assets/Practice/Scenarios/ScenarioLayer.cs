using UnityEngine;

namespace First180.Practice
{
    /// <summary>
    /// Optional, scene-owned environmental behavior. Shared input, emergency progression,
    /// treatment, assessment and score are authoritative in PracticeRoom.
    /// </summary>
    public abstract class ScenarioLayer : MonoBehaviour
    {
        public PracticeRoom Room { get; private set; }
        public VisitPlan Visit => Room.Visit;
        public bool Training => !Visit.certification;
        public bool Emergency => Room.EmergencyActive;
        public float Age { get; private set; }
        public Transform Lead => Room.patients[0].transform;
        public PulseCastActor Person(int slot) => Room.CastStage ? Room.CastStage.BySlot(slot) : null;
        public Camera Eye { get; private set; }
        public bool Running => Room && !Room.Paused && Room.result == null && !PracticeSession.Get().loading;
        public Transform Contents { get; private set; }

        internal void Install(PracticeRoom room)
        {
            Room = room;
            Eye = Camera.main;
            var contents = new GameObject(GetType().Name + " | local activity");
            Contents = contents.transform;
            Contents.SetParent(room.transform, false);
            OnSetup();
        }

        internal void Step(float delta)
        {
            if (!isActiveAndEnabled || delta <= 0f || !Running) return;
            if (!Eye) Eye = Camera.main;
            Age += delta;
            OnTick(delta);
        }

        internal void Incident() { if (isActiveAndEnabled) OnIncident(); }
        internal void Care(string action, bool accepted) { if (isActiveAndEnabled) OnCare(action, accepted); }

        protected virtual void OnSetup() { }
        protected virtual void OnTick(float delta) { }
        protected virtual void OnIncident() { }
        protected virtual void OnCare(string action, bool accepted) { }

        protected ScenarioProp Interactable(Collider shape, string prompt, System.Action activate, float reach = 2.1f)
        {
            if (!shape || activate == null) throw new System.ArgumentException("An interactive prop needs a shape and action.");
            var prop = shape.GetComponent<ScenarioProp>();
            if (!prop) prop = shape.gameObject.AddComponent<ScenarioProp>();
            prop.Configure(this, prompt, activate, reach);
            return prop;
        }

        // Nonverbal environmental cues only. The shared audio system supplies level, distance
        // and caption handling. No scenario has to own an audio listener or an Update loop.
        protected void Cue(string cue, Vector3 position) => Room.EmitLocalCue(cue, position);
    }
}
