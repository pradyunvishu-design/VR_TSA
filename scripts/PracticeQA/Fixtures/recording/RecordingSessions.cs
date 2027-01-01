using System;
using System.Linq;
using UnityEngine;
using UnityEngine.SceneManagement;
using Dice = UnityEngine.Random;

namespace First180.Practice
{
    static class RecordingSessions
    {
        static int count;
        static void Check(bool ok,string message)
        {
            ++count;
            if (!ok) throw new InvalidOperationException(message);
        }

        static void Exercise(bool unlocked,int cancel,int failed)
        {
            var baseline=new[] {100,100,100,100,unlocked?100:70};
            var best=(int[])baseline.Clone();
            var order=new[]{4,0,2,1,3};
            var old=new Encounter(3,true).Finish(77,true);
            var session=new PracticeSession{best=best,order=order,exportStatus="earlier report",round=3};
            session.results.Add(old);
            var priorResults=session.results;
            var director=session.director;
            int setting=session.options.Read(Choice.Action);
            var run=new RecordingRun();
            Time.timeScale=.8f;
            Check(!session.ReserveRecording(run),"No time distortion");
            Time.timeScale=1;
            VRInteractionManager.Active=true;
            Check(!session.ReserveRecording(run),"No tracking takeover");
            VRInteractionManager.Active=false;
            session.dashboard=true;
            Check(!session.ReserveRecording(run),"Never start in a report");
            session.dashboard=false;
            session.testMode=true;
            Check(!session.ReserveRecording(run),"Never interfere with verification");
            session.testMode=false;
            session.pendingId=2;
            Check(!session.ReserveRecording(run),"Never start within a room");
            session.pendingId=-1;
            session.loadingHub=new LobbyConnections();
            Check(!session.ReserveRecording(run),"No takeover while portals are loading");
            session.loadingHub.Failed=true;
            Check(!session.loading && !session.ReserveRecording(run),"Gallery failure allows training but no rehearsal");
            session.loadingHub.Adding=true;
            Check(session.loading,"Do not overlap an unfinished additive request");
            session.loadingHub.Failed=session.loadingHub.Adding=false;
            session.loadingHub.Ready=true;
            session.soloController=session.landingPreview=false;
            session.readyHands=session.talkHands=session.wristHand=0;
            Dice.state=new Dice.State { index=2049 };
            Check(session.ReserveRecording(run) && session.Presenting && !session.ReserveRecording(run),"Take ownership");
            for(int i=0;i<11;i++)
            {
                Dice.state=new Dice.State { index=i };
                Check(!session.LoadPart(new RecordingRun()),"Reject foreign driver");
                Check(session.LoadPart(run) && session.loading,"One part requested");
                Check(!session.LoadPart(run) && !session.ReturnFromRecording(),"Wait for async load");
                var part=run.Part;
                SceneManager.fail=i==failed;
                try
                {
                    session.EndLoad();
                    Check(!SceneManager.fail,"Failure must throw");
                }
                catch(InvalidOperationException e) when (i==failed && e.Message=="Simulated missing scene")
                {
                    Check(!session.loading,"Failed load releases lock");
                    SceneManager.fail=false;
                    break;
                }
                Check(!session.loading && SceneManager.latest==
                    (part.place<0 ? ScenarioCatalog.Hub : ScenarioCatalog.All[part.place].scene),"Bound scene");
                session.StartTraining(2); session.ResetTraining(); session.Next(); session.BackToHub();
                session.Load("wrong"); session.Export(); session.ToggleMute(); session.Adjust(Choice.Action,1);
                Check(!session.CanCertify && !session.StartCertification() && !session.loading,"No external actions");
                Check(session.options.Read(Choice.Action)==setting && !session.muted,"No settings changes");
                if (i==cancel) break;
                if (part.place>=0)
                {
                    var plan=session.DrawVisit(part.place,IncidentBounds.Standard);
                    Check(ReferenceEquals(plan,run.Plan),"Use reserved draw");
                    var active=new Encounter(part.place,session.certification,plan.CreateDefinition(180));
                    session.RegisterVisit(plan,active);
                    if (part.ExpectsRecord)
                    {
                        active.ChoosePatient(0,1);
                        active.Diagnose(part.place,2);
                        foreach(string item in active.definition.actions) active.Perform(item,6);
                        active.Note("handoff",18,"Submitted",ActionKind.Milestone);
                        var result=active.Finish(18);
                        session.Record(result);
                        Check(run.Recorded,"In-memory receipt");
                        Check(session.results.Count==1 && ReferenceEquals(session.results[0],old),"No replacement");
                    }
                }
                Check(!ReferenceEquals(session.VisibleResults,session.results),"Separate board input");
                if (part.kind==RecordingKind.Results)
                {
                    var board=new ReviewBoard(session.VisibleResults,true,true);
                    board.Compose("Saved locally");
                    Check(session.dashboard && board.totals.assessmentComplete && board.totals.practicePass,
                        "Real assessment result, independent of learner");
                    Check(board.items.Any(a=>a.value=="AUTOMATED REHEARSAL") &&
                        board.items.All(a=>a.command==BoardTap.None) &&
                        !board.items.Any(a=>a.value=="Saved locally"),"Read only and clearly attributed");
                }
            }
            VRInteractionManager.Active=true;
            session.soloController=session.landingPreview=true;
            session.readyHands=session.wristHand=1;
            session.talkHands=2;
            Check(session.ReturnFromRecording() && session.OutOfTake && !session.LoadPart(run),"Return on XR attach");
            session.EndLoad();
            Check(session.Presenting && !session.loading && SceneManager.latest==ScenarioCatalog.Hub,"Input held through replacement");
            VRInteractionManager.Active=false;
            session.RestoreRecordingSession();
            session.RestoreRecordingSession();
            Check(!session.Presenting && !session.testMode && !session.dashboard && !session.certification &&
                session.pendingId==-1 && session.round==3,"Exit and restore");
            Check(ReferenceEquals(session.results,priorResults) && ReferenceEquals(session.VisibleResults,priorResults) &&
                session.results.Count==1 && ReferenceEquals(session.results[0],old),"Learner report retained");
            Check(session.oneHand && session.landingPreview && session.readyHands==1 &&
                session.wristHand==1 && session.talkHands==2,"Never restore stale device state");
            Check(session.CanCertify==unlocked && session.best.SequenceEqual(baseline) &&
                ReferenceEquals(best,session.best) && ReferenceEquals(order,session.order) &&
                ReferenceEquals(director,session.director) && session.exportStatus=="earlier report" &&
                PlayerPrefs.Writes==0 && Dice.state.index==2049,"No rewards or other leaked state");
        }

