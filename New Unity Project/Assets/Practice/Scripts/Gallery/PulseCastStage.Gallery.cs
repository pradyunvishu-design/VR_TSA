using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        internal void WelcomeVisitors(Scene hall)
        {
            if (!hall.IsValid() || scenarioId >= 0 || CastStage) return;
            foreach (var root in hall.GetRootGameObjects())
            {
                if (root.name != "PULSE - TRAINING LOBBY" || !root.transform.Find(GalleryDesign.Group))
                    continue;
                // Survey coordinates are in world metres. Leave the gallery unoccupied
                // if the original scene has been moved or scaled by the team.
                var x = root.transform;
                if (x.position.sqrMagnitude > .00001f || Quaternion.Angle(x.rotation, Quaternion.identity) > .05f ||
                    (x.lossyScale - Vector3.one).sqrMagnitude > .00001f) return;
                CastStage = gameObject.AddComponent<PulseCastStage>();
                var session=PracticeSession.Get();
                CastStage.Invite(this, x, session.testMode || session.Presenting && !session.OutOfTake ?
                    180 : System.Environment.TickCount);
                return;
            }
        }
    }

    public sealed partial class PulseCastStage
    {
        internal void Invite(PracticeRoom hub, Transform hall, int seed)
        {
            room = hub;
            surface = Resources.Load<Shader>("PulseCastSurface");
            if (!surface || (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !surface.isSupported)) return;
            RosterSeed = seed;
            var group = new GameObject("Visitors").transform;
            group.SetParent(hall,false);
            var plan = CastRoster.Gallery(seed);
            var lanes = GalleryVisits.Lanes;
            Transform[] seats = { null, null };
            for (int i = 0; i < plan.Length; ++i)
            {
                var walk = lanes[i];
                int first = i == 1 ? walk.Length - 1 : 0;
                var start = ToWorld(walk[first]);
                Vector3 face = i switch
                {
                    0 or 1 => ToWorld(walk[1]) - start,
                    2 or 3 => ToWorld(lanes[5 - i][0]) - start,
                    _ => Vector3.forward
                };
                var actor = PlaceResting(group, plan[i], i, i switch
                {
                    0 => "West aisle", 1 => "East aisle", 4 => "Workbook", _ => "Conversation " + (i-1)
                }, start, face.normalized);
                if (!actor) continue;
                if (i < 4)
                {
                    actor.GalleryWalk = new RoutineWalker(actor.Anchor, actor.transform);
                    actor.GalleryWalk.FitBody(actor.Member.height);
                    if (i >= 2) seats[i - 2] = actor.Head;
                }
                else
                {
                    actor.Sit(start + Vector3.up * .594f);
                    var props = Resources.Load<RoutineProps>("RoutineProps");
                    actor.gameObject.AddComponent<SeatedVisitor>().Configure(actor, hub, 0, props);
                }
            }
            if (seats[0] && seats[1])
                foreach (var actor in faces)
                    if (actor.Slot == 2 || actor.Slot == 3) actor.LookAt(seats[3 - actor.Slot], 3f);
            group.gameObject.AddComponent<GalleryVisitors>().Configure(this, hub, seed);
        }

        internal static Vector3 ToWorld(GalleryPoint p) => new Vector3(p.x, 0f, p.z);
    }
}
