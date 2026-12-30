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
            PracticeProcedureQa.Exercise(care,d.thigh);
            care.Release();
            Wait(2);
            Expect(d.attempt.Has("epinephrine") && !d.tool.Accessible && !d.tool.gameObject.activeInHierarchy &&
                !Select(pouch.DeviceSocket),"Spent trainer should never go back to the wearer");
            Expect(d.attempt.Mistakes==0 && d.attempt.events.Count(e=>e.action=="personal_device")==1,
                "Duplicate confirmations");
            Expect(!exam || d.room.coaching==0,"Owner assistance leaked");
        }
    }
}
