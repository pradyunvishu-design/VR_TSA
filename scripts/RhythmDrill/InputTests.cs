// Only the engine boundary is faked. Input state transitions below run the actual
// drill update, XR sampling, frame ownership, focus and keyboard methods.
using System;

namespace First180.Practice
{
    enum KeyCode { Return, Space, Escape }
    static class PracticeInput
    {
        internal static KeyCode? key;
        internal static bool pressed, mouse;
        internal static bool Held(KeyCode k) => key==k;
        internal static bool Down(KeyCode k) => pressed && Held(k);
        internal static bool MouseHeld(int _) => mouse;
        internal static bool MouseDown(int _) => mouse && pressed;
        internal static int Pointer => 0;
    }

    sealed class HandPose
    {
        internal float y = 1;
    }
    sealed class Transform
    {
        internal readonly HandPose position=new();
        internal int forward => 1;
        public static implicit operator bool(Transform target) => target!=null;
    }
    sealed class LineRenderer
    {
        public static implicit operator bool(LineRenderer target) => target!=null;
        internal void SetPosition(int _, object p) { }
    }
    readonly struct Ray { internal Ray(HandPose p, int f) { } }
    static class Time { internal static int frameCount; }
    sealed class HandCamera { public static implicit operator bool(HandCamera c) => c!=null; internal Ray ScreenPointToRay(int p) => default; }

    partial class RhythmDrill
    {
        readonly HandCamera eye = new();
        static readonly object panel=new();
        static RhythmDrill live;
        readonly Controller[] controllers={new(),new()};
        Page page;
        readonly CadenceRound round=new();
        Source input;
        bool motion,desktopRest,lost;
        public static implicit operator bool(RhythmDrill d) => d!=null;
        const bool xr=false;
        int primary=-1,inhibit;
        int hits,selections,recenters;
        void Place() => recenters++;
        void FreeCursor() { }
        void ClearPointer(int i) { }
        bool Point(int i, Ray r, bool down, LineRenderer line)
        {
            if (down) selections++;
            return false;
        }
        static void Close() => live=null;
        void SetPage(Page next)
        {
            page=next;
            RequireRelease();
            if (next==Page.Paused) round.Interrupt();
        }

        void Desk(KeyCode? key=null, bool held=false, bool mouse=false)
        {
            ++Time.frameCount;
            PracticeInput.key=key;
            PracticeInput.pressed=!held;
            PracticeInput.mouse=mouse;
            if (DesktopInput()) ++hits;
        }

        void Device(HandInput left,HandInput right=default,float y=1f)
        {
            ++Time.frameCount;
            var hand=new Transform();
            hand.position.y=y;
            Track(0,left,hand,hand,new LineRenderer());
            Track(1,right,hand,hand,new LineRenderer());
            if (ControllerInput()) ++hits;
        }

        internal static void Probe()
        {
            void Verify(bool ok,string what) { if (!ok) throw new Exception(what); }
            var d=live=new RhythmDrill();
            d.Desk(); d.Desk(KeyCode.Return);
            Verify(d.page==Page.Running && d.hits==0,"Enter begins, never counts");
            d.Desk(); d.Desk(KeyCode.Space); d.Desk(KeyCode.Space,true);
            d.Desk(); d.Desk(mouse:true);
            Verify(d.input==Source.Keyboard && d.hits==1,"One input method per attempt");
            d.Desk(KeyCode.Escape);
            Verify(d.page==Page.Paused,"Pause");
            d.Desk(); d.Desk(KeyCode.Space); d.Desk(KeyCode.Space,true);
            Verify(d.page==Page.Running && d.hits==1,"No strike on resume");
            d.selections=0; d.OnApplicationFocus(false); d.OnApplicationFocus(true); d.Desk(mouse:true);
            Verify(d.lost && d.page==Page.Paused && d.selections==0,"Refocus while held");
            d.Desk(); d.Desk(KeyCode.Escape);
            Verify(live==null,"Close");
            d=live=new RhythmDrill();
            d.MainAction(); d.Desk(); d.Desk(mouse:true); d.Desk(KeyCode.Space);
            Verify(d.input==Source.Mouse && d.hits==1,"Mouse lock");
            var hold=new HandInput(true,true);
            var free=new HandInput(true);
            var pause=new HandInput(true,upper:true);
            d=live=new RhythmDrill();
            d.MainAction();
            d.Device(hold,hold);
            Verify(d.hits==0,"Trigger held from menu");
            d.Device(free,free); d.Device(hold,hold); d.Device(hold,hold);
            Verify(d.hits==1 && d.primary==0,"Duplicate controllers");
            d.Device(free,hold); d.Device(free,free); d.Device(free,hold);
            Verify(d.hits==1,"Ignore other hand");
            d.Device(default,free);
            Verify(d.page==Page.Paused && d.lost,"Tracking interruption");
            d.Device(free,free); d.Device(free,pause); d.Device(free,free); d.Device(free,hold);
            Verify(d.page==Page.Running && d.primary==1 && d.hits==2,"Resume with either hand");
            d.Device(default,new HandInput(true,lower:true));
            Verify(d.recenters==1,"Recenter");
            d.Device(default,pause);
            Verify(d.page==Page.Paused,"Controller pause");
            var grip=new HandInput(true,grip:true);
            d=live=new RhythmDrill{motion=true};
            d.MainAction(); d.Device(free); d.Device(hold); d.Device(free);
            d.Device(grip); d.Device(grip,y:.92f); d.Device(grip,y:.98f);
            Verify(d.hits==1,"Air motion independent of trigger");
            Console.WriteLine("PASS desktop, mouse, duplicate triggers, tracking interruption, hand swap, air stroke, pause, refocus and close");
        }
    }
}
