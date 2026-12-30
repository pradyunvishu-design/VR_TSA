// Extension of the existing managed care fixture. Only the local tool transform
// and the camera/overlay state are exported. No frame buffer or learner files.
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    // For the resting pose only, any fitted nonzero offset enables the standard
    // close-range tuck. No wrist positions or distances to skin are inferred.
    sealed class Fitted : Actor, ITrailDisplay
    {
        public Vector3 LayerOffset(bool drape,Vector3 normal)=>Vector3.right*.001f;
    }

    static int width,height;
    static readonly Dictionary<string,Vector3> contacts=new();
    static void ScreenSize(Camera lens,int w,int h,float fov)
    {
        width=w; height=h;
        lens.aspect=(float)w/h;
        lens.fieldOfView=fov;
    }

    static void Write(Drill d,string mode,string stage,int frame,int bar=0)
    {
        var item=d.care.held;
        Expect(item && item.Desktop && item.transform.parent==d.eye.transform,"wrong camera parent");
        var p=item.transform.localPosition;
        var q=item.transform.localRotation;
        var art=item.Art;
        Expect(art && art.held,"missing held model");
        Console.WriteLine(string.Join(" ",mode,width,height,d.eye.fieldOfView,item.actionId,stage,frame,bar,
            p.x,p.y,p.z,q.x,q.y,q.z,q.w,art.detached?1:0,art.guard?1:0,art.stroke));
    }

    static void Window(int w,int h,float angle)
    {
        foreach(string key in new[]{"epinephrine","call","monitor","safety","water","backblows","thrusts",
                                    "rub","loosen","tourniquet","pressure","shelter","protect"})
        {
            bool layer=key is "shelter" or "protect";
            var d=new Drill(false,scenario:layer?4:0,action:key,hz:60);
            ScreenSize(d.eye,w,h,angle);
            var r=d.room;
            if(layer)
            {
                Expect(d.attempt.Perform("call",1),"layer preparation");
                if(key=="protect") Expect(d.attempt.Perform("shelter",2),"gauze preparation");
                r.CastStage.actor=new Fitted();
                d.Place(new(.12f,1.15f,.8f),0,key);
            }
            d.Grab();
            Write(d,"play","pickup",0);
            if(layer)
            {
                for(int cm=150;cm>=70;cm-=2)
                {
                    d.eye.transform.position=new(0,1.23f,r.patients[0].transform.position.z-cm*.01f);
                    for(int step=0;step<40;step++) d.care.Use(null,false,d.dt);
                    Write(d,"play","tuck",cm);
                }
            }
            if(key=="epinephrine")
            {
                d.tool.Art.SetCapRemoved(true);
                d.tool.Art.SetGuardExtended(true);
                for(int step=0;step<40;step++) d.tool.PresentAt(null,Vector3.forward,d.dt,true);
                Write(d,"play","guard",0);
            }
        }
    }

    static void Replay(int id,int seed,int hz)
    {
        var d=new Drill(id==1,hz:hz,scenario:id,chosen:-1,safe:false,seed:seed);
        ScreenSize(d.eye,1600,900,70);
        var r=d.room;
        var controller=new RecordingResponder(r,d.care,Stage(d,true));
        using var sequence=new RecordingSequence(r.Visit,controller);
        int frame=0;
        while(!sequence.Done && !d.attempt.Finished && r.elapsed<65)
        {
            ++frame;
            float dt=d.dt;
            r.elapsed+=dt;
            r.Primary.Course.Advance(dt);
            r.Primary.stabilized=r.Primary.Course.Stable;
            var actor=r.CastStage.actor;
            actor.DinerBend=Math.Clamp(actor.DinerBend+(r.SupportDiner?1:-1)*1.65f*dt,0,1);
            d.care.AdvancePouch(dt);
            if(d.care.PocketOpen && d.care.ZipTarget) d.care.ZipTarget.localRotation=Quaternion.Euler(-74,0,0);
            r.Talk.Tick(dt);
            sequence.Step(dt);
            if(d.care.held)
            {
                var latest=controller.Latest;
                var item=d.care.held;
                // The managed fixture defaults every equipment tip to eight centimetres.
                // Set the reimported contact offset at pickup, before a contact can start.
                item.Art.ContactPoint.localPosition=contacts[item.actionId]+
                    (item.Art.guard ? Vector3.forward*.016f : Vector3.zero);
                string readout=RecordingReadout.Decision(latest,d.attempt,"B",r.Talk.HasConsent(0));
                Write(d,"take"+hz,latest.action.ToString(),frame,string.IsNullOrEmpty(readout)?0:1);
            }
            if(id==0 && d.attempt.ReadyForHandoff) r.AutoClose();
        }
        Expect(r.result!=null && r.result.completed && r.Primary.stabilized,"rehearsal did not finish");
    }

    static void Main(string[] args)
    {
        CultureInfo.CurrentCulture=CultureInfo.InvariantCulture;
        foreach(string text in args[1].Split(';'))
        {
            var fields=text.Split(',');
            contacts[fields[0]]=new Vector3(float.Parse(fields[1]),float.Parse(fields[2]),float.Parse(fields[3]));
        }
        foreach(string dims in args.Skip(2))
        {
            var wh=dims.Split('x');
            Window(int.Parse(wh[0]),int.Parse(wh[1]),float.Parse(args[0]));
        }
        foreach(int hz in new[]{30,60,90})
        {
            Replay(0,41,hz);
            Replay(1,655,hz);
        }
    }
}
