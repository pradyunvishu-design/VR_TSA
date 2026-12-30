using System;
using UnityEngine;
using static First180.Practice.TakeAction;

namespace First180.Practice
{
    internal interface ITakeView
    {
        // Position the physical desktop viewpoint. Wait if the subject or
        // equipment is not yet reachable. Never apply a clinical outcome here.
        bool Frame(TakeCue cue,TreatmentTarget site,bool first,float delta);
        Ray Aim { get; }
        bool PickUp(string item);
    }

    internal sealed class RecordingResponder : ITakeInput, ITakeObservation
    {
        readonly PracticeRoom room;
        readonly TreatmentManager care;
        readonly ITakeView view;
        TreatmentTarget site;
        internal TakeCue Latest { get; private set; }
        internal int Inputs { get; private set; }

        internal RecordingResponder(PracticeRoom room,TreatmentManager care,ITakeView view)
        {
            this.room=room;
            this.care=care;
            this.view=view;
        }

        public bool ViewRecorded(TakeCue cue) =>
            room && care && room.encounter!=null &&
            (room.encounter.Has(cue.item) || (care.AreasChecked & (CheckArea)cue.key)!=0);

        public bool Apply(TakeCue cue,bool first,float dt)
        {
            if (!room || !care || room.Suspended || !room.EmergencyActive || room.result!=null) return false;
            var visit=room.encounter;
            var talk=room.Talk;
            if (cue.action==Take && first)
            {
                if (cue.item=="preserve" && !visit.RecoveryRequired) return true;
                site=cue.item=="preserve"?null:care.SiteFor(0,cue.item);
                if (!site && cue.item!="preserve") return false;
            }
            // A safety officer may report that a part cannot be retrieved.
            // Respect that decision without inventing a delivery or a score.
            if (cue.item=="preserve" && !visit.RecoveryRequired && !care.held) return true;
            if (!view.Frame(cue,site,first,dt)) return false;
            if (first)
            {
                Latest=cue;
                ++Inputs;
            }
            switch(cue.action)
            {
                case See: return true;
                case Sweep:
                case Observe:
                case ReleaseScan:
                    care.PointControls(view.Aim,null,cue.action!=ReleaseScan,dt,false);
                    return true;
                case Inspect:
                    if (!first) return true;
                    if (!care.HasSurvey || !room.CanObserve(room.patients[0].transform)) return false;
                    room.Inspect(0);
                    return room.CanPrioritize(0);
                case Prioritize:
                    if (first) room.ChoosePatient(0);
                    return visit.SelectedPatient==0;
                case Identify:
                    if (first) room.Diagnose(cue.key);
                    return visit.DiagnosedAs==cue.key;
                case Ask:
                    if (first && !talk.HasConsent(0))
                    {
                        var listener=talk.Patient(0);
                        if (listener==null || !talk.Within(listener,3.2f)) return false;
                        talk.OpenControls(listener);
                        talk.Pick(Array.IndexOf(talk.Choices,VoiceCommand.RequestConsent));
                    }
                    return talk.HasConsent(0);
                case Observed: return visit.Has(cue.item);
                case OpenPhone:
                    if (first) talk.OpenPhone();
                    return talk.ControlsOpen && talk.dial.Open;
                case Key:
                    if (first) talk.Keypad(cue.key);
                    return talk.dial.Open || talk.WaitingForCall || visit.Has("call");
                case Connected: return visit.Has("call") && !talk.ControlsOpen;
                case Unzip:
                    if (!first) return true;
                    return care.PocketOpen || care.PointPocket(view.Aim,true,Camera.main.transform,out _);
                case Take:
                    if (first && !view.PickUp(cue.item)) return false;
                    return care.held && care.held.actionId==cue.item;
                case AtSite: return care.held && care.held.actionId==cue.item;
                case ContactFrame: return cue.gesture.Sample(care,site,view.Aim.origin,dt);
                case Correction: return care.DeviceState=="Covered" && !visit.Has(cue.item) && visit.Mistakes>0;
                case PutBack:
                    if (!visit.Has(cue.item) || care.InspectionDue)
                        throw new InvalidOperationException("The rehearsal did not complete the "+cue.item+" procedure.");
                    if (first) { care.Release(); site=null; }
                    return !care.held;
                case Reassess: return room.Primary.stabilized;
                case Handover:
                    if (!visit.ReadyForHandoff) return false;
                    if (first) room.RequestHandoff();
                    return true;
                default: throw new InvalidOperationException("Unknown rehearsal input.");
            }
        }
    }
}
