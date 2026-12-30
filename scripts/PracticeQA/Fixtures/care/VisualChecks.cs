using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static void VisualChecks()
    {
        foreach(bool exam in new[] { false,true })
        foreach(int hz in new[]{15,24,30,60,72,80,90,120,144})
        foreach(int id in new[]{0,1,2,3,4})
        foreach(int mode in new[]{-1,0,1,2,3,4,5,6})
        {
            // Empty pointer, two bare XR hands, glove-to-card, card only,
            // gloves only and both tracked hands holding the observation card.
            bool tracked=mode is 0 or 1 or 5 or 6;
            var d=new Drill(exam,tracked,hz,id,mode is 3 or 5 or 6 ? "monitor":"safety",safe:false);
            var r=d.room;
            r.elapsed=26;
            var c=d.care;
            var eye=d.eye.transform.position;
            if(mode>=2) d.Grab();
            Vector3 face = new(0,1.56f,1.05f);
            Vector3 chest = new(0,1.17f,1.05f);
            void Sight(Vector3 at,bool down=true,int frames=-1)
            {
                if(frames<0) frames=down?(int)(hz*.43f)+1:1;
                var ray=new Ray(eye,(at-eye).normalized);
                for(int i=0;i<frames;i++)
                {
                    if (!tracked) c.Point(ray,null,down,d.dt);
                    else if(mode<2) c.Scan(ray,mode,down,d.dt);
                    else
                    {
                        d.grip.position=eye;
                        d.grip.rotation=Quaternion.LookRotation(ray.direction,Vector3.up);
                        c.Tracked(mode-5,d.grip,null,down,false,d.dt);
                    }
                    r.elapsed+=d.dt;
                }
            }
            void Arc()
            {
                Sight(eye+Vector3.left);
                Sight(eye+Vector3.forward);
                Sight(face,false);
            }
            void Pair(){ Sight(face);Sight(chest);Sight(face,false); }
            r.SurroundingsVisible=false;
            Arc();Pair();
            Expect(!d.attempt.Has("safety") && !c.HasSurvey,"Cannot enter before the environment settles");
            r.SurroundingsVisible=true;
            Arc();Pair();
            Expect(!d.attempt.Has("safety") && c.HasSurvey,"No permission despite being close");
            r.Talk.permissions=2;
            Pair();
            Expect(!d.attempt.Has("safety"),"Wrong person supplied permission");
            r.Talk.permissions=1;
            if (mode==0 || mode==1)
            {
                Sight(face,true,Math.Max(1,hz/5));
                c.CancelSurvey(1-mode);
                Expect(c.Checking && c.progress>0,"Other hand cannot erase a live check");
                c.CancelSurvey(mode);
                Expect(!c.Checking && c.progress==0,"Tracking interruption must clear the contact owner");
                Sight(face,true,Math.Max(1,hz/5));
                Expect(c.AreasChecked==CheckArea.None,"A partial check cannot carry across a disconnect");
                Sight(face,false);
            }
            r.visible=false;
            Pair();
            r.visible=true;
            Physics.barrier=new Collider();
            Pair();
            Expect(!d.attempt.Has("safety"),"No bedside check through a wall");
            Physics.barrier=null;
            Sight(face); Sight(face); Sight(face,false);
            Expect(!d.attempt.Has("safety"),"One site repeated cannot complete care");
            r.elapsed+=20;
            Sight(chest);
            Expect(!d.attempt.Has("safety"),"Old findings counted");
            Sight(face);Sight(face,false);
            Expect(d.attempt.Has("safety") && d.attempt.Mistakes==0,"Live consent and observation, mode "+mode);
            if(mode==2) d.Switch("monitor");
            Pair();
            Expect(!d.attempt.Has("monitor"),"Early recheck cannot finish care");
            foreach(var action in d.attempt.definition.actions)
            {
                if(action=="monitor" || d.attempt.Has(action)) continue;
                Expect(d.attempt.Perform(action,r.elapsed),"Clinical prerequisites");
            }
            Pair();
            Expect(!d.attempt.Has("monitor"),"Recheck before response cannot end the case");
            r.Primary.stabilized=true;
            Sight(face);
            Sight(chest);
            if (d.attempt.Has("pressure"))
            {
                Expect(!d.attempt.Has("monitor"),"No handoff with the dressing unchecked");
                Sight(d.wound.transform.position);
            }
            Expect(d.attempt.Has("monitor") && d.attempt.Mistakes==0,"Fresh follow-up");
            Expect(d.attempt.events.Count(x=>x.action=="safety")==1 && d.attempt.events.Count(x=>x.action=="monitor")==1,
                "Duplicate assessment");
        }
    }
}
