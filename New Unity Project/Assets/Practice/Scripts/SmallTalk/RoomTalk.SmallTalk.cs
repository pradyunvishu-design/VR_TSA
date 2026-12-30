using UnityEngine;
using Point3 = System.Numerics.Vector3;

namespace First180.Practice
{
    public sealed partial class RoomTalk
    {
        const float HearingRange=5.7f;
        SmallTalkPace smallPace;
        Listener smallSpeaker;
        int smallTicket, smallSpeech;
        float smallCheck;

        partial void TickSmallTalk(float dt)
        {
            if (!CanCommunicate || !(dt>0) || !float.IsFinite(dt) ||
                room.Visit==null || room.Visit.scenario!=room.scenarioId ||
                (uint)room.scenarioId>=5 || !routine) return;
            if (smallPace==null)
            {
                smallPace=new SmallTalkPace(room.Visit);
                smallTicket=utterance;
            }
            bool incident=room.EmergencyActive;
            if (smallSpeaker==null && smallPace.Done(incident,room.elapsed)) return;
            // EndOrdinaryConversation intentionally advances the ticket at onset.
            bool interrupted=smallTicket!=utterance && !(incident && !smallPace.AfterOnset);
            if (smallTicket!=utterance || !ShowingCaption) smallSpeaker=null;
            smallTicket=utterance;
            bool busy=interrupted || !eye || session.landingPreview || BusyAtArrival || wristPress || waitForNeutral ||
                WaitingForCall || connectionWaiting || !string.IsNullOrEmpty(Status) ||
                !string.IsNullOrEmpty(room.observation) || room.CaseOpen ||
                (ShowingCaption && smallSpeaker==null);
            if (!busy && room.scenarioId==4 && InRefuge(eye.position)) busy=true;
            if (smallSpeaker!=null)
            {
                // Let an audible line finish if the player looks away. Release
                // the channel on departure, occlusion or loss of the speaker.
                smallCheck-=dt;
                if (busy || (smallCheck<=0f && !StillNearby(smallSpeaker)))
                {
                    YieldSmallTalk();
                    busy=true;
                }
                if (smallCheck<=0f) smallCheck=.2f;
            }
            bool clear=incident || room.calmTime>1.5f || !routine.ReadyForIncident ||
                (eye && patients[0]!=null && patients[0].Hearing &&
                 (eye.position-patients[0].Location).sqrMagnitude>11f*11f);
            switch (smallPace.Advance(dt,incident,room.elapsed,busy,smallSpeaker!=null,clear))
            {
                case SmallTalkTurn.Opening:
                    for (int i=0;i<smallPace.Count;i++)
                    {
                        var pair=smallPace.Option(i);
                        if (!smallPace.Fresh(pair) || !TryPair(pair,false)) continue;
                        smallPace.Open(pair);
                        break;
                    }
                    break;
                case SmallTalkTurn.Answer:
                    TryPair(smallPace.Pair,true);
                    break;
                case SmallTalkTurn.Concern:
                    OfferConcern();
                    break;
            }
        }

        // Same indoor boundary as AlpineShelterWind. Keep voices on their own
        // side of the refuge wall, even through the open doorway.
        static bool InRefuge(Vector3 p) =>
            p.x>=-7.52f && p.x<=-2.48f && p.z>=1.48f && p.z<=6.74f;

        Listener SmallRole(int slot)
        {
            foreach (var role in listeners)
                if (role.actor && role.actor.Slot==slot) return role;
            return null;
        }

        bool AdultWitness(Listener t) =>
            t!=null && t.witness && t.witness.isActiveAndEnabled && t.actor && t.actor.isActiveAndEnabled &&
            t.actor.Member!=null && t.actor.Member.Adult && t.actor.Head && t.Hearing &&
            t.actor.gameObject.scene==room.gameObject.scene && t.anchor.gameObject.scene==room.gameObject.scene &&
            t.witness.Cast==t.actor && t.witness.Response?.Duty==WitnessDuty.None;

        bool StillNearby(Listener t) =>
            AdultWitness(t) && Within(t,HearingRange+.65f) &&
            !Screened(eye.position,t.Location);

        bool Screened(Vector3 a,Vector3 b)
        {
            if (room.scenarioId==4 && InRefuge(a)!=InRefuge(b)) return true;
            return IncidentWindow.Screened(room.scenarioId,new Point3(a.x,a.y,a.z),new Point3(b.x,b.y,b.z));
        }

        // Require an active LOD and this player's actual view. An Editor camera
        // alone can set renderer.isVisible. Also guard the upper sign panels.
        bool InView(Listener t)
        {
            var cam=Camera.main;
            if (!cam || cam.transform!=eye ||
                !Within(t,HearingRange) || Screened(eye.position,t.Location)) return false;
            var p=cam.WorldToViewportPoint(t.Location);
            if (!(p.z>cam.nearClipPlane && p.x>=0 && p.x<=1 && p.y>=0 && p.y<=1)) return false;
            return Visible(t.actor.CloseView) || Visible(t.actor.FarView);

            bool Visible(SkinnedMeshRenderer skin) => skin && skin.enabled && skin.isVisible &&
                !skin.forceRenderingOff && skin.gameObject.activeInHierarchy &&
                (cam.cullingMask & (1<<skin.gameObject.layer))!=0;
        }

