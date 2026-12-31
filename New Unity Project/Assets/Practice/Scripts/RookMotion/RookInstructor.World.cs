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
        Vector3 perch;
        bool needsAnchor, pointing, arriving, perched;
        float nextCheck, arriveAge, hoverClock;
        int briefBeat;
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

        internal void Ask()
        {
            if (!isActiveAndEnabled || !session || !RookBrief.Allowed(session.certification,session.Presenting) ||
                !room || room.Suspended) return;
            if (room.EmergencyActive && room.CaseOpen && !room.SelectingPatient && !room.SelectingCondition &&
                !string.IsNullOrEmpty(room.CurrentTrainingInstruction))
            {
                Repeat();
                return;
            }
            string line=RookBrief.Topic(room.scenarioId,briefBeat++,room.EmergencyActive,room.LocationBrief);
            if (string.IsNullOrEmpty(line)) return;
            Present(line,RookGesture.Explain);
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
                perched=arriving=false;
                return;
            }
            var eye=Camera.main;
            var head=eye.transform;
            float dt=Time.unscaledDeltaTime;
            hoverClock+=dt;
            float distance=(robot.position-head.position).sqrMagnitude;
            if (needsAnchor || Time.unscaledTime>=nextCheck || distance<1.24f*1.24f)
            {
                nextCheck=Time.unscaledTime+.14f;
                Vector3 forward=Vector3.ProjectOnPlane(head.forward,Vector3.up);
                if (forward.sqrMagnitude<.001f) forward=Vector3.Cross(head.right, Vector3.up);
                if (forward.sqrMagnitude<.001f) { robot.gameObject.SetActive(false); perched=false; return; }
                Quaternion gaze=Quaternion.LookRotation(forward.normalized,Vector3.up);
                var target=Landmark();
                bool hasTarget=target && target.gameObject.activeInHierarchy;
                Vector3 protectedPoint=hasTarget ? target.position :
                    room.EmergencyActive && room.patients.Length>0 && room.patients[0] ?
                        room.patients[0].transform.position+Vector3.up*1.24f : head.position;
                Axis relative=Local(protectedPoint);
                float half=spatial ? .83f : Mathf.Atan(Mathf.Tan(.5f*eye.fieldOfView*Mathf.Deg2Rad)*eye.aspect);
                // Hold a station like a Ghost or BD-1. Re-pick only when that
                // perch would sit in the working lane, too close, or blocked.
                bool keep=perched && robot.gameObject.activeSelf && Safe(perch);
                if (!keep)
                {
                    perched=false;
                    robot.gameObject.SetActive(false);
                    for(int i=0;i<RookGuide.Options;i++)
                    {
                        var p=RookGuide.Candidate(i,half,head.position.y);
                        var aim=head.position+gaze*new Vector3(p.X,p.Y,p.Z);
                        if (!Safe(aim)) continue;
                        perch=aim;
                        perched=true;
                        arriving=!session.reducedMotion;
                        arriveAge=0f;
                        Vector3 from=aim-Vector3.up*.38f;
                        robot.SetPositionAndRotation(from,Quaternion.LookRotation(aim-head.position));
                        robot.gameObject.SetActive(true);
                        if (pending is RookGesture.Attend or RookGesture.Explain)
                            motion.Cue(RookGesture.Celebrate,1.2f);
                        break;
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
                    if (viewport.z<=0f || viewport.y<.12f || viewport.y>.88f) return false;
                    int mask=Physics.DefaultRaycastLayers;
                    return !Physics.CheckSphere(v,RookGuide.Radius,mask,QueryTriggerInteraction.Ignore) &&
                        !Physics.Linecast(head.position,v,mask,QueryTriggerInteraction.Ignore);
                }
            }
            if (!robot.gameObject.activeSelf) return;
            Vector3 hover=perch;
            if (!session.reducedMotion && perched)
            {
                Vector3 away=Vector3.ProjectOnPlane(perch-head.position,Vector3.up);
                Vector3 right=away.sqrMagnitude>.001f ? Vector3.Cross(Vector3.up,away.normalized) : head.right;
                var drift=RookGuide.HoverDrift(hoverClock);
                hover=perch+right*drift.X+Vector3.up*drift.Y+away.normalized*drift.Z;
            }
            if (arriving)
            {
                arriveAge+=dt;
                float t=Mathf.Clamp01(arriveAge/.9f);
                t*=t*(3f-2f*t);
                robot.position=Vector3.Lerp(perch-Vector3.up*.38f,hover,t);
                if (arriveAge>=.9f) arriving=false;
            }
            else robot.position=Vector3.Lerp(robot.position,hover,1f-Mathf.Exp(-4.2f*dt));
            var lookTarget=Landmark();
            Vector3 face;
            if (elapsed<2.1f) face=robot.position-head.position;
            else if (lookTarget) face=robot.position-lookTarget.position;
            else face=-Vector3.ProjectOnPlane(head.forward,Vector3.up);
            if (face.sqrMagnitude<.001f) face=robot.position-head.position;
            Quaternion look=Quaternion.LookRotation(face.normalized);
            if (arriving) look=Quaternion.AngleAxis(RookGuide.ArrivalSpin(arriveAge,session.reducedMotion),Vector3.up)*look;
            robot.rotation=session.reducedMotion ? look :
                Quaternion.Slerp(robot.rotation,look,1f-Mathf.Exp(-4.5f*dt));
        }
    }
}
