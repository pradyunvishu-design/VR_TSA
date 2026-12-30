using UnityEngine;

namespace First180.Practice
{
    // The learner can check a member of the public without selecting a clinical patient.
    [DisallowMultipleComponent]
    public sealed class CrowdBystander : MonoBehaviour
    {
        public string Observation { get; private set; }
        public PulseCastActor Cast { get; private set; }
        public WitnessResponse Response { get; internal set; }
        public bool SawIncident => Response != null && Response.SawOnset;
        public bool CanAssist => Response != null && Response.CanHelp && Response.CanStart(WitnessDuty.Call);
        internal void SetCast(PulseCastActor actor)
        {
            Cast = actor;
            var shape = GetComponent<CapsuleCollider>();
            if (!shape) return;
            float height = actor.Member.height;
            if (actor.Seated)
            {
                // The aim target should end at the actual seated person's head.
                float rest = actor.Anchor.position.y;
                float top = actor.Head.position.y + height * .082f;
                shape.height = Mathf.Max(.6f, top - rest - .22f);
                shape.radius = Mathf.Clamp(height * .145f, .18f, .28f);
                shape.center = Vector3.up * (.5f * shape.height + .22f) +
                    actor.Anchor.InverseTransformDirection(actor.Facing * .065f);
                return;
            }
            shape.height = height;
            shape.center = Vector3.up * (.5f * height);
            shape.radius = Mathf.Clamp(height * .145f, .18f, .28f);
        }

        internal void Configure(string observation, float height)
        {
            Observation = observation;
            var target = gameObject.AddComponent<CapsuleCollider>();
            target.isTrigger = true;
            target.height = height;
            target.radius = Mathf.Clamp(height * .16f, .19f, .29f);
            target.center = Vector3.up * (.5f * height);
        }
    }
}