        static void LostGallery()
        {
            var session=new PracticeSession {loadingHub=new LobbyConnections{Ready=true}};
            var run=new RecordingRun();
            Check(session.ReserveRecording(run) && session.LoadPart(run),"Setup missing return");
            Check(!session.RestoreRecordingSession() && session.Presenting,"Cannot restore in preparation");
            SceneManager.returnNull=true;
            session.EndMissing();
            Check(!session.LastLoadComplete && !session.LoadPart(run),"A null scene never advanced");
            Check(session.ReturnFromRecording() && !session.RestoreRecordingSession(),"Keep lock during replacement");
            session.EndMissing();
            Check(!session.RestoreRecordingSession() && session.Presenting,"Rejected gallery never unlocks");
            session.Record(new Encounter(0,false).Finish(84,true));
            Check(session.results.Count==0 && PlayerPrefs.Writes==0,"Leftover scene received credit");
            SceneManager.returnNull=false;
            SceneManager.fail=true;
            Check(session.ReturnFromRecording(),"First retry");
            try { session.EndLoad(); throw new Exception("Expected missing scene"); }
            catch(InvalidOperationException ex) when (ex.Message=="Simulated missing scene") {}
            SceneManager.fail=false;
            Check(!session.RestoreRecordingSession() && session.ReturnFromRecording(),"Exception still recoverable");
            session.loadingHub=null;
            session.EndLoad();
            Check(!session.RestoreRecordingSession() && session.Presenting,"Missing lobby owner");
            session.loadingHub=new LobbyConnections();
            Check(!session.RestoreRecordingSession() && session.loading,"Additive load is not ready");
            session.loadingHub.Failed=true;
            Check(!session.loading && !session.RestoreRecordingSession() && session.Presenting,
                  "Broken gallery cannot release the rehearsal profile");
            session.loadingHub.Failed=false;
            session.loadingHub.Ready=true;
            Check(session.RestoreRecordingSession() && !session.Presenting && !session.RestoreRecordingSession(),
                "Only a confirmed return can restore normal play, once");
        }

        static void Main()
        {
            RecordingDirector.Scenarios(Check);
            LostGallery();
            foreach(bool unlocked in new[]{false,true})
            {
                Exercise(unlocked,-1,-1);
                for(int index=0;index<11;index++)
                {
                    Exercise(unlocked,index,-1);
                    Exercise(unlocked,-1,index);
                }
            }
            Console.WriteLine($"PASS {count:N0} isolated recording session checks including cancellation and failure at every cut");
            PauseChecks.Run();
            ReturnChecks.Run();
            WingChecks.Run();
        }
    }
}
