using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void AimChecks()
    {
        // Regression from Amara's standing airway take. The ray to the abdomen
        // crosses a shoulder trigger about 10 mm from its centre.
        var diner=new Drill(scenario:1,action:"thrusts");
        diner.Grab();
        var start=new Vector3(0,1.65f,.60f);
        var abdomen=diner.belly.transform.position=new Vector3(0,1.0481f,-.1526f);
        var back=diner.scapula.transform.position=new Vector3(0,1.2788f,.1517f);
        var ray=new Ray(start,(abdomen-start).normalized);
        Expect(diner.care.Aim(ray,diner.scapula,2.6f)==diner.belly,"First-hit shoulder stole the abdomen");
        Expect(diner.care.AimedArea=="Abdomen","Aimed region was hidden");
        Expect(diner.care.Aim(new Ray(start,back-start),diner.belly,2.6f)==diner.scapula,
            "Tool name stole the shoulder");
        Expect(diner.care.AimedArea=="Upper back","The displayed region must include wrong placements");
        diner.care.Release();
        Expect(diner.care.AimedArea=="","No stale area after release");

        foreach(bool reversed in new[]{false,true})
        foreach(int buttons in new[]{1,2,3})
        foreach(int separation in new[]{1,5,10,12,13,20,30,50,110,170})
        foreach(int trial in new[]{0,1,2,3,4})
        {
            var d=new Drill();
            var a=reversed?d.wound:d.thigh;
            var b=reversed?d.thigh:d.wound;
            var origin=new Vector3(0,4f,-2f);
            a.transform.position=origin+Vector3.forward*2f;
            b.transform.position=origin+Vector3.forward*2f+Vector3.right*(.001f*separation);
            var center=new Ray(origin,Vector3.forward);
            var atB=new Ray(origin,(b.transform.position-origin).normalized);
            d.Grab();
            var c=d.care;
            Expect(c.Aim(center,b,2.6f,buttons)==a,"First aim insensitive to a different collider");
            if(trial==0)
                Expect(c.Aim(atB,a,2.6f,buttons)==(separation<=12?a:b),"Uninterrupted pointing tolerance");
            if(trial==1) c.Aim(center,b,2.6f,0);
            if(trial==2) c.SuspendTouch();
            if(trial==3)
            {
                Physics.barrier=new Collider();
                Expect(c.Aim(center,a,2.6f,buttons)==null,"Pointed through an occluder");
                Physics.barrier=null;
            }
            if(trial==4) { c.Release(); d.Grab(); }
            if(trial>0) Expect(c.Aim(atB,a,2.6f,buttons)==b,"Stale selection after interruption");
            Expect(c.Aim(atB,d.stranger,2.6f,buttons)==null,"Different patient leaked");
            Expect(c.Aim(center,a,1.99f)==null,"Range must include depth");
            Expect(c.Aim(new Ray(origin,Vector3.zero),a,2.6f)==null,"Degenerate ray");
            Expect(c.Aim(new Ray(origin,new Vector3(float.NaN,0,1)),a,2.6f)==null,"Missing input sample");
            b.transform.position=origin+Vector3.forward;
            Expect(c.Aim(center,a,2.6f)==b,"True tie must resolve to the visible front");
        }
    }
}
