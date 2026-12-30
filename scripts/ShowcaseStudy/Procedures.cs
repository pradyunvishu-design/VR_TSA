// Timing samples for a scripted assisted-input rehearsal only. All targets are
// assumed available and aimed correctly except for the explicit training slip.
using System;
using System.Numerics;
using First180.Practice;
using Part = First180.Practice.RecoveryPractice.Handle;
using Pen = First180.Practice.InjectorPractice;

internal static partial class VisitStudy
{
    enum Slip { None, Cap, Site }

    sealed class Trial
    {
        readonly VisitPlan visit;
        readonly int id, hz;
        readonly Slip slip;
        readonly float dt;
        float elapsed;
        readonly Encounter run;
        readonly PatientCourse patient;
        readonly VisualCheck check = new VisualCheck();

        internal Trial(VisitPlan plan, int rate, Slip error=Slip.None)
        {
            visit=plan;
            id=plan.scenario;
            hz=rate;
            slip=error;
            dt=1f/hz;
            run=new Encounter(id,plan.certification,plan.CreateDefinition(Seconds[id]));
            patient=new PatientCourse(plan);
            patient.Begin();
        }

        void Frames(float seconds, Action sample=null)
        {
            int frames=(int)Math.Ceiling(seconds*hz-1e-5);
            for (int i=0; i<frames; i++)
            {
                elapsed+=dt;
                patient.Advance(dt);
                sample?.Invoke();
            }
            Need(!patient.Escalated, $"Escalation during rehearsal in room {id}");
        }

        void Record(string act)
        {
            Need(run.Perform(act,elapsed), $"Room {id} rejected {act} at {elapsed:F2} s, expected {run.NextAction}");
            patient.Apply(act);
        }

        void Started() => run.Note("intervention-start",elapsed,"Controller sample",ActionKind.Milestone);

        void Survey(bool review)
        {
            if (!review)
            {
                Frames(.37f,()=>check.Sweep(new Vector3(-.5f,0f,1f),dt,true));
                Frames(.37f,()=>check.Sweep(new Vector3(.5f,0f,1f),dt,true));
                Need(check.Surveyed, "Scene survey");
                check.Release();
            }
            bool dressing=review && run.Has("pressure");
            int count=0;
            foreach (var target in new[]{CheckArea.Face,CheckArea.Chest,CheckArea.Dressing})
            {
                if (target==CheckArea.Dressing && !dressing) continue;
                Frames(.41f,()=>
                {
                    var signal=check.Observe(0,target,elapsed,dt,review,true,dressing,true);
                    if (signal==SurveyEvent.Assessed) count++;
                });
                check.Release();
                Frames(.17f);
            }
            Need(count==1, "Expected one complete assessment");
            Record(review ? "monitor" : "safety");
        }

        void Phone()
        {
            var phone=new PracticeDial();
            Need(phone.Start(true,false), "Phone open");
            foreach (int digit in new[]{9,1,1})
            {
                Frames(.22f);
                Need(phone.Key(digit), "Local keypad");
            }
            Frames(.23f);
            Need(phone.Dial(), "Simulated dial");
            Frames(.32f);
            Need(phone.Confirm(true,false), "Location confirmation");
            var pending=new CallConfirmation();
            Need(pending.Start(false,visit.seed+3), "Call confirmation");
            for (int i=0; i<3*hz && pending.Pending; ++i)
                Frames(dt,()=>pending.Step(dt,true,false,false));
            Need(pending.Connected, "Connection");
            Record("call");
        }

        void Correction(Pen pen, Pen.Signal expected)
        {
            int wrong=0;
            Frames(.34f,()=>
            {
                var signal=pen.Sample(true,true,expected==Pen.Signal.Capped,1,false,dt);
                if (signal!=expected) return;
                wrong++;
                run.PlacementError("epinephrine",elapsed,"Scripted rehearsal");
            });
            Need(wrong==1 && !pen.Used && !run.Has("epinephrine"), "Correction without activation");
            Frames(1.4f,()=>pen.Sample(false,false,false,1,true,dt));
        }

        void Trainer()
        {
            var pouch=new PocketMechanism();
            var pen=new Pen();
            Frames(.68f);
            Need(pouch.Assisted(true), "Open personal pouch");
            Frames(.78f,()=>pouch.Tick(dt));
            Need(pouch.Ready, "Pouch ready");
            Frames(.74f);
            if (slip==Slip.Cap) Correction(pen,Pen.Signal.Capped);
            Need(pen.TakeCap(0,true)==Pen.Signal.GripCap, "Grip blue top");
            Frames(.45f,()=>pen.Pull(0,0,true,dt));
            Need(pen.State==Pen.Phase.Ready, "Cap removed");
            Frames(.3f,()=>pen.Sample(false,false,false,1,true,dt));
            if (slip==Slip.Site) Correction(pen,Pen.Signal.WrongSite);
            Frames(.45f);
            Frames(3.13f,()=>
            {
                var signal=pen.Sample(true,true,true,1,false,dt);
                if (signal==Pen.Signal.Activated) Started();
                if (signal==Pen.Signal.Lift) Record("epinephrine");
            });
            Need(pen.Sample(false,true,true,1,true,dt)==Pen.Signal.CheckGuard, "Lift straight");
            Frames(.69f);
            Need(pen.Check()==Pen.Signal.Released, "Guard check");
        }

