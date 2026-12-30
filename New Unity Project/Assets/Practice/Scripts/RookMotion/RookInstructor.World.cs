using UnityEngine;
using Axis = System.Numerics.Vector3;

namespace First180.Practice
{
    public partial class RookInstructor
    {
        RookMotion motion;
        Transform robot;
        TreatmentManager care;
        RookGesture pending;
        Transform focus;
        bool needsAnchor, pointing;
        float nextCheck;
        public RookMotion Companion => motion;
        public RookGesture Response => pending;

        void Mount()
        {
            if (session.certification || !room || room.scenarioId<0) return;
            var audio=GetComponent<PracticeAudio>();
            care=GetComponent<TreatmentManager>();
            if (!audio || !audio.robot) return;
            robot=audio.robot;
            robot.gameObject.SetActive(false);
            motion=RookMotion.Mount(robot);
            if (motion) robot.localScale=Vector3.one*.695f;
        }

        void Respond(RookGesture cue)
        {
            pending=cue;
            pointing=false;
            focus=null;
            needsAnchor=true;
            nextCheck=0;
            if (!motion) return;
            motion.ReducedMotion=session.reducedMotion;
            motion.Cue(cue,cue==RookGesture.Celebrate?3.5f:1.85f);
        }

        internal void Repeat()
        {
            if (!isActiveAndEnabled || !session || session.certification || !room || room.Suspended) return;
            if (room.EmergencyActive && !room.SelectingPatient && !room.SelectingCondition &&
                room.encounter?.NextAction is "safety" or "monitor")
                Present(room.CurrentTrainingInstruction,RookGesture.Attend);
            else Present(string.IsNullOrEmpty(caption.text) ? room.feedback : caption.text,pending);
        }

        void OnDisable()
        {
            if (robot) robot.gameObject.SetActive(false);
            if (canvas) canvas.enabled=false;
        }

        Transform Landmark()
        {
            var visit=room.encounter;
            if (!care || visit==null || !RookGuide.AllowFocus(session.certification,room.EmergencyActive,
                room.SelectingPatient,room.SelectingCondition,visit.SelectedPatient,visit.NextAction,room.Suspended)) return null;
            string action=visit.NextAction;
            if (action=="monitor") return null;
            if (action=="epinephrine" && care.HasPersonalDevice && !care.held)
                return care.PocketOpen ? care.PersonalTrainer.transform : care.ZipTarget;
            var site=care.SiteFor(visit.SelectedPatient,action);
            return site && site.isActiveAndEnabled ? site.transform : null;
        }

        void CompanionTick(bool visible)
        {
            if (!motion || !robot) return;
            motion.Paused=room.Paused;
            motion.ReducedMotion=session.reducedMotion;
            if (!visible || session.certification || !Camera.main)
            {
                if (robot.gameObject.activeSelf) robot.gameObject.SetActive(false);
                needsAnchor=true;
                return;
            }
            var eye=Camera.main;
            var head=eye.transform;
            float distance=(robot.position-head.position).sqrMagnitude;
            if (needsAnchor || Time.unscaledTime>=nextCheck || distance<1.24f*1.24f)
            {
                nextCheck=Time.unscaledTime+.14f;
                Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
                if (forward.sqrMagnitude<.001f) forward=Vector3.Cross(head.right, Vector3.up);
                if (forward.sqrMagnitude<.001f) { robot.gameObject.SetActive(false); return; }
                Quaternion gaze=Quaternion.LookRotation(forward.normalized,Vector3.up);
                var target=Landmark();
                bool hasTarget=target && target.gameObject.activeInHierarchy;
                Vector3 protectedPoint=hasTarget ? target.position :
                    room.EmergencyActive && room.patients.Length>0 && room.patients[0] ?
                        room.patients[0].transform.position+Vector3.up*1.24f : head.position;
                Axis relative=Local(protectedPoint);
                float half=spatial ? .83f : Mathf.Atan(Mathf.Tan(.5f*eye.fieldOfView*Mathf.Deg2Rad)*eye.aspect);
                // Keep a chosen spot in the room until it would get between the learner and
                // their work. Never drag the companion through furniture to catch the camera.
                bool keep=robot.gameObject.activeSelf && Safe(robot.position);
                if (!keep)
                {
                    robot.gameObject.SetActive(false);
                    if (needsAnchor)
                    {
                        for(int i=0;i<RookGuide.Options;i++)
                        {
                            var p=RookGuide.Candidate(i,half,head.position.y);
                            var aim=head.position+gaze*new Vector3(p.X,p.Y,p.Z);
                            if (!Safe(aim)) continue;
                            robot.SetPositionAndRotation(aim,Quaternion.LookRotation(aim-head.position));
                            robot.gameObject.SetActive(true);
                            break;
                        }
                    }
                }
                needsAnchor=false;
                if (focus!=target || !hasTarget)
                {
                    if (pointing) motion.Cue(RookGesture.Attend);
                    focus=target;
                    pointing=false;
                }
                if (!pointing && hasTarget && robot.gameObject.activeSelf && elapsed>1.25f &&
                    relative.Z>.1f && Vector3.Distance(robot.position,target.position)<4f)
                {
                    motion.PointAt(target,Mathf.Min(3.5f,duration-elapsed));
                    pointing=true;
                }

                Axis Local(Vector3 v)
                {
                    Vector3 a=Quaternion.Inverse(gaze)*(v-head.position);
                    return new Axis(a.x,a.y,a.z);
                }
                bool Safe(Vector3 v)
                {
                    if (!RookGuide.Clear(Local(v),relative,half)) return false;
                    Vector3 viewport=eye.WorldToViewportPoint(v);
                    if (viewport.y<.335f || viewport.y>.691f || viewport.z<=0f) return false;
                    int mask=Physics.DefaultRaycastLayers;
                    return !Physics.CheckSphere(v,RookGuide.Radius,mask,QueryTriggerInteraction.Ignore) &&
                        !Physics.Linecast(head.position,v,mask,QueryTriggerInteraction.Ignore);
                }
            }
            if (robot.gameObject.activeSelf && !session.reducedMotion)
                robot.rotation=Quaternion.Slerp(robot.rotation,Quaternion.LookRotation(robot.position-head.position),
                    1f-Mathf.Exp(-6f*Time.unscaledDeltaTime));
        }
    }
}