        static bool CanTurn(Listener who,Vector3 toward)
        {
            var v=toward-who.Location;
            v.y=0f;
            // Seat neighbours may look sideways. Express ignores targets past 94 degrees.
            return v.sqrMagnitude>.18f && Vector3.Dot(who.actor.Facing,v.normalized)>=-.055f;
        }

        bool ClearBetween(Listener a,Listener b) =>
            !Screened(a.Location,b.Location) &&
            (!Physics.Linecast(a.Location,b.Location,out var hit,Physics.DefaultRaycastLayers,
                QueryTriggerInteraction.Ignore) || hit.transform.IsChildOf(b.anchor));

        static bool FreeToTalk(Listener t) => !t.actor.IsTalking &&
            t.actor.Activity is VenueActivity.Idle or VenueActivity.Listening or VenueActivity.Talking;

        // Two walkers may meet just before one turns away. Leave that meeting
        // silent when there is no time for even the standard caption and pause.
        bool TimeForReply(Listener a,Listener b,SmallTalkPair pair)
        {
            float hold=pair.opening.Seconds+smallPace.Gap;
            if (!routine.BeforeNextTurn(a.witness,hold,out var x) ||
                !routine.BeforeNextTurn(b.witness,hold,out var y)) return false;
            var shift=y-x;
            return (b.Location+shift-a.Location).sqrMagnitude<=pair.range*pair.range &&
                CanTurn(a,b.Location+shift) && CanTurn(b,a.Location-shift);
        }

        bool TryPair(SmallTalkPair pair,bool answering)
        {
            var a=SmallRole(answering?pair.second:pair.first);
            var b=SmallRole(answering?pair.first:pair.second);
            if (!AdultWitness(a) || !AdultWitness(b) || a.actor.Member.name==b.actor.Member.name ||
                a.witness.Response.Aware || b.witness.Response.Aware || !FreeToTalk(a) || !FreeToTalk(b) ||
                (a.Location-b.Location).sqrMagnitude>pair.range*pair.range ||
                !CanTurn(a,b.Location) || !CanTurn(b,a.Location) || !InView(a) || !InView(b) ||
                !ClearBetween(a,b) || (!answering && !TimeForReply(a,b,pair))) return false;
            var line=answering?pair.answer:pair.opening;
            if (!Offer(a,line,b.actor.Head)) return false;
            b.actor.LookAt(a.actor.Head,line.Seconds);
            return true;
        }

        void OfferConcern()
        {
            var lead=patients[0];
            if (lead==null || !lead.Hearing || !lead.actor || !lead.actor.Head) return;
            Listener best=null;
            float nearest=4.75f*4.75f;
            foreach (var t in listeners)
            {
                // An assigned helper already has the room's attention. Do not
                // start a fresh call for attention when that task concludes.
                if (t.witness && t.witness.Response!=null && t.witness.Response.Duty!=WitnessDuty.None)
                {
                    smallPace.FinishWitness();
                    return;
                }
                if (!AdultWitness(t) || !t.witness.SawIncident || !t.witness.Response.Attending ||
                    !t.witness.Response.Localized || !FreeToTalk(t)) continue;
                float d=(t.Location-lead.Location).sqrMagnitude;
                if (d>=nearest || !CanTurn(t,lead.Location) || !InView(t) || !ClearBetween(t,lead)) continue;
                best=t;
                nearest=d;
            }
            if (best==null) return;
            // "Here" only makes sense for someone beside the incident. Otherwise
            // the witness addresses the person, not the responder across the room.
            bool here=room.Visit.sound==OnsetCue.CallFromNearby && nearest<=1.9f*1.9f &&
                (eye.position-best.Location).sqrMagnitude>=2.7f*2.7f && CanTurn(best,eye.position);
            if (Offer(best,SmallTalkLines.Concern(here,smallPace.alternate),here?eye:lead.actor.Head))
                smallPace.FinishWitness();
        }

        bool Offer(Listener person,Reply line,Transform partner)
        {
            if (!CanCommunicate || BusyAtArrival || waitForNeutral || ReservedForReply) return false;
            int ticket=unchecked(utterance+1);
            if (!Say(person,line,false) || ticket!=utterance) return false;
            smallSpeaker=person;
            smallTicket=ticket;
            smallSpeech=person.actor.SpeechToken;
            smallCheck=.2f;
            // Say sets the initial gaze to the player. Replace it before pose sampling.
            person.actor.LookAt(partner,line.Seconds);
            return true;
        }

        // Cancel only our own ambient utterance. Do not cancel the microphone,
        // change consent, consume the controls or invalidate a newer response.
        void YieldSmallTalk()
        {
            if (smallTicket==utterance && currentSpeaker==smallSpeaker)
            {
                if (smallSpeaker.actor) smallSpeaker.actor.StopSpeech(smallSpeech);
                utterance=smallTicket=unchecked(utterance+1);
                captionLeft=0;
                voiced=false;
                Caption=Speaker="";
                currentSpeaker=null;
            }
            smallSpeaker=null;
        }
    }
}
