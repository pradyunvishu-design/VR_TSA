namespace First180.Practice
{
    internal enum PanelMode { None, Hub, Arrive, Triage, Decide, Care, Paused, Recorded, Review }

    // Keep the player's chosen open/closed state across a trip to settings,
    // a phone call, a teleport or a tracking interruption. A new task opens
    // its own card. An explicit recall is always allowed.
    internal struct PanelFlow
    {
        internal PanelMode Current { get; private set; }
        internal bool Personal => Current is PanelMode.Paused or PanelMode.Recorded or PanelMode.Review;
        internal bool Folded { get; private set; }
        internal bool CareDetails { get; private set; }
        internal bool Findings { get; private set; }
        PanelMode work;
        internal bool Show(bool xr,bool paused,bool dashboard,bool recorded,bool hub,bool gallery,
            bool incident,bool searching,bool diagnosis,bool occupied)
        {
            PanelMode mode=paused ? PanelMode.Paused : dashboard ? PanelMode.Review : recorded ?
                PanelMode.Recorded : hub ? PanelMode.Hub : !incident ? PanelMode.Arrive :
                searching ? PanelMode.Triage : diagnosis ? PanelMode.Decide : PanelMode.Care;
            Current=mode;
            if (!Personal && work!=mode)
            {
                work=mode;
                Folded=false;
                CareDetails=Findings=false;
            }
            return xr && (Personal || !occupied && !(hub && gallery) && !Folded);
        }
        internal void Fold()
        {
            if (Current is PanelMode.Arrive or PanelMode.Triage or PanelMode.Decide or PanelMode.Care) Folded=true;
        }
        internal void Recall()=>Folded=false;
        internal void ToggleDetails()
        {
            if (Current!=PanelMode.Care || Folded) return;
            CareDetails=!CareDetails;
            Findings=false;
        }
        internal void ToggleFindings()
        {
            if (Current==PanelMode.Care && CareDetails && !Folded) Findings=!Findings;
        }
    }

    // The case handoff and the pause screen each own a separate instance.
    // Two simultaneous triggers must never end a case or erase progress.
    internal struct ConfirmPress
    {
        float armed;
        bool waiting;
        internal bool Ready(float clock)=>waiting && clock>=armed && clock-armed<=5f;
        internal void Cancel()=>waiting=false;
        internal bool Confirm(float clock,float minimumGap=.33f)
        {
            if (!float.IsFinite(clock)) { Cancel(); return false; }
            if (!Ready(clock))
            {
                waiting=true;
                armed=clock;
                return false;
            }
            if (clock-armed<minimumGap) return false;
            Cancel();
            return true;
        }
    }
}
