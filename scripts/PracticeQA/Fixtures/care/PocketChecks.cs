using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

namespace First180.Practice
{
    public class PersonalPouch : MonoBehaviour
    {
        public bool Valid=true;
        public Transform ZipGrip, ZipStart, ZipEnd, DeviceSocket;
        public float open;
        public PersonalPouch()
        {
            transform.position=new(-.195f,1.04f,.87f);
            Transform Point(float x,float y,float z) => new Transform { parent=transform,
                localPosition=new Vector3(x,y,z) };
            ZipGrip=Point(.073f,.023f,-.021f);
            ZipStart=Point(.073f,.023f,-.021f);
            ZipEnd=Point(-.073f,.023f,-.021f);
            DeviceSocket=Point(0,0,0);
        }
        public void SetOpen(float amount)
        {
            open=amount;
            ZipGrip.localPosition=Vector3.Lerp(ZipStart.localPosition,ZipEnd.localPosition,Mathf.Clamp01(amount/.57f));
        }
    }
}

static partial class CareChecks
{
    static void PocketChecks()
    {
        foreach(int hz in new[]{15,24,30,60,72,90,144})
        foreach(bool exam in new[]{false,true})
        foreach(int mode in new[]{0,1,2,3})
        foreach(int interruption in new[]{0,1,2,3,4,5})
        {
            bool full=mode==1||mode==2;
            bool tracked=mode!=0;
            int side=mode==1?1:0;
            var d=new Drill(exam,tracked,hz,safe:false,assist:mode==3);
            var pouch=new PersonalPouch();
            var care=d.care;
            d.tool.transform.SetParent(pouch.DeviceSocket,false);
            d.tool.PersonalDevice=true;
            d.tool.Prepare();
            care.BindPouch(pouch,d.tool);
            Expect(!d.tool.Accessible && d.tool.Art.held && care.HasPersonalDevice,"Tray pose in closed pocket");
            Ray To(Transform point) =>
                new(d.eye.transform.position,(point.position-d.eye.transform.position).normalized);
            Transform hand=tracked ? d.grip : d.eye.transform;
            bool Select(Transform point,bool press=true)
            {
                if (!tracked) return care.PointPocket(To(point),press,hand,out _);
                hand.position=point.position-Vector3.forward*(full?.08f:.41f);
                var pointer=new Transform{position=hand.position};
                if (full) pointer.rotation=Quaternion.Euler(0,32,0);
                else hand.rotation=Quaternion.Euler(0,-32,0);
                return care.HandPocket(side,hand,press,press,pointer);
            }
            void Wait(int n)
            {
                for(int i=0;i<n;++i)
                {
                    d.room.elapsed+=d.dt;
                    care.AdvancePouch(d.dt);
                }
            }
            Expect(!Select(pouch.ZipStart),"Unconsented access");
            d.room.TryAction("safety");
            var eye=d.eye.transform.position;
            d.eye.transform.position=pouch.DeviceSocket.position+Vector3.forward*.35f;
            Expect(!Select(pouch.ZipStart),"Reached from behind");
            d.eye.transform.position=eye;
            Physics.barrier=new Collider();
            Expect(!Select(pouch.ZipStart),"Pouch through wall");
            Physics.barrier=null;
            Expect(Select(pouch.ZipStart),"No grip mode " + mode);
            if(full)
            {
                var from=pouch.transform.position;
                for(int i=0;i<hz;++i)
                {
                    pouch.transform.position+=Vector3.right*.001f;
                    hand.position+=Vector3.right*.001f;
                    care.HandPocket(side,hand,true,false);
                    care.AdvancePouch(d.dt);
                }
                Expect(pouch.open<.001f && !care.PocketOpen,"Walking opened pouch");
                pouch.transform.position=from;
            }
            Wait(2);
            d.room.Suspended=true;
            care.SuspendTouch();
            Wait(hz);
            d.room.Suspended=false;
            Wait(hz);
            Expect(!care.PocketOpen && !d.tool.Accessible && pouch.open==0,"Interrupted reach");
            Expect(Select(pouch.ZipStart),"Regrip");
            if(full)
            {
                for(int i=1;i<=hz;++i)
                {
                    hand.position=Vector3.Lerp(pouch.ZipStart.position,pouch.ZipEnd.position,i/(float)hz)-
                        Vector3.forward*.08f;
                    care.HandPocket(side,hand,true,false);
                    Wait(1);
                }
                care.HandPocket(side,hand,false,false);
            }
            Wait(hz);
            Expect(care.PocketOpen && pouch.open==1 && d.tool.Accessible,"Did not finish opening");
            Expect(care.PointPocket(To(pouch.DeviceSocket),false,hand,out _)==!full && !care.held,"Hover took tool");
            Expect(Select(pouch.DeviceSocket) && care.held==d.tool,"Missed valid pickup");
            care.Release();
            Wait(1);
            Expect(d.tool.transform.parent==pouch.DeviceSocket && d.tool.Art.held && !d.tool.Held,
                "Trainer should return centered in the open pouch");
            Expect(Select(pouch.DeviceSocket) && care.held,"Cannot pick device back up");
            if (interruption==0) PracticeProcedureQa.Exercise(care,d.thigh);
            else
            {
                // Arrive at the real trainer lift through ordinary assisted inputs.
                care.Use(d.thigh,false,d.dt,true);
                for(int i=0;i<hz;++i) care.Use(d.thigh,false,d.dt);
                if (tracked)
                {
                    for(int i=0;i<3*hz+1;++i) care.Use(d.thigh,true,d.dt);
                }
                else d.DesktopHold(direct:true);
                Expect(care.DeviceState=="Lift" && d.attempt.Has("epinephrine"),"No delivered dose");
                if (interruption is 2 or 3 or 5) care.Use(d.thigh,false,d.dt);
                Expect(care.InspectionDue,"Inspection not pending");
                if (interruption==3)
                {
                    care.Release();
                    Expect(!care.InspectionDue && d.attempt.Mistakes==1 && !care.ContinueInspection(hand),
                        "A voluntary early release must still count");
                }
                else
                {
                    bool pause=interruption==2 || interruption==4;
                    if (pause)
                    {
                        d.room.Suspended=true;
                        care.SuspendTouch();
                        care.Release();
                    }
                    else care.Interrupt();
                    d.room.Suspended=true;
                    Expect(!care.ContinueInspection(hand),"Cannot use a paused device");
                    d.room.Suspended=false;
                    Wait(5);
                    Expect(care.InspectionDue && !d.tool.gameObject.activeInHierarchy && !care.held &&
                        !Select(pouch.DeviceSocket) && d.attempt.Mistakes==0,"No return to pouch on disconnect");
                    Expect(!care.ContinueInspection(null),"Empty hand required");
                    if (interruption==5)
                    {
                        care.EndContact();
                        care.EndContact();
                        Expect(!care.ContinueInspection(hand) && d.attempt.Mistakes==1 && !care.InspectionDue,
                            "A deliberate handover still checks an outstanding inspection");
                    }
                    else
                    {
                        if (!exam)
                        {
                            d.attempt.Diagnose(0,d.room.elapsed);
                            d.room.TryAction("call");
                            d.room.TryAction("monitor");
                            d.room.AutoClose();
                            d.room.Frame();
                            Expect(d.attempt.ReadyForHandoff && !d.attempt.Finished && d.room.result==null,
                                "Mastery while the last inspection is outstanding");
                        }
                        Expect(care.ContinueInspection(hand) && care.held==d.tool && care.DeviceState=="Guard" &&
                            d.tool.Art.guard && !care.ContinueInspection(hand),"Re-grip the retained guard once");
                        if (interruption==4)
                        {
                            care.Interrupt();
                            Wait(5);
                            Expect(care.ContinueInspection(hand),"Cannot recover a second disconnect");
                        }
                        if (full)
                        {
                            d.Touch(d.eye.transform.position+Vector3.forward*.40f);
                            d.Xr(false,false,hz,side);
                        }
                        else care.Use(d.thigh,false,d.dt,true);
                        Expect(!care.InspectionDue && d.attempt.Mistakes==0 &&
                            d.attempt.events.Count(e=>e.action=="guard_check")==1,"Guard check after recovery");
                        d.room.Frame();
                        Expect(exam ? d.room.result==null : d.room.result?.score==100,
                            "Close training after inspection without giving certification a free handoff");
                    }
                }
                Expect(d.attempt.events.Count(e=>e.action=="epinephrine")==1 &&
                    d.attempt.events.Count(e=>e.action=="trainer_click")==1,"Repeated treatment");
            }
            care.Release();
            Wait(2);
            Expect(d.attempt.Has("epinephrine") && !d.tool.Accessible && !d.tool.gameObject.activeInHierarchy &&
                !Select(pouch.DeviceSocket),"Spent trainer should never go back to the wearer");
            Expect(d.attempt.Mistakes==(interruption is 3 or 5 ? 1 : 0) && d.attempt.events.Count(e=>e.action=="personal_device")==1,
                "Duplicate confirmations");
            Expect(!exam || d.room.coaching==0,"Owner assistance leaked");
        }
    }
}
