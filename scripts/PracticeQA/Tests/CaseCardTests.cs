using First180.Practice;

static partial class PulseTests
{
    static void CaseCards()
    {
        foreach(bool xr in new[]{true,false})
        foreach(bool busy in new[]{true,false})
        foreach(bool gallery in new[]{true,false})
        foreach(bool hall in new[]{true,false})
        foreach(bool pause in new[]{true,false})
        foreach(bool done in new[]{true,false})
        foreach(bool dashboard in new[]{true,false})
        foreach(bool incident in new[]{true,false})
        foreach(bool triage in new[]{true,false})
        foreach(bool identify in new[]{true,false})
        {
            PanelFlow panel=default;
            bool Draw()=>panel.Show(xr,pause,dashboard,done,hall,gallery,incident,triage,identify,busy);
            bool personal=pause || done || dashboard;
            bool open=xr && (personal || !busy && !(hall && gallery));
            Check(Draw()==open && panel.Personal==personal,"Incorrect visibility");
            Check(!pause || panel.Current==PanelMode.Paused,"Settings underneath result");
            bool foldable=!hall && !personal;
            panel.Fold();
            Check(panel.Folded==foldable && Draw()==(open && !foldable),"Fold ignored");
            Check(panel.Show(true,true,false,false,hall,false,false,false,false,true),"Cannot pause over phone");
            Check(Draw()==(open && !foldable),"Paused state lost previous fold");
            panel.Recall();
            Check(Draw()==open,"Recall changed stage");
        }
        PanelFlow card=default;
        bool Task(bool active,bool searching,bool diagnosis) =>
            card.Show(true,false,false,false,false,false,active,searching,diagnosis,false);
        Check(Task(false,true,false) && card.Current==PanelMode.Arrive,"Arrival");
        card.Fold();
        Check(Task(true,true,false) && card.Current==PanelMode.Triage,"Inspect");
        card.Fold();
        Check(Task(true,false,true) && card.Current==PanelMode.Decide,"Identify");
        card.Fold();
        Check(Task(true,false,false) && card.Current==PanelMode.Care,"Care");
        Check(!card.CareDetails && !card.Findings,"Start care with the compact surface");
        card.ToggleFindings();
        Check(!card.Findings,"A compact card cannot secretly switch to the record");
        card.ToggleDetails();
        card.ToggleFindings();
        Check(card.CareDetails && card.Findings,"Inspect the care record on demand");
        Check(!card.Show(true,false,false,false,false,false,true,false,false,true),"Call replaces the care card");
        Check(Task(true,false,false) && card.Findings,"Call preserves the open record");
        Check(card.Show(true,true,false,false,false,false,true,false,false,false),"Pause while reading");
        card.ToggleDetails();
        Check(Task(true,false,false) && card.CareDetails && card.Findings,"Pause preserves the record");
        card.Fold();
        card.ToggleDetails();
        card.Recall();
        Check(card.Findings && card.CareDetails,"Recall restores the same card");
        card.ToggleDetails();
        Check(!card.CareDetails && !card.Findings,"Return to the active task");
        card.ToggleDetails();
        card.ToggleFindings();
        Check(Task(true,true,false) && Task(true,false,false) && !card.CareDetails && !card.Findings,
            "Changing patient clears the previous record and restores compact care");
        foreach(int rate in new[]{15,24,60,72,90,120,144})
        {
            ConfirmPress latch=default;
            Check(!latch.Confirm(0) && !latch.Confirm(0),"Two hands at once");
            for(int i=1;i<.32f*rate;++i) Check(!latch.Confirm((float)i/rate),"Accidental rapid handoff");
            Check(latch.Confirm(.5f) && !latch.Ready(.5f),"Deliberate handoff");
            Check(!latch.Confirm(2) && !latch.Confirm(7.1f),"Old decision retained");
            latch.Cancel();
            Check(!latch.Confirm(8) && !latch.Confirm(float.NaN) && !latch.Confirm(9),"Interrupted handoff");
        }
    }
}
