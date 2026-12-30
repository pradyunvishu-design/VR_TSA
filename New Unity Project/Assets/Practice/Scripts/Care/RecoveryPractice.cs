using System;

namespace First180.Practice
{
    /// <summary>
    /// Kit for a safely recovered, covered parcel. Only active after bleeding control.
    /// The lid can open before or after wrapping. The outer coolant never shares the dry bay.
    /// All times damp interaction noise. No tissue or thermal behavior is simulated.
    /// </summary>
    internal sealed class RecoveryPractice
    {
        internal enum Handle { None, Lid, Cloth, Seal, Parcel, Bay, Coolant }
        internal enum Signal { None, HeldLid, Opened, Closed, Wrapped, Sealed, Cooling, Lifted,
            Packed, Return, NeedCloth, NeedSeal, NeedOpen, Finished }

        internal bool Wrapped { get; private set; }
        internal bool Sealed { get; private set; }
        internal bool Cooling { get; private set; }
        internal bool Packed { get; private set; }
        internal bool Complete { get; private set; }
        internal bool HoldingLid => moving;
        internal float Lid { get; private set; }
        internal bool Carrying { get; private set; }
        internal float Travel { get; private set; }
        internal float Progress { get; private set; }
        internal bool Open => Lid >= .999f;
        bool release, moving, closing, entering, across;
        float contact, start, clock;
        Handle touching;

        internal void Stop(bool wait)
        {
            if (moving) Lid = closing ? 1 : 0;
            moving = entering = across = Carrying = false;
            ResetContact();
            Travel = Packed ? 1 : 0;
            release = wait;
        }

        void ResetContact()
        {
            contact = clock = Progress = 0;
            touching = Handle.None;
        }

        internal Signal Sample(Handle at, bool trigger, bool assisted, float angle, float rise,
            float slide, bool aboveBay, float dt)
        {
            if (Complete || !float.IsFinite(dt) || dt <= 0f) return Signal.None;
            dt = Math.Min(.1f,dt);
            if (moving)
            {
                if (!trigger || !assisted && !float.IsFinite(angle))
                {
                    Lid = closing ? 1 : 0;
                    Stop(trigger);
                    return Signal.Return;
                }
                clock += dt;
                float amount = assisted ? clock/.46f : (angle-start) * (closing ? -1f : 1f) / 76f;
                Progress = Math.Clamp(amount,0f,1f);
                Lid = closing ? 1-Progress : Progress;
                if (Progress < .999f || clock < .06f) return Signal.None;
                moving = false;
                Lid = closing ? 0 : 1;
                Complete = closing && Packed && Cooling;
                return Release(Complete ? Signal.Finished : closing ? Signal.Closed : Signal.Opened);
            }
            if (Carrying) return Carry(at,trigger,assisted,rise,slide,aboveBay,dt);
            if (!trigger)
            {
                release=false;
                ResetContact();
                return Signal.None;
            }
            if (release) return Signal.None;
            if (at != touching) { ResetContact(); touching=at; }
            if (at == Handle.None) return Signal.None;
            contact += dt;
            Progress = Math.Min(1,contact / (at==Handle.Lid ? .05f : at==Handle.Parcel ? .14f : .24f));
            if (Progress<1) return Signal.None;
            switch (at)
            {
                case Handle.Lid:
                    if (!assisted && !float.IsFinite(angle)) return Release(Signal.Return);
                    start=angle;
                    closing=Open;
                    moving=true;
                    ResetContact();
                    return Signal.HeldLid;
                case Handle.Cloth when !Wrapped:
                    Wrapped=true;
                    return Release(Signal.Wrapped);
                case Handle.Seal when !Sealed:
                    if (!Wrapped) return Release(Signal.NeedCloth);
                    Sealed=true;
                    return Release(Signal.Sealed);
                case Handle.Coolant when !Cooling:
                    if (!Open) return Release(Signal.NeedOpen);
                    Cooling=true;
                    return Release(Signal.Cooling);
                case Handle.Parcel when !Packed:
                    if (!Wrapped) return Release(Signal.NeedCloth);
                    if (!Sealed) return Release(Signal.NeedSeal);
                    if (!Open) return Release(Signal.NeedOpen);
                    Carrying=true;
                    release=assisted;
                    ResetContact();
                    return Signal.Lifted;
            }
            return Release(Signal.None);
        }

        Signal Carry(Handle at, bool trigger, bool assist, float rise, float slide, bool above, float dt)
        {
            if (!entering)
            {
                if (assist)
                {
                    Travel=Math.Min(.2f,Travel+dt);
                    if (!trigger)
                    {
                        release = false;
                        ResetContact();
                        return Signal.None;
                    }
                    if (release) return Signal.None;
                    if (at!=Handle.Bay)
                    {
                        contact=0;
                        return Signal.None;
                    }
                    if ((contact+=dt)<.13f) return Signal.None;
                    entering=true;
                }
                else
                {
                    if (!float.IsFinite(rise) || !float.IsFinite(slide) || rise>.45f || rise<-.19f ||
                        slide<-.2f || slide>.67f) return Release(Signal.Return);
                    if (rise>=.090f) across=true;
                    Travel=across ? .2f + .6f*Math.Clamp(slide/.365f,0f,1f) :
                        .2f*Math.Clamp(rise/.090f,0f,1f);
                    if (trigger) return Signal.None;
                    if (!across || !above || slide<.245f) return Release(Signal.Return,false);
                    entering=true;
                }
            }
            Travel = Math.Min(1,Travel+dt*1.34f);
            if (Travel<1) return Signal.None;
            Packed=true;
            return Release(Signal.Packed,trigger);
        }

        Signal Release(Signal answer, bool wait=true)
        {
            Stop(wait);
            return answer;
        }
    }
}
