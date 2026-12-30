using System;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using First180.Practice;

// Simulated QA decisions only. Does not read or write Unity saves.
static class ExerciseBoard
{
    static int Main(string[] args)
    {
        var layouts = new Dictionary<string, object>();
        foreach (string run in new [] { "handover", "mistake", "timeout", "partial" })
        {
            var input = new List<CaseResult>();
            foreach (int id in new[]{2,0,4,3,1})
            {
                if (run=="partial" && input.Count==2) break;
                var act = new Encounter(id,true);
                act.Note("condition:Struggling",0,"First visible change",ActionKind.Condition);
                act.Note("inspect:0",2,"Observed patient C");
                act.Note("inspect:1",3,"Observed patient A");
                act.Note("communication",4,"A bystander · Accepted the call request",ActionKind.Communication);
                if (run=="mistake" && id==2)
                {
                    act.ChoosePatient(1,5);
                    act.Diagnose(1,6);
                    act.Perform("pressure",7);
                    act.Note("condition:Declining",8,"The worker looks paler and more unsteady.",ActionKind.Condition);
                }
                if (run!="timeout")
                {
                    act.ChoosePatient(0,10);
                    act.Diagnose(id,13);
                    float time=15+2*id;
                    foreach (var action in act.definition.actions)
                    {
                        act.Perform(action,time);
                        time+=4;
                    }
                }
                bool expired=run=="timeout";
                var result = act.Finish(expired ? act.definition.timeLimit : 46+2*id,expired);
                result.patientWorsened=run=="mistake" && id==2;
                result.patientLetter="C";
                input.Add(result);
            }
            var board=new ReviewBoard(input,true);
            void Snapshot(string suffix)
            {
                board.Compose("Report saved on this device.");
                layouts.Add(run+"-"+suffix,board.items.ToArray());
            }
            Snapshot("summary");
            board.Navigate(BoardTap.ScoreGuide);
            Snapshot("score");
            for(int i=0;i<input.Count;++i)
            {
                board.Navigate(BoardTap.Case,i+1);
                Snapshot("case"+(i+1));
                board.Navigate(BoardTap.Log);
                for(int f=0;f<3;++f)
                {
                    if (f>0 && !board.Navigate(BoardTap.Filter,f)) continue;
                    do Snapshot("case"+(i+1)+"-log"+f+"-"+board.Sheet);
                    while(board.Navigate(BoardTap.Turn,board.Sheet+1));
                }
            }
        }
        File.WriteAllText(args[0],JsonSerializer.Serialize(layouts,new JsonSerializerOptions {
            IncludeFields=true, Converters={ new System.Text.Json.Serialization.JsonStringEnumConverter() }
        }));
        return 0;
    }
}
