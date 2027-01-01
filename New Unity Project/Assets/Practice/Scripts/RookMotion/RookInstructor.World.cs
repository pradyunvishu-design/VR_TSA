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
        Vector3 perch, stationOrigin, glideVelocity;
        bool pointing, perched, showingResult, talking;
        float nextCheck, hoverClock;
        Quaternion bearing;
        RookTurns turns;
        public int ArrivalPlays => turns.Arrivals;
        public int VictoryPlays => turns.Victories;
        public float SpinDegreesRemaining => turns.Remaining;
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
            if (room.result != null && room.result.completed && room.result.score < 100)
                cue = RookGesture.Attend;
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
            Park();
            if (canvas) canvas.enabled=false;
        }

        Transform Landmark()
        {
            var visit=room.encounter;
            if (!care || visit==null || !RookGuide.AllowFocus(session.certification,room.EmergencyActive,
                room.SelectingPatient,room.SelectingCondition,visit.SelectedPatient,visit.NextAction,room.Suspended)) return null;
            string action=visit.NextAction;
            if (action=="monitor") return null;
            if (action=="epinephrine" && care.HasPersonalDevice && care.PersonalTrainer && !care.held)
                return care.PocketOpen ? care.PersonalTrainer.transform : care.ZipTarget;
            var site=care.SiteFor(visit.SelectedPatient,action);
            return site && site.isActiveAndEnabled ? site.transform : null;
        }

        void Park()
        {
            if (robot && robot.gameObject.activeSelf) robot.gameObject.SetActive(false);
            perched=false;
        }

        void CompanionTick(bool captionVisible)
        {
            if (!motion || !robot) return;
            motion.Paused=room.Paused;
            motion.ReducedMotion=session.reducedMotion;
            var eye=Camera.main;
            if (!eye || session.certification || session.loading || session.dashboard ||
                session.landingPreview || room.Paused)
            {
                Park();
                nextCheck=0;
                return;
            }

            bool finished=room.result!=null;
            bool conversation=room.Talk && room.Talk.ControlsOpen || room.WorkspaceOpen;
            bool changed=finished!=showingResult || conversation!=talking;
            showingResult=finished;
            talking=conversation;
            float dt=Time.unscaledDeltaTime;
            var head=eye.transform;
            Vector3 toRobot=robot.position-head.position;
            // React to snap turns and travel immediately. The more expensive
            // room and patient clearance tests need only run around 7 Hz.
            if (changed || Time.unscaledTime>=nextCheck ||
                perched && (toRobot.sqrMagnitude<1.24f*1.24f || Vector3.Dot(head.right,toRobot)>-.32f))
            {
                nextCheck=Time.unscaledTime+.14f;
                var target=captionVisible ? Landmark() : null;
                if (target && !target.gameObject.activeInHierarchy) target=null;
                if (!FindStation(eye,target)) { Park(); return; }
                if (focus!=target || !target)
                {
                    if (pointing && motion.CurrentGesture==RookGesture.Point) motion.Cue(RookGesture.Attend);
                    focus=target;
                    pointing=false;
                }
                if (!pointing && target && elapsed>1.25f && duration-elapsed>.35f &&
                    Vector3.Dot(head.forward,target.position-head.position)>.1f &&
                    Vector3.Distance(robot.position,target.position)<4f)
                {
                    motion.PointAt(target,Mathf.Min(3.5f,duration-elapsed));
                    pointing=true;
                }
            }
            if (!perched) return;

            bool reduced=session.reducedMotion;
            turns.Advance(dt,reduced,finished,finished && room.result.score==100);
            Vector3 hover=perch;
            if (!reduced)
            {
                hoverClock+=dt;
                var drift=RookGuide.HoverDrift(hoverClock);
                hover+=head.right*drift.X+Vector3.up*drift.Y+head.forward*drift.Z;
                // The turn also lifts the body a little without entering the work area.
                float arc=Mathf.Sin(turns.Remaining*Mathf.Deg2Rad*.5f);
                hover+=Vector3.up*(arc*.065f);
            }
            // The clearance survey runs at 7 Hz. Carry velocity between its
            // samples so small changes of station do not produce a sawtooth glide.
            if (reduced)
            {
                glideVelocity=Vector3.zero;
                robot.position=perch;
            }
            else if (dt>0f)
                robot.position=Vector3.SmoothDamp(robot.position,hover,ref glideVelocity,.16f,4f,dt);

            // The rig faces local -Z. Hold a separate neutral bearing so that
            // shortest-path interpolation cannot swallow the full 360° turn.
            // RookPose handles the head and arm tracking for the remaining arc.
            Vector3 back=robot.position-head.position;
            if (pointing && focus && motion.CurrentGesture==RookGesture.Point)
                back=Vector3.RotateTowards(back,robot.position-focus.position,.62f,0f);
            Quaternion look=Quaternion.LookRotation(back);
            bearing=reduced ? look : Quaternion.Slerp(bearing,look,1f-Mathf.Exp(-7f*dt));
            robot.rotation=Quaternion.AngleAxis(turns.Remaining,Vector3.up)*bearing;
        }

        bool FindStation(Camera eye,Transform target)
        {
            var head=eye.transform;
            Quaternion gaze=head.rotation;
            Quaternion inverse=Quaternion.Inverse(gaze);
            float half=spatial ? .83f : Mathf.Atan(Mathf.Tan(.5f*eye.fieldOfView*Mathf.Deg2Rad)*eye.aspect);
            Axis tool=target ? Local(target.position) : default;
            Axis face=default, hands=default;
            if (!showingResult && room.EmergencyActive && room.patients.Length>0 && room.patients[0])
            {
                Vector3 origin=room.patients[0].transform.position;
                face=Local(origin+Vector3.up*1.55f);
                hands=Local(origin+Vector3.up*.99f);
            }
            // Keep a world anchor while it stays beside the player. During
            // conversation leave the left menu free. At debrief use the margin.
            bool sideMenu=!spatial && !showingResult && (talking || room.Talk && room.Talk.CaptionsVisible);
            if (perched)
            {
                // Walk alongside the learner. Ignore a small lean, and slide
                // toward the next clear station without chasing head rotation.
                Vector3 travel=Vector3.ProjectOnPlane(head.position-stationOrigin,Vector3.up);
                if (Safe(perch))
                {
                    if (!session.reducedMotion && travel.sqrMagnitude>.04f && travel.sqrMagnitude<1.21f &&
                        Safe(perch+travel))
                    {
                        perch+=travel;
                        stationOrigin=head.position;
                    }
                    return true;
                }
            }
            for(int i=0;i<RookGuide.Options;i++)
            {
                var p=showingResult || sideMenu
                    ? RookGuide.PanelCandidate(i,half,head.position.y,showingResult,spatial)
                    : RookGuide.Candidate(i,half,head.position.y);
                Vector3 aim=head.position+gaze*new Vector3(p.X,p.Y,p.Z);
                if (!Safe(aim)) continue;
                perch=aim;
                stationOrigin=head.position;
                perched=true;
                bearing=Quaternion.LookRotation(aim-head.position);
                glideVelocity=Vector3.zero;
                robot.SetPositionAndRotation(perch,bearing);
                if (!robot.gameObject.activeSelf) robot.gameObject.SetActive(true);
                return true;
            }
            return false;

            Axis Local(Vector3 point)
            {
                Vector3 v=inverse*(point-head.position);
                return new Axis(v.x,v.y,v.z);
            }

            bool Safe(Vector3 point)
            {
                Axis local=Local(point);
                if (!RookGuide.Clear(local,tool,half) ||
                    face.Z>0 && !RookGuide.Clear(local,face,half) ||
                    hands.Z>0 && !RookGuide.Clear(local,hands,half)) return false;
                var view=eye.WorldToViewportPoint(point);
                if (view.z<=0f || view.y<.16f || view.y>.84f) return false;
                if (!spatial)
                {
                    if (showingResult && (view.x>.18f || view.x<.09f)) return false;
                    if (sideMenu && view.x<.34f) return false;
                    if (!showingResult && (view.y<.40f || view.y>.63f)) return false;
                }
                int mask=Physics.DefaultRaycastLayers;
                return !Physics.CheckSphere(point,RookGuide.Radius,mask,QueryTriggerInteraction.Ignore) &&
                    !Physics.Linecast(head.position,point,mask,QueryTriggerInteraction.Ignore);
            }
        }
    }
}
