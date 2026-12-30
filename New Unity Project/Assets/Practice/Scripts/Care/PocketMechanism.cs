using System;

namespace First180.Practice
{
    // The slider follows the owner's local track. Rotating and breathing under
    // a stationary grip must not send the flap flying open.
    internal sealed class PocketMechanism
    {
        const float Track = .57f;
        internal enum State { Closed, Drawing, Automatic, Folding, Ready, Rewind }
        internal State Phase { get; private set; }
        internal bool Ready => Phase==State.Ready;
        internal int Hand { get; private set; }=-1;
        internal float Open { get; private set; }
        float offset;

        internal bool Access(bool active, bool consent, int patient, bool empty) =>
            active && consent && patient==0 && empty;

        internal bool Assisted(bool permitted)
        {
            if (!permitted || Phase!=State.Closed) return false;
            Phase=State.Automatic;
            return true;
        }

        internal bool Take(int index,bool permitted,float error,float start)
        {
            if (!permitted || index<0 || index>1 || Phase!=State.Closed || !float.IsFinite(error) ||
                error<0 || error>.048f || !float.IsFinite(start)) return false;
            Hand=index;
            offset=start;
            Phase=State.Drawing;
            return true;
        }

        internal bool Draw(int index,bool active,float progress,float separation)
        {
            if (Phase!=State.Drawing || Hand!=index) return false;
            float amount=progress-offset;
            if (!active || !float.IsFinite(amount) || !float.IsFinite(separation) ||
                separation<0 || separation>.087f || amount<-.42f || amount>1.85f)
            {
                Interrupt();
                return true;
            }
            Open=Math.Clamp(amount/.94f,0,1)*Track;
            if (Open>=Track)
            {
                Phase=State.Folding;
                Hand=-1;
            }
            return true;
        }

        internal void Interrupt()
        {
            Hand=-1;
            if (Phase!=State.Ready && Phase!=State.Closed) Phase=State.Rewind;
        }

        internal bool Tick(float dt)
        {
            if (!float.IsFinite(dt) || dt<=0) return false;
            dt=Math.Min(.1f,dt);
            switch(Phase)
            {
                case State.Automatic:
                    Open=Math.Min(Track,Open+dt*1.55f);
                    if (Open>=Track) Phase=State.Folding;
                    break;
                case State.Folding:
                    Open=Math.Min(1f,Open+dt*1.74f);
                    if (Open>=1f)
                    {
                        Phase=State.Ready;
                        return true;
                    }
                    break;
                case State.Rewind:
                    Open=Math.Max(0f,Open-dt*2.1f);
                    if (Open<=0) Phase=State.Closed;
                    break;
            }
            return false;
        }
    }
}
