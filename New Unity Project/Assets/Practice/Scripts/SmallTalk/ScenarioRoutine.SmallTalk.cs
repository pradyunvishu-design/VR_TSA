using UnityEngine;

namespace First180.Practice
{
    public sealed partial class ScenarioRoutine
    {
        // Read the ordinary lane and its minimum dwell. This does not reserve
        // a job, pause walking, consume crowd RNG or extend either endpoint.
        internal bool BeforeNextTurn(CrowdBystander role,float seconds,out Vector3 travel)
        {
            travel=Vector3.zero;
            if (!role || !role.Cast || forCare) return false;
            if (role.Cast.Seated) return true;
            var w=Person(role);
            if (w==null || w.returning || w.yielding || w.stage!=ContactState.Normal || w.blockedTime>0) return false;
            if (w.stationed) return true;
            if (w.remaining>0) return w.remaining>=seconds;
            var path=(w.turn?w.first:w.second)-role.transform.position;
            if (!(w.speed>0) || path.magnitude+w.speed*w.dwell<w.speed*seconds) return false;
            travel=Vector3.MoveTowards(Vector3.zero,path,w.speed*seconds);
            return true;
        }
    }
}