        void Airway(bool abdomen)
        {
            var drill=new AirwayPractice();
            int count=abdomen ? visit.thrusts : visit.backBlows;
            Need(count>0, "Airway branch");
            Frames(abdomen ? 1.32f : 1.43f); // Pointer and stance change.
            Frames(.74f);                    // Brace and allow the animated pose to settle.
            for (int press=0; press<count; press++)
            {
                Frames(.30f,()=>
                {
                    var hit=drill.Step(abdomen,true,true,true,true,true,true,0,0,0,dt);
                    if (hit!=AirwayPractice.Result.Contact) return;
                    if (drill.Count==1 && !abdomen) Started();
                    if (drill.Count==count) Record(abdomen ? "thrusts" : "backblows");
                });
                Frames(.25f,()=>drill.Step(abdomen,true,false,true,true,true,true,0,0,0,dt));
                Need(drill.Count==press+1 && drill.Released, "Separate motions");
            }
        }

        void Pressure()
        {
            Frames(1.5f);
            var pad=new PressurePractice();
            Frames(.72f,()=>
            {
                if (pad.Sample(true,true,true,false,dt)!=PressurePractice.Signal.Started) return;
                Started();
                patient.DirectContact(true);
            });
            Frames(.45f,()=>pad.Sample(true,true,true,true,dt));
            Need(pad.Phase==PressurePractice.State.Supported, "Pressure transfer");
            Record("pressure");
        }

        void Band()
        {
            var band=new BandPractice();
            Frames(2f);
            void Press(float time, bool primary, bool secondary)
            {
                Frames(time,()=>
                {
                    var r=band.Input(true,primary,secondary,true,true,true,true,true,0,0,dt,elapsed,visit.story);
                    if (r==BandPractice.Signal.Enough) patient.SetFlowStopped();
                    if (r==BandPractice.Signal.Clipped)
                    {
                        patient.SecureWindlass();
                        run.Note("band_locked",elapsed,"",ActionKind.Milestone);
                    }
                    if (r==BandPractice.Signal.Timed) Record("tourniquet");
                });
                Frames(.18f,()=>band.Input(true,false,false,true,true,true,true,true,0,0,dt,elapsed,visit.story));
            }
            Press(.35f,true,false);
            Press(.5f,false,true);
            Press(2.15f,true,false);
            Press(.33f,false,true);
            Press(.27f,true,false);
            Need(band.Phase==BandPractice.Step.Complete, "Band completion");
        }

        void Parcel()
        {
            var drill=new RecoveryPractice();
            Frames(1.5f);
            foreach (var part in new[]{Part.Cloth,Part.Seal,Part.Lid,Part.Parcel,Part.Bay,Part.Coolant,Part.Lid})
            {
                Frames(.86f,()=>drill.Sample(part,true,true,0,0,0,false,dt));
                Frames(.15f,()=>drill.Sample(Part.None,false,true,0,0,0,false,dt));
            }
            Need(drill.Complete, "Recovery case");
            Record("preserve");
        }

        void Cold()
        {
            var drill=new TrailPractice();
            Frames(1.5f);
            void Touch(bool drape, bool press, bool secondary, float seconds)
            {
                Frames(seconds,()=>drill.Touch(drape,true,press,secondary,true,true,true,0,dt));
                Frames(.21f,()=>drill.Touch(drape,true,false,false,true,true,true,0,dt));
            }
            Touch(true,false,true,.5f);
            Touch(true,true,false,.51f);
            Need(drill.HasDrape, "Drape");
            Record("shelter");
            Frames(1.5f);
            drill.Stop(false); // Voluntary release calls EndLayer(false).
            Touch(false,true,false,.42f);
            Touch(false,true,false,.42f);
            Need(drill.Step==TrailPractice.Stage.Covered, "Separate and cover");
            Record("protect");
        }

        internal CaseResult Run()
        {
            Frames(2.3f);
            Need(run.ChoosePatient(0,elapsed), "Prioritize");
            Frames(.65f);
            Need(run.Diagnose(id,elapsed), "Identify");
            Frames(.72f);
            var reply=Exchange.Patient(VoiceCommand.RequestConsent,id,patient.Stage,patient.CanSpeak);
            Need(reply.key=="yes_help" || reply.gesture==ReplyGesture.Nod, "Consent");
            Survey(false);
            Phone();
            switch (id)
            {
                case 0:
                    Trainer();
                    break;
                case 1:
                    Airway(false);
                    if (visit.thrusts>0) Airway(true);
                    break;
                case 2:
                case 3:
                    Pressure();
                    if (!visit.earlyResolution) Band();
                    if (visit.recoveryAvailable) Parcel();
                    break;
                case 4:
                    Cold();
                    break;
            }
            for (int i=0; i<3*hz && !patient.Stable; i++) Frames(dt);
            Need(patient.Stable, "Reassessment before stabilization");
            Survey(true);
            Need(run.ReadyForHandoff, "Outstanding care");
            if (visit.certification)
            {
                ConfirmPress hand=new ConfirmPress();
                Frames(.4f);
                Need(!hand.Confirm(elapsed), "Single handoff press");
                Frames(.54f);
                Need(hand.Confirm(elapsed), "Confirm handoff");
            }
            run.Note("handoff",elapsed,"Scripted QA",ActionKind.Milestone);
            var result=run.Finish(elapsed);
            Need(result.completed && result.mistakes==(slip==Slip.None ? 0 : 1) &&
                result.missingSteps.Length==0, "Unexpected rehearsal outcome");
            if (!visit.certification)
                Need((result.score==100)==(slip==Slip.None), "Training error must prevent mastery");
            return result;
        }
    }
}
