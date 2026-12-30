using UnityEngine;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class GalleryVisitors : MonoBehaviour
    {
        PracticeRoom hub;
        PulseCastStage stage;
        Camera viewer;
        System.Random variation;
        readonly GalleryWalkPlan[] paths = new GalleryWalkPlan[2];
        float nextRemark;
        bool responding;

        internal void Configure(PulseCastStage cast, PracticeRoom room, int seed)
        {
            stage = cast;
            hub = room;
            for (int i = 0; i < paths.Length; ++i) paths[i] = new GalleryWalkPlan(i, seed);
            variation = new System.Random(unchecked(seed + 701));
            viewer = Camera.main;
            nextRemark = Range(.5f,2.2f);
        }

        float Range(float min, float max) => Mathf.Lerp(min, max, (float)variation.NextDouble());

        void Update()
        {
            if (!hub || !stage || hub.Suspended || PracticeSession.Get().dashboard) return;
            if (!viewer) viewer = Camera.main;
            float dt = Mathf.Min(Time.deltaTime,.1f);
            if (dt <= 0) return;
            for (int i=0; i<paths.Length; i++) Advance(i,dt);
            nextRemark -= dt;
            if (nextRemark > 0) return;
            var speaker = stage.BySlot(responding ? 3 : 2);
            var listener = stage.BySlot(responding ? 2 : 3);
            if (!speaker || !listener) { nextRemark = 4f; return; }
            float duration = Range(1.35f,2.85f);
            // These are non-verbal gestures. Audible conversation can drive SpeakFor independently.
            speaker.Act(VenueActivity.Talking,duration,listener.Head);
            listener.Act(VenueActivity.Listening,duration+.35f,speaker.Head);
            nextRemark = duration + (responding ? Range(2.55f,5.1f) : Range(.28f,.98f));
            responding = !responding;
        }

        void Advance(int index, float dt)
        {
            var actor = stage.BySlot(index);
            if (!actor || actor.GalleryWalk == null) return;
            var path = paths[index];
            var gait = actor.GalleryWalk;
            var target = PulseCastStage.ToWorld(path.Destination);
            Vector3 diff = target - gait.Position;
            if (diff.sqrMagnitude < .00015f)
            {
                path.Arrive();
                gait.Rest(dt);
                return;
            }
            bool blocked = viewer && GalleryVisits.Crossing(gait.Position.x,gait.Position.z,
                path.Destination,viewer.transform.position.x,viewer.transform.position.z);
            bool aligned = Vector3.Dot(diff.normalized, gait.Facing) >= .87f;
            float speed = path.Step(dt, blocked, aligned);
            if (speed <= 0f)
            {
                gait.Rest(dt);
                if (path.Browsing)
                {
                    // Look at the destinations or the nearest framed equipment study.
                    Vector3 view = gait.Position.z > 3f ? new Vector3(index == 0 ? -.66f : .9f,0f,1f) :
                        -gait.Position.normalized;
                    gait.Face(view,dt);
                }
                else if (!blocked) gait.Face(diff,dt);
                if (path.Reversed && viewer)
                    actor.Act(VenueActivity.Listening,.55f,viewer.transform);
                return;
            }
            if (gait.Walk(target,speed,dt)) path.Arrive();
        }
    }
}
