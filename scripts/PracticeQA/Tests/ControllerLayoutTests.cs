using System;
using System.Numerics;
using First180.Practice;

static partial class PulseTests
{
    static void Controls()
    {
        HandInput rest=new(true);
        foreach (int rate in new[]{12,15,24,30,60,72,80,90,120,144})
        foreach (int side in new[]{0,1})
        foreach(bool paired in new[]{false,true})
        {
            var layout=new ControllerLayout();
            float dt=1f/rate;
            int bit=1<<side;
            void Frame(HandInput sample,bool modal=false,int held=-1,bool assist=false,bool travel=true,bool walk=true,bool anchored=false)
            {
                HandInput opposite=paired?rest:default;
                layout.Poll(side==0?sample:opposite,side==1?sample:opposite,dt,modal,assist,held,travel,walk,anchored);
            }

            foreach(var control in new HandInput[]{new(true,trigger:true),new(true,grip:true),new(true,upper:true),
                new(true,lower:true),new(true,menu:true),new(true,stick:true),new(true,x:-1),new(true,y:1)})
            {
                layout.Reset();
                for (int i=0;i<rate;++i)
                {
                    Frame(control);
                    Check(!layout.Usable(side) && layout.Forward==0 && layout.Turn==0 && !layout.Aim &&
                        !layout.Pause && !layout.Recall && layout.Talk==0,"Held at startup");
                }
                Frame(rest);
                Check(layout.Usable(side) && layout.Solo==!paired,"Hand restored");
            }
            Frame(new(true,lower:true));
            Check(layout.Talk==bit,"Both lower buttons work");
            Frame(rest);
            Frame(new(true,upper:true));
            Check(layout.Recall && !layout.Operate(side),"Recall");
            Frame(new(true,upper:true,grip:true),false,side);
            Check(!layout.Recall && !layout.Operate(side),"Recalled button reserved");
            Frame(new(true,grip:true),false,side);
            Frame(new(true,grip:true,upper:true),false,side);
            Check(layout.Operate(side) && !layout.Recall,"Deliberate assisted action");
            Frame(rest);
            Frame(new(true,menu:true));
            Check(layout.Pause,"Hardware pause");
            Frame(new(true,menu:true));
            Check(!layout.Pause,"Pause debounce");
            Frame(rest);
            Frame(new(true,stick:true));
            Frame(rest);
            Check(layout.Pause && !layout.Land,"Quick click pauses");
            Frame(rest);
            for(int i=0;i<rate;++i) Frame(new(true,stick:true));
            Check(layout.Aim && layout.TravelSide==side && !layout.Pause,"Sustained click shows destination");
            Frame(rest);
            Check(layout.Land && layout.TravelSide==side && !layout.Pause,"Travel requires release");
            Frame(rest);
            Check(!layout.Land,"No repeat");
            for(int i=0;i<rate;++i) Frame(new(true,stick:true),false,side);
            Frame(rest,false,side);
            Check(!layout.Aim && !layout.Land && !layout.Pause,"No travel if a held item loses grip");
            for (int mode=0;mode<5;++mode)
            {
                for (int i=0;i<rate;++i)
                {
                    bool part=i==rate/2;
                    Frame(new(true,stick:true,grip:!(part && mode==1),trigger:part && mode==2,upper:part && mode==3),
                        false,side,travel:mode!=4);
                }
                Frame(new(true,grip:true),false,side,travel:mode!=4);
                Check(layout.Land==(mode==0),"Only an uninterrupted, unused held item can travel");
                Frame(rest);
            }
            for(int i=0;i<rate;++i) Frame(new(true,stick:true));
            Frame(rest,modal:true);
            Check(!layout.Land,"Panel cancels destination");
            Frame(rest);
            Frame(new(true,y:1),assist:true);
            Check(layout.Forward==1 && layout.Across==0,"Either stick walks");
            Frame(new(true,y:.18f),assist:true);
            Check(layout.Forward==0 && layout.Across==0,"Stick noise");
            Frame(new(true,y:1),assist:true,walk:false);
            Check(layout.Forward==0,"Teleport only");
            Frame(new(true,x:.95f),assist:true);
            Check(layout.Turn==1 && layout.Forward==0,"Snap right");
            for(int i=0;i<rate;++i)
            {
                Frame(new(true,x:.98f),assist:true);
                Check(layout.Turn==0,"Repeated snap");
            }
            Frame(rest);
            Frame(new(true,x:-.9f),assist:true);
            Check(layout.Turn==-1,"Rearmed snap left");
            Frame(new(true,y:-1),modal:true);
            Frame(new(true,y:-1));
            Check(layout.Forward==0,"Movement held across a menu");
            Frame(rest);
            Frame(new(true,y:-1),assist:true);
            Check(layout.Forward==-1,"Movement restored");
            Frame(default);
            Check(layout.Lost && !layout.Pause && !layout.Aim && !layout.Land && layout.Talk==0,"Lost hand");
            Frame(new(true,grip:true));
            Check(!layout.Usable(side),"Sticky input after reconnect");
            Frame(rest);
            Frame(new(true,x:float.NaN));
            Check(layout.Lost && layout.Turn==0 && layout.Across==0,"Invalid axis");
            if (paired)
            {
                Frame(rest);
                Frame(new(true,x:.9f));
                Check(side==0 ? layout.Across>.8f && layout.Turn==0 : layout.Across==0 && layout.Turn==1,
                    "Two-hand layout");
            }

            foreach(int movement in new[]{0,1,2,3,4,5})
            {
                layout.Reset();
                Frame(rest);
                Frame(rest);
                bool unowned=movement==0;
                var active=new HandInput(true,grip:true,trigger:movement==1,upper:movement==2,
                    x:movement==3?1f:0f,y:movement==3?0f:1f);
                int held=unowned?-1:side;
                Frame(active,held:held,assist:true,travel:false,anchored:movement==3 || movement==4);
                Check(layout.Turn==0 && layout.Forward==(movement==5?1:0),"Grip transition, action, turned or idle");
                Frame(new(true,grip:true,y:1),held:side,assist:true);
                Check(layout.Forward==(movement==5?1:0),"Movement resumed before centre");
                Frame(new(true,grip:true),held:side,assist:true);
                Frame(new(true,grip:true,y:1),held:side,assist:true);
                Check(layout.Forward==1,"Unable to walk with an idle tool");
            }

            LandingHold gate=default;
            var here=new Vector3(.3f,.2f,3);
            for(int i=0;i<rate;i++) Check(!gate.Sample(true,here,dt,false),"Auto landing");
            Check(gate.Ready && gate.Sample(true,here+Vector3.UnitX*.04f,dt,true) && !gate.Ready,"Release over steady point");
            Check(!gate.Sample(true,here,dt,true),"Old target retained");
            for(int i=0;i<rate;i++) gate.Sample(true,here,dt,false);
            Check(!gate.Sample(true,here+Vector3.UnitX*.16f,dt,true),"New point on release");
            for(int i=0;i<rate;i++) gate.Sample(true,here,dt,false);
            Check(!gate.Sample(false,here,dt,true) && !gate.Ready,"Blocked on release");
            Check(!gate.Sample(true,new(float.NaN,0,0),dt,false) && !gate.Ready,"Missing location");
        }
    }
}
