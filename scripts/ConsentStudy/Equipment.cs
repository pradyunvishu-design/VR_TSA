// Run the production visual sweep, live check and held status paths. The room double
// exposes confirmation as "Accepted." so a copied task message is easy to distinguish.
using System;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void Main()
    {
        CheckNeutralAcknowledgement();
        int runs=0;
        for(int location=0;location<5;location++)
        foreach(bool exam in new[]{false,true})
        foreach(int side in new[]{-1,0,1})
        foreach(string action in new[]{"","safety","monitor"})
        {
            var d=new Drill(exam,side>=0,scenario:location,action:action,safe:false);
            var r=d.room;
            var c=d.care;
            if(action!="") d.Grab();
            var origin=d.eye.transform.position;
            var face=new Vector3(0,1.56f,1.05f);
            var chest=new Vector3(0,1.17f,1.05f);
            void See(Vector3 destination,bool down=true)
            {
                var ray=new Ray(origin,(destination-origin).normalized);
                for(int i=0;i<(down?40:1);i++)
                {
                    c.Scan(ray,side,down,d.dt);
                    r.elapsed+=d.dt;
                }
            }
            void CheckPerson(){ See(face); See(chest); See(face,false); }
            string original=c.status;
            See(origin+Vector3.left);
            See(origin+Vector3.forward);
            See(face,false);
            CheckPerson();
            Expect(c.HasSurvey && !d.attempt.Has("safety"),"no implicit permission");
            Expect(c.status==original,"no stale consent request in equipment row");
            Expect(exam?r.coaching==0:r.feedback==r.ContactInstruction,"permission coaching in Training only");
            r.Talk.permissions=1;
            CheckPerson();
            Expect(d.attempt.Has("safety") && d.attempt.NextAction=="call","initial check complete");
            Expect(c.status==(exam?"Interaction recorded.":original),"call instruction only in task row");
            c.status="Existing equipment warning";
            CheckPerson();
            Expect(c.status=="Existing equipment warning","early monitor check cleared unrelated warning");
            Expect(r.TryAction("call") && d.attempt.Has("call"),"helper completes call");
            Expect(c.status=="Existing equipment warning","call erased unrelated warning");

            var phone=new Drill(exam,side>=0,scenario:location,action:"call");
            phone.Grab();
            phone.room.Talk.WaitingForCall=true;
            phone.care.Use(null,true,phone.dt);
            Expect(phone.room.Talk.ControlsOpen,"practice phone opens");
            phone.room.Talk.ControlsOpen=false;
            phone.room.Talk.WaitingForCall=false;
            phone.room.TryAction("call");
            Expect(phone.care.status=="Simulation handset","pending call label cached after confirmation");
            runs++;
        }
        Console.WriteLine($"PASS {checks} equipment checks including {runs} consent, pending-call and repeat visits.");
    }

    static void CheckNeutralAcknowledgement()
    {
        int count=0;
        for(int location=0;location<5;location++)
        foreach(int side in new[]{-1,0,1})
        foreach(string action in new[]{"","safety","monitor"})
        {
            string firstStatus=null,firstFeedback=null;
            for(int id=0;id<3;id++)
            {
                var d=new Drill(true,side>=0,scenario:location,action:action,chosen:id,safe:false);
                var r=d.room;
                if (!r.Visit.cast[id].Adult) continue;
                var c=d.care;
                r.patients[id].transform.position=r.patients[0].transform.position;
                r.Diagnose(location);
                int errors=d.attempt.Mistakes;
                r.feedback="Assessment recorded.";
                r.Talk.permissions=1<<id;
                if(action!="") d.Grab();
                var origin=d.eye.transform.position;
                void Scan(Vector3 point,bool down=true)
                {
                    var ray=new Ray(origin,(point-origin).normalized);
                    for(int i=0;i<(down?40:1);i++)
                    {
                        c.Scan(ray,side,down,d.dt);
                        r.elapsed+=d.dt;
                    }
                }
                Scan(origin+Vector3.left);
                Scan(origin+Vector3.forward);
                Scan(origin+Vector3.forward,false);
                Scan(new(0,1.56f,1.05f));
                Scan(new(0,1.17f,1.05f));
                Scan(origin+Vector3.forward,false);
                Expect(c.HasSurvey && r.observation==r.patientLabels[id],"selected subject's observation missing");
                Expect(d.attempt.Has("safety")== (id==0) && d.attempt.Mistakes==errors && r.coaching==0,
                    "a neutral acknowledgement must not alter eligibility or provide a hint");
                firstStatus??=c.status;
                firstFeedback??=r.feedback;
                Expect(c.status==firstStatus && r.feedback==firstFeedback && r.feedback=="Action recorded.",
                    $"patient slot {id} disclosed priority in the equipment or VR row");
                count++;
            }
        }
        Expect(count==108,"expected 12 adult role slots over nine control and equipment combinations");
        Console.WriteLine($"Verified neutral acknowledgements for {count} assessment checks across the adult slots.");
    }
}
