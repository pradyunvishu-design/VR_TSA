using System;
using UnityEngine;

namespace First180.Practice
{
    static class PauseChecks
    {
        static int checks;
        static void Need(bool ok,string message)
        {
            ++checks;
            if(!ok) throw new Exception(message);
        }
        internal static void Run()
        {
            var door=new PracticePortal { returnToHub=true };
            foreach(bool xr in new[]{false,true})
            foreach(bool finished in new[]{false,true})
            foreach(int round in new[]{0,1,2,3,4})
            {
                VRInteractionManager.Active=xr;
                Time.unscaledTime=2;
                var s=new PracticeSession { certification=true,round=round,testMode=true,pendingId=round };
                s.Activate();
                var room=new PracticeRoom { session=s, scenarioId=round };
                MonoBehaviour.active=room;
                for(int i=0;i<round;++i) s.results.Add(new CaseResult{scenario=i});
                if (finished)
                {
                    room.result=new CaseResult{scenario=round};
                    s.results.Add(room.result);
                }
                door.Use();
                Need(!s.loading && s.certification && room.Paused==!finished,"One click did not end case");
                if (finished)
                {
                    room.TogglePause();
                    room.PressPauseAction();
                }
                Need(room.AskingForConfirmation && room.PauseAction=="Confirm leave","Confirmation offered");
                room.PressPauseAction();
                Need(!s.loading,"Simultaneous input");
                Time.unscaledTime+=1;
                door.Use();
                Need(!s.loading,"Walking through twice cannot accept a dialog");
                room.TogglePause();
                Need(!room.AskingForConfirmation && !s.loading && s.results.Count==round+(finished?1:0),
                    "Resume retained all rounds");
                room.TogglePause();
                room.PressPauseAction();
                Time.unscaledTime+=7;
                Need(!room.AskingForConfirmation,"Old confirmation reset");
                room.PressPauseAction();
                Time.unscaledTime+=.25f;
                room.PressPauseAction();
                Need(s.certification && !s.loading,"Bounce protected");
                Time.unscaledTime+=.52f;
                room.PressPauseAction();
                Need(!s.certification && s.loading && !room.Paused,"Deliberate acceptance");
                s.EndLoad();

                s.dashboard=false;
                room.result=null;
                door.Use();
                Need(s.loading && !room.Paused,"Direct training exit");
                s.EndLoad();

                room.scenarioId=-1;
                s.best[0]=90;
                room.TogglePause();
                room.PressPauseAction();
                Need(s.best[0]==90 && room.AskingForConfirmation && room.PauseAction=="Confirm reset","Hub first press");
                room.CancelPauseDecision();
                Time.unscaledTime+=1;
                room.PressPauseAction();
                Need(s.best[0]==90 && s.results.Count>=(finished?1:0),"Changing a preference cancels reset");
                Time.unscaledTime+=1;
                room.PressPauseAction();
                Need(s.best[0]==0 && PlayerPrefs.Writes==0 && room.Paused && !room.AskingForConfirmation,"Deliberate hub reset");
            }
            Console.WriteLine($"PASS {checks} portal, pause, certification progress and reset checks");
        }
    }
}
