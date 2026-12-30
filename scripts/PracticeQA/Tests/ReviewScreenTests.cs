using System;
using System.Collections.Generic;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void ReviewScreen()
    {
        for (int mask=0;mask<16;mask++)
        {
            var sample=new CaseResult{escalated=(mask&1)!=0,timedOut=(mask&2)!=0,
                completed=(mask&4)!=0,patientStabilized=(mask&8)!=0};
            string message=ReviewTotals.Receipt(sample);
            Check(message==(sample.escalated ? "Patient condition escalated" :
                sample.timedOut ? "Time limit reached" : mask==12 ? "Handoff recorded" : "Case submitted"),
                "Accurate end condition, including a simultaneous timeout");
        }
        for(int r=0;r<5;r++)
        {
            var text=ReviewTotals.NextStep(r);
            Check(text.Contains("All five")== (r==4) && text.Contains("after the fifth")== (r<4),
                "Only the last round invites final review");
        }
        var partial=ReviewTotals.Read(new[] {new Encounter(0,true).Finish(60,true)},true);
        Check(partial.Title(true)=="Incomplete" && partial.Title(false)=="Training review",
            "A single recorded case cannot be presented as a final verdict");
        foreach (int style in new [] {0, 1, 2, 3})
        {
            var data = new List<CaseResult>();
            foreach (var d in ScenarioCatalog.All.Reverse())
            {
                var attempt = new Encounter(d.id, true);
                if (style == 0) break;
                if (style == 3)
                {
                    for (int n=0; n<127; ++n)
                        attempt.Note("sequence"+n, n*.1f, "Observation " + n, ActionKind.Observation);
                    attempt.ChoosePatient(1, 13);
                    attempt.Diagnose(1, 14);
                    attempt.Perform("epinephrine", 15);
                }
                if (style >= 2)
                {
                    attempt.ChoosePatient(0, 20);
                    attempt.Diagnose(d.id, 21);
                    foreach (var id in d.actions) attempt.Perform(id, 24);
                }
                data.Add(attempt.Finish(30, style == 1));
            }
            var view = new ReviewBoard(data, true);
            List<BoardItem> Draw()
            {
                view.Compose("Saved locally");
                var controls = view.items;
                Check(controls.All(a=>a.x>=0 && a.y>=0 && a.w>0 && a.h>0 && a.x+a.w<=ReviewBoard.Width &&
                    a.y+a.h<=ReviewBoard.Height), "board stays in housing");
                Check(controls.Count(a=>a.face==BoardFace.Brand) == 1 &&
                    controls.Count(a=>a.command==BoardTap.Exit) == 1 && controls.Count(a=>a.command==BoardTap.Save) == 1,
                    "brand, exit and export retained");
                var front=controls.Where(a=>a.face!=BoardFace.Block).ToArray();
                for (int i=0; i<front.Length; ++i)
                {
                    var a=front[i];
                    if (a.face==BoardFace.Action)
                        Check(a.w>=240 && a.h>=76 && a.command!=BoardTap.None, "VR button hit area " + a.name);
                    else if (a.face!=BoardFace.Brand) Check(a.size>=28, "requested size " + a.name);
                    for (int j=i+1; j<front.Length; ++j)
                    {
                        var b=front[j];
                        Check(a.x+a.w<=b.x || a.y+a.h<=b.y || b.x+b.w<=a.x || b.y+b.h<=a.y,
                            "overlapping text or controls " + a.name + " and " + b.name);
                    }
                }
                return controls;
            }
            bool Press(string target)
            {
                var button=view.items.SingleOrDefault(i=>i.name==target && i.command!=BoardTap.None);
                return button!=null && view.Navigate(button.command,button.index);
            }
            string expected=style==0?"Incomplete":style==2?"CERTIFIED":"NOT CERTIFIED";
            Check(Draw().Single(a=>a.name=="Assessment result").value==expected, "the result follows live rules");
            Check(!view.Navigate(BoardTap.Case, -1) && !view.Navigate(BoardTap.Case, 6) &&
                !view.Navigate(BoardTap.Filter, 1) && !view.Navigate(BoardTap.Turn, 1), "invalid navigation");
            Check(Press("How scoring works") && view.InGuide, "open scoring");
            Draw();
            Check(Press("Back to summary"), "close scoring");
            if (style==0) continue;
            Draw();
            Check(Press("Review first case"), "open first");
            for (int i=0; i<data.Count; ++i)
            {
                var r=data[i];
                Check(view.CurrentCase==i+1 && Draw().Single(a=>a.name=="Page title").value==ScenarioCatalog.All[r.scenario].title,
                    "respect visit order");
                Check(view.items.Single(a=>a.name=="First response value").value==CaseMetrics.Time(r.firstActionSeconds) &&
                    view.items.Single(a=>a.name=="Treatment quality value").value==r.quality+"%", "case measures");
                Check(Press("Incident timeline") && view.InLog && view.Filter==0, "open timeline");
                var journal=new IncidentReview(r);
                foreach (int n in new[] {0, 1, 2})
                {
                    Draw();
                    if (n==1 && journal.corrections.Count==0)
                    {
                        Check(!Press("Corrections") && !view.Navigate(BoardTap.Filter,1), "no empty corrections page");
                        continue;
                    }
                    if (n!=0) Check(Press(n==1?"Corrections":"Full log") && view.Sheet==0 && view.Filter==n,
                        "jump to first page of filter");
                    var list=journal.Lines(n);
                    int read=0;
                    do
                    {
                        foreach (var row in Draw().Where(k=>k.name.StartsWith("Entry ")))
                            Check(list[read++].label==row.value, "journal order");
                    } while (Press("Later events"));
                    Check(read==list.Count && view.Sheet==IncidentReview.Pages(read)-1,
                        "every recorded event available");
                    while (Press("Earlier events")) Draw();
                    Check(view.Sheet==0, "back to beginning");
                }
                Check(Press("Case details") && view.CurrentCase==i+1 && !view.InLog, "return from event sequence");
                Draw();
                Check(Press(i==data.Count-1?"Back to summary":"Review next case"), "case pagination");
            }
            Draw();
            Check(Press("Review case 5") && view.CurrentCase==5, "direct last case");
        }
    }
}
