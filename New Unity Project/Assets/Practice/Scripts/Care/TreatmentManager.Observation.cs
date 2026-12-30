using UnityEngine;
using Axis=System.Numerics.Vector3;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        readonly VisualCheck visual = new VisualCheck();
        int checkingHand=-2;
        internal bool HasSurvey => visual.Surveyed;
        internal CheckArea AreasChecked => visual.Seen;
        internal bool Checking => checkingHand!=-2;
        internal bool HasAssessmentProof { get; private set; }

        // Empty hands already wear the issued barriers. The glove pack and observation
        // card offer the same check without forcing a round trip to an equipment cart.
        internal void Scan(Ray ray, int side, bool pressed, float dt)
        {
            if (!pressed)
            {
                if (side==checkingHand) StopScan();
                return;
            }
            if (checkingHand!=-2 && checkingHand!=side || held && held.actionId is not ("monitor" or "safety")) return;
            BindTargets();
            if (!room || !room.EmergencyActive || room.Suspended || room.encounter==null ||
                room.Talk && room.Talk.ControlsOpen || room.encounter.Finished)
            {
                StopScan();
                return;
            }
            var run=room.encounter;
            // The same card works at first contact and on reassessment. A tool
            // cannot skip consent or force a repeat before the initial check.
            bool monitor=run.Has("safety");
            checkingHand=side;
            if (visual.Sweep(ToAxis(ray.direction),dt,room.SurroundingsVisible))
            {
                Note("look_around",room.Surroundings);
                room.ShowObservation(room.Surroundings);
                if (!room.Assessment && run.SelectedPatient==0) room.CoachTechnique(room.ContactInstruction);
                if (side>=0) { controller=side; Pulse(.11f,.035f); }
            }
            int id=run.SelectedPatient;
            if (id<0 || room.SelectingPatient || id>=room.patients.Length) return;
            var person=room.patients[id].transform;
            if (!person) return;
            bool accepted=room.Talk && room.Talk.HasConsent(id);
            // During pressure the palm itself covers the dressing. Only ask for
            // an extra look at it once the worker has released and settled.
            bool dressing=monitor && run.Has("pressure") && room.Primary.stabilized;
            string action=monitor?"monitor":"safety";
            bool eligible=run.Evaluate(action)==CareDecision.Recorded &&
                (!monitor || room.Primary.stabilized);
            bool visible=room.CanObserve(person);
            CheckArea area=visible?LookAt(id,person,ray,dressing):CheckArea.None;
            var step=visual.Observe(id,area,room.elapsed,dt,monitor,eligible,dressing,accepted);
            progress=visual.Progress;
            if (step==SurveyEvent.None) return;
            if (side>=0) { controller=side; Pulse(.16f,.04f); }
            string finding=step switch
            {
                SurveyEvent.Face=>"Checked responsiveness",
                SurveyEvent.Chest=>"Observed breathing",
                SurveyEvent.Dressing=>"Examined the dressing",
                _=>null
            };
            if (finding!=null)
            {
                Note("look_"+area, finding+" · "+room.patientLabels[id]);
                room.ShowObservation(finding+" · "+room.patientLabels[id]);
                if (!room.Assessment && run.NextAction==action) room.CoachTechnique(room.ContactInstruction);
                return;
            }
            room.observation=room.Findings(id);
            room.ShowObservation(room.observation);
            if (step==SurveyEvent.NeedsPermission || step==SurveyEvent.NeedsSurvey)
            {
                // Neither an unanswered request nor looking at a previous record counts.
                Note("check_incomplete",step==SurveyEvent.NeedsPermission?"No permission recorded":"Scene not surveyed");
                if (!room.Assessment) room.CoachTechnique(room.ContactInstruction);
                return;
            }
            if (step==SurveyEvent.Repeat)
            {
                Note("check:"+action, "Checked patient "+room.patientLabels[id]+" again");
                if (!room.Assessment) room.CoachTechnique("Keep watching for changes. "+room.CurrentTrainingInstruction);
                else if (!monitor)
                {
                    // The observation was logged. A different first-check acknowledgement
                    // would identify the priority patient without looking at the findings.
                    room.feedback="Action recorded.";
                    status="Interaction recorded.";
                }
                return;
            }
            if (!monitor) Note("barrier","Issued gloves in use · patient gave permission");
            HasAssessmentProof=true;
            try { Commit(action); }
            finally { HasAssessmentProof=false; }
        }

        internal void CancelSurvey(int side)
        {
            if (checkingHand==side) StopScan();
        }

        void StopScan(bool reset=false)
        {
            if (checkingHand!=-2) progress=0;
            checkingHand=-2;
            if (reset) visual.ChangeSubject(); else visual.Release();
        }

        static Axis ToAxis(Vector3 v)=>new Axis(v.x,v.y,v.z);
        internal Vector3 ReferencePoint(int id,CheckArea area)
        {
            // A camera or an empty hand can inspect the lead before the first
            // pickup has bound the treatment manager to the room.
            if (!room) room=GetComponent<PracticeRoom>();
            if (!room || room.patients==null || (uint)id>=(uint)room.patients.Length || !room.patients[id])
                return new Vector3(float.NaN,float.NaN,float.NaN);
            var person=room.patients[id].transform;
            var actor=room.CastStage?room.CastStage.ActorFor(person):null;
            if (area==CheckArea.Dressing)
            {
                var band=SiteFor(id,"pressure");
                if (band) return band.transform.position;
                // The dressing belongs on the sleeve even if an editor variant
                // lost its contact component. It can never be a chest check.
                if (actor && actor.Bone("WoundTarget") is Transform wound) return wound.position;
                return new Vector3(float.NaN,float.NaN,float.NaN);
            }
            // Aim at the animated skin side of the skeleton, not the buried joint.
            bool face=area==CheckArea.Face;
            if (actor)
            {
                var origin=face?actor.Head:actor.Chest;
                var marker=actor.Bone(face?"AssessmentTarget":"ClothingTarget");
                if (origin && marker)
                {
                    var edge=marker.position;
                    if (!face && actor.Bone("Neck") is Transform neck)
                        edge+=(neck.position-origin.position)*.15f;
                    return Vector3.Lerp(origin.position,edge,.78f);
                }
                if (origin) return origin.position;
            }
            return person.position+Vector3.up*(face?1.56f:1.17f);
        }

        CheckArea LookAt(int id,Transform person,Ray ray,bool dressing)
        {
            CheckArea area=CheckArea.None;
            float best=float.PositiveInfinity;
            Probe(CheckArea.Face);
            Probe(CheckArea.Chest);
            if (dressing) Probe(CheckArea.Dressing);
            return area;

            void Probe(CheckArea part)
            {
                var p=ReferencePoint(id,part);
                float error=VisualCheck.Aim(ToAxis(ray.origin),ToAxis(ray.direction),ToAxis(p));
                if (!(error<best)) return;
                if (Physics.Linecast(ray.origin,p,out var hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(person)) return;
                var eye=Camera.main;
                if (!eye || (eye.transform.position-p).sqrMagnitude>3.2f*3.2f ||
                    Physics.Linecast(eye.transform.position,p,out hit,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore)
                    && !hit.collider.transform.IsChildOf(person)) return;
                area=part;
                best=error;
            }
        }
    }
}
