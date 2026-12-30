using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    // A listener is a real scene role, not an index inferred from a particular costume.
    [DisallowMultipleComponent]
    public sealed partial class RoomTalk : MonoBehaviour
    {
        internal sealed class Listener
        {
            internal Transform anchor;
            internal PracticePatient person;
            internal CrowdBystander witness;
            internal PulseCastActor actor;
            internal string name;
            internal int id;
            internal bool Hearing => anchor && anchor.gameObject.activeInHierarchy &&
                (!actor || !actor.Member.Infant);
            internal Vector3 Location => actor && actor.Head ? actor.Head.position :
                anchor.position+Vector3.up*1.27f;
            internal bool Young => actor && !actor.Member.Adult;
        }

        readonly List<Listener> listeners=new List<Listener>(19);
        readonly CallConfirmation phone=new CallConfirmation();
        readonly CallConfirmation personal=new CallConfirmation();
        internal readonly PracticeDial dial=new PracticeDial();
        readonly bool[] consent=new bool[3];
        readonly Listener[] patients=new Listener[3];
        PracticeRoom room;
        PracticeSession session;
        ScenarioRoutine routine;
        TreatmentManager care;
        PracticePlayer desktop;
        Listener caller, currentSpeaker;
        Transform eye;
        Vector3 entry;
        float captionLeft,lastAt;
        int utterance;
        bool connectionWaiting;
        int serial;
        bool initialized,voiced;
        VoiceCommand previous;
        Listener previousPerson;
        public bool WaitingForCall => phone.Pending || personal.Pending;
        public bool HasConsent(int id) => (uint)id<3 && consent[id];
        internal event Action<PulseCastActor,Transform,Reply,bool> Line;
        internal bool CanCommunicate => initialized && room && !room.Suspended &&
            !session.dashboard && room.encounter!=null && !room.encounter.Finished;
        public string Caption { get; private set; }="";
        public string Speaker { get; private set; }="";
        internal bool ShowingCaption => !string.IsNullOrEmpty(Caption) && captionLeft>0;
        internal bool ReservedForReply => connectionWaiting || ShowingCaption;
        internal int Utterance => utterance;

        // Only a real playing clip can suppress fallback text. Old audio
        // callbacks may arrive after the player has addressed someone else.
        internal void Playback(int id,float seconds)
        {
            if (id!=utterance || !ShowingCaption) return;
            voiced=float.IsFinite(seconds) && seconds>0;
            if (voiced) captionLeft=Math.Max(captionLeft,Math.Min(14f,seconds+.22f));
        }
        internal bool Responding(PulseCastActor who) => ShowingCaption && currentSpeaker?.actor==who;

        internal void Install(PracticeRoom owner)
        {
            if (initialized || !owner || owner.scenarioId<0) return;
            room=owner;
            session=PracticeSession.Get();
            care=GetComponent<TreatmentManager>();
            routine=owner.Routine;
            if (routine) routine.DutyFinished+=JobEnded;
            eye=Camera.main? Camera.main.transform : null;
            desktop=FindAnyObjectByType<PracticePlayer>();
            entry=desktop?desktop.transform.position:eye?eye.position:Vector3.zero;
            for(int i=0;i<3;i++)
            {
                var p=owner.patients[i];
                var lead=owner.CastStage?owner.CastStage.ActorFor(p.transform):null;
                patients[i]=Add(p.transform,p,null,lead,i);
            }
            foreach(var role in FindObjectsByType<CrowdBystander>())
                if (role && role.gameObject.scene==room.gameObject.scene)
                    Add(role.transform,null,role,role.Cast,-1);
            InstallInput();
            initialized=true;
        }

        Listener Add(Transform anchor,PracticePatient p,CrowdBystander w,PulseCastActor actor,int id)
        {
            var t=new Listener {anchor=anchor,person=p,witness=w,actor=actor,id=id};
            t.name=actor?actor.Member.name:p?"Person "+room.patientLabels[id]:"Bystander";
            listeners.Add(t);
            return t;
        }
        internal Listener Patient(int id) => (uint)id<3?patients[id]:null;
        internal Listener For(Transform t)
        {
            if (t) foreach(var x in listeners)
                if (x.anchor==t || t.IsChildOf(x.anchor)) return x;
            return null;
        }

        internal bool Within(Listener listener,float range)
        {
            if (listener==null || !listener.Hearing || !eye) return false;
            var aim=listener.Location;
            if ((aim-eye.position).sqrMagnitude>range*range) return false;
            // Permit the target's own solid colliders, never walls or fixed equipment.
            return !Physics.Linecast(eye.position,aim,out var hit,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(listener.anchor);
        }

        internal Listener Resolve(Ray ray)
        {
            if (!CanCommunicate || !eye) return null;
            if (Physics.Raycast(ray,out var hit,6.5f,~0,QueryTriggerInteraction.Collide))
            {
                var target=For(hit.transform);
                if (Within(target,6.5f)) return target;
            }
            // Fall back to a narrow cone over the chest. A prop can mask the exact pointer.
            Listener best=null;
            float cost=1;
            foreach(var t in listeners)
            {
                if (!t.Hearing) continue;
                var v=t.Location-Vector3.up*.235f-ray.origin;
                float z=Vector3.Dot(v,ray.direction);
                if (z<.08f || z>6.5f) continue;
                float radius=Mathf.Min(.47f,.23f+z*.055f);
                float c=(v-ray.direction*z).sqrMagnitude/(radius*radius)+z*.024f;
                if (c>=cost || !Within(t,6.5f)) continue;
                cost=c;
                best=t;
            }
            return best;
        }

        Listener Nearby(WitnessDuty duty)
        {
            Listener best=null;
            float distance=float.PositiveInfinity;
            if (!routine) return null;
            foreach(var t in listeners)
            {
                if (!t.witness || t.Young || !routine.CanAssist(t.witness,duty) || !Within(t,11f)) continue;
                float d=(t.Location-eye.position).sqrMagnitude;
                if (d>=distance) continue;
                best=t;
                distance=d;
            }
            return best;
        }

        // A reply from a moment ago cannot carry into the new medical state.
        // Invalidate pending recognizer and clip callbacks as well as visible captions.
        internal void EndOrdinaryConversation()
        {
            bool alreadyReleased=!waitForNeutral && !BusyAtArrival && !wristPress;
            CancelInput();
            if (alreadyReleased) waitForNeutral=false;
            var actor=currentSpeaker?.actor;
            if (actor && ShowingCaption) actor.StopSpeech(actor.SpeechToken);
            utterance=unchecked(utterance+1);
            captionLeft=0;
            voiced=connectionWaiting=false;
            Caption=Speaker="";
            previous=VoiceCommand.None;
            currentSpeaker=previousPerson=caller=null;
        }

        internal bool Dispatch(VoiceCommand intent,Listener target)
        {
            if (!CanCommunicate || intent==VoiceCommand.None || intent==VoiceCommand.VoiceCancel)
                return false;
            if (target!=null && !Within(target,Exchange.IsRequest(intent)?6.5f:3.2f))
            {
                Notify("Move within speaking distance and face the person again.");
                return false;
            }
            if (previous==intent && previousPerson==target && Time.time-lastAt<.45f) return false;
            previous=intent;
            previousPerson=target;
            lastAt=Time.time;
            if (!room.EmergencyActive)
            {
                if (target!=null && Exchange.IsConversation(intent))
                {
                    if (target.Young) Say(target,Reply.Observe("They look up."),true);
                    else Say(target,Exchange.Patient(intent,room.scenarioId,PatientStage.Ordinary,true),true);
                    return true;
                }
                Notify("No incident has been reported.");
                return false;
            }
            if (Exchange.IsRequest(intent))
            {
                room.AcknowledgeSituation();
                return Request(intent,target);
            }
            if (!Exchange.IsConversation(intent)) return false;
            if (target==null)
            {
                Notify("Face the person you want to speak with.");
                return false;
            }
            Reply response;
            if (target.person)
            {
                int id=target.id;
                response=id==0 ? Exchange.Patient(intent,room.scenarioId,room.Primary.Stage,room.Primary.CanSpeak,
                    DeviceStatus()) :
                    Exchange.Secondary(intent,id==room.Visit.minorInjury);
                // Conversing gives observable findings, without choosing a patient or diagnosis.
                if (room.SelectingPatient && !room.RevisingPriority) room.Inspect(id);
            }
            else
            {
                var w=target.witness;
                if (w && w.Response!=null && w.Response.Duty!=WitnessDuty.None && w.Response.Duty!=WitnessDuty.Answer)
                {
                    Say(target,Reply.Observe("Their attention is on another task."),true);
                    return false;
                }
                if (w && routine) routine.AssignDuty(w,WitnessDuty.Answer);
                response=Exchange.Witness(intent,room.scenarioId,w && w.SawIncident,
                    w && w.Response!=null && w.Response.HeardIncident,Variant);
            }
            if (target.Young)
                response=intent==VoiceCommand.RequestConsent ?
                    Reply.Observe("They look to the adult beside them.") :
                    target.person ? target.id==room.Visit.minorInjury ?
                    Reply.Observe("They show you a small scrape and nod.",ReplyGesture.Nod) :
                    Reply.Observe("They look shaken but alert.") :
                    Reply.Observe("They look toward the adult with them.");
            if (!response.Valid || !Say(target,response,true)) return false;
            if (intent==VoiceCommand.RequestConsent && target.person && !target.Young && !consent[target.id] &&
                (response.gesture==ReplyGesture.Nod || response.key=="yes_help" || response.key=="yes_check"))
            {
                consent[target.id]=true;
                room.ConsentGranted(target.id);
            }
            room.AcknowledgeSituation();
            Record(intent,target,CommandGrammar.Text(intent)+"  "+response.text);
            return true;
        }

        DeviceReport DeviceStatus()
        {
            if (room.scenarioId!=0 || !care) return DeviceReport.Unknown;
            if (room.encounter.Has("epinephrine") || care.DeviceState is "Activated" or "Lift" or "Guard" or "Spent")
                return DeviceReport.Used;
            if (care.held && care.held.actionId=="epinephrine") return DeviceReport.InHand;
            return care.HasPersonalDevice ? DeviceReport.InPouch : DeviceReport.Unknown;
        }

        bool Variant => ((++serial+room.Visit.story)&1)==1;

        bool Request(VoiceCommand intent,Listener target)
        {
            var duty=Exchange.Duty(intent);
            if (duty==WitnessDuty.Call && (room.encounter.Has("call") || WaitingForCall))
            {
                Notify(WaitingForCall ? "A simulated call is connecting." : "The simulated call is connected.");
                return false;
            }
            // Looking at the patient while calling out invites the nearest available adult.
            // Explicitly addressing a particular witness cannot silently substitute another.
            if (target==null || target.person) target=Nearby(duty);
            if (target==null || !target.witness || !routine)
            {
                Notify("Nobody answered that request.");
                return false;
            }
            var helper=target.witness;
            bool possible=!target.Young && routine.CanAssist(helper,duty);
            bool assigned=possible && (duty switch
            {
                WitnessDuty.CollectKit=>care && care.RequestSupplies(helper),
                WitnessDuty.MeetResponders=>routine.MeetResponders(helper,entry),
                _=>routine.AssignDuty(helper,duty)
            });
            if (!assigned)
            {
                Reply refusal=target.Young?Reply.Observe("They stay with their group."):
                    Exchange.Decline(helper.Response!=null && helper.Response.Duty!=WitnessDuty.None,possible);
                Say(target,refusal,true);
                Record(intent,target,"Request declined");
                return false;
            }
            if (duty==WitnessDuty.Call)
            {
                caller=target;
                phone.Start(room.encounter.Has("call"),room.Visit.seed);
            }
            Say(target,Exchange.Accepted(duty,Variant),true);
            Record(intent,target,"Accepted · "+CommandGrammar.Text(intent));
            return true;
        }

        void Record(VoiceCommand intent,Listener who,string detail)
        {
            if (room.EmergencyActive)
                room.encounter.Note("communication:"+intent,room.elapsed,who.name+" · "+detail,ActionKind.Communication);
        }

        void JobEnded(CrowdBystander role,WitnessDuty duty,bool success)
        {
            if (!CanCommunicate || !role || duty is WitnessDuty.None or WitnessDuty.Answer or WitnessDuty.Call) return;
            var t=For(role.transform);
            if (t==null) return;
            room.encounter.Note("helper:"+duty,room.elapsed,
                t.name+(success?" completed the task":" could not finish the task"),ActionKind.Communication);
            Reply reply=Exchange.Finished(duty,success);
            if (reply.Valid && Within(t,9f)) Say(t,reply,false);
            else if (!success) Notify("The helper couldn't finish that request.");
        }

        void CallTick(float dt)
        {
            if (!CanCommunicate) return;
            if (dt>0 && float.IsFinite(dt)) captionLeft=Math.Max(0f,captionLeft-dt);
            if (connectionWaiting) AcknowledgeConnection();
            if (personal.Step(dt,true,room.encounter.Has("call"),false))
            {
                if (room.TryAction("call")) Notify("Training line connected. Location shared in the simulation.");
            }
            if (dial.Open && room.encounter.Has("call")) CloseControls();
            if (!phone.Pending || !CanCommunicate) return;
            bool working=caller!=null && caller.witness && caller.witness.isActiveAndEnabled &&
                caller.witness.Response!=null && caller.witness.Response.Duty==WitnessDuty.Call;
            if (phone.Step(dt,working,room.encounter.Has("call"),room.Suspended))
            {
                if (!room.TryAction("call")) return;
                Record(VoiceCommand.CallForHelp,caller,"Simulated call connected");
                connectionWaiting=true;
                AcknowledgeConnection();
            }
            else if (!working && !room.encounter.Has("call"))
                Notify("The simulated call did not connect.");
        }

        // Record the actual call time immediately. Let the acceptance finish
        // before speaking again, even when the user pauses during the call.
        void AcknowledgeConnection()
        {
            if (ShowingCaption || !CanCommunicate) return;
            connectionWaiting=false;
            if (caller==null || !caller.Hearing || !Within(caller,12f) ||
                !Say(caller,Exchange.Finished(WitnessDuty.Call,true),true))
                Notify("Simulated call connected.");
        }

        internal bool Say(Listener t,Reply line,bool directlyAddressed)
        {
            if (t==null || !t.Hearing || !line.Valid || room.Suspended) return false;
            if (!directlyAddressed && ReservedForReply) return false;
            if (t.Young && line.Voiced) return false;
            var previousActor=currentSpeaker?.actor;
            if (previousActor && previousActor!=t.actor && ShowingCaption)
                previousActor.StopSpeech(previousActor.SpeechToken);
            if (directlyAddressed) notice="";
            currentSpeaker=t;
            utterance=unchecked(utterance+1);
            voiced=false;
            captionLeft=line.Seconds;
            Caption=line.text;
            Speaker=t.name;
            if (t.actor)
            {
                t.actor.Respond(line,eye);
                if (line.Voiced) Line?.Invoke(t.actor,t.anchor,line,directlyAddressed);
            }
            return true;
        }

        void OnDestroy()
        {
            if (routine) routine.DutyFinished-=JobEnded;
        }
    }
}
