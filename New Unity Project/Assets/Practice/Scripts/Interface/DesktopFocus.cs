namespace First180.Practice
{
    // A menu owns every new world control, even on the frame it closes. The only
    // exception is the uninterrupted use key on an existing time-critical contact.
    internal struct DesktopFocus
    {
        public bool Blocking { get; private set; }
        public bool Carry { get; private set; }
        bool previouslyUsing;

        public void Interrupt()
        {
            Blocking=true;
            Carry=previouslyUsing=false;
        }

        public bool AllowsWorld(bool overlay,bool use,bool otherControls,bool continuingContact=false)
        {
            if (overlay && !Blocking)
            {
                Carry=previouslyUsing;
                Blocking=true;
            }
            if (Blocking)
            {
                Carry&=use;
                if (overlay || otherControls || use && !(Carry && continuingContact)) return false;
                // Restore the existing hold once the dialog buttons are neutral. This
                // allows a deliberate handoff without letting go of pressure first.
                Blocking=Carry=false;
            }
            previouslyUsing=use;
            return true;
        }
    }
}
