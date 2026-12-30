using System;
using UnityEngine;
using First180.Practice;

static class LandingChecks
{
    static int checks;
    static void Expect(bool correct,string why)
    {
        ++checks;
        if (!correct) throw new Exception(why);
    }

    static void Main()
    {
        foreach(var (place,x,z,half) in new[]{(2,.70f,3.15f,.193f),(2,2.4f,3.43f,.193f),
            (2,4.05f,3.75f,.193f),(2,-6.7f,3.1f,.193f),(2,4.74f,-16.05f,.193f),
            (4,-6.89f,-.24f,.41f),(4,4f,3.32f,.78f)})
        {
            foreach(float side in new[]{-1f,1f})
            {
                Expect(!LandingPolicy.ExhibitsClear(place,new(x,0,z),.25f),"Fixture centre");
                Expect(!LandingPolicy.ExhibitsClear(place,new(x+side*(half+.24f),0,z),.25f),"Footprint margin");
                Expect(LandingPolicy.ExhibitsClear(place,new(x+side*(half+.27f),0,z),.25f),"Unnecessary footprint");
                Expect(LandingPolicy.ExhibitsClear(0,new(x,0,z),.25f),"Wrong room");
            }
        }
        foreach(int id in new[]{-1,0,1,2,3,4})
        foreach(float height in new[]{1.03f,1.20f,1.55f,1.67f,1.94f,2.30f})
        foreach(float shift in new[]{-.61f,.49f})
        foreach(int rate in new[]{15,30,60,72,90,144})
        foreach(int path in new[]{0,1,2,3,4,5,6,7,8,9,10,11,12,13,14,15,16,17,18,19,20,21,22,23})
        {
            Time.deltaTime=1f/rate;
            var room=new PracticeRoom{scenarioId=id};
            bool seam=path==23 && id==4;
            float y=id==4 && !seam?.20f:0f;
            float z=seam?-23.47f:id==4?4f:id==-1?-1f:0;
            var target=new Vector3(id==4?-5:1,y,z);
            var initial=target+new Vector3(-shift,.024f-y,-4.6f);
            Physics.Reset(id,y);
            var body=Physics.body=new CharacterController{height=Math.Clamp(height+.1f,1f,2.2f)};
            body.transform.position=initial;
            var head=new Camera();
            head.transform.parent=body.transform;
            head.transform.localPosition=new Vector3(shift,height,.28f);
            head.transform.forward=(target-head.transform.position).normalized;
            var hand=new Transform{parent=body.transform,localPosition=new(shift+.3f,height*.68f,.45f)};
            void Aim(Vector3 p)=>hand.forward=(p-hand.position).normalized;
            Aim(target);
            var pointer=new LineRenderer();
            var floor=new LandingCursor(room,head,body);
            Resources.missing=path==16;
            for (int i=0;i<rate/2;++i)
                Expect(!floor.Show(hand,pointer,false) && initial.v==body.transform.position.v,"Should not move until release");
            var ring=LineRenderer.latest;
            if (path!=16)
            {
                Expect(ring!=pointer && ring.positionCount==41 && ring.enabled,"Never showed a valid destination");
                Expect(Physics.capsuleEnd.y>height+y,"Head not covered");
                Expect(Math.Abs(ring.points[0].y-y-(id==2?.053f:seam?.056f:.017f))<.0001f,"Wrong visual lift");
            }
            switch (path)
            {
                case 1: Physics.normal=new Vector3(.68f,.733f,0);break;
                case 2: Physics.floor.name="Counter";break;
                case 3: Physics.saturated=true;break;
                case 4: Physics.full=true;break;
                case 5: Physics.extra=new Collider();break;
                case 6: Physics.extra=new Collider{isTrigger=true,owner=new PracticePortal()};break;
                case 7: Physics.extra=new Collider{isTrigger=true,owner=new PracticePatient()};break;
                case 8: Physics.extra=new Collider{isTrigger=true,owner=new CrowdBystander()};break;
                case 9: Physics.extra=new Collider{isTrigger=true};break;
                case 10: Physics.edgeZ=z+.12f;break;
                case 11: Physics.wallZ=z-2f;break;
                case 12: Physics.removeFloor=true;break;
                case 13: Aim(target+Vector3.right*.24f);break;
                case 14: floor.Cancel();break;
                case 15: Physics.wallZ=z-4.2f;break; // Between hand and eye
                case 17: head.transform.localPosition=new Vector3(shift+.15f,height,.55f);break;
                case 19: head.transform.forward=Vector3.right;break;
                case 20: case 21: case 22:
                    var other=new PulseCastActor();
                    other.Anchor.position=target+Vector3.right*(path==21?.54f:.35f);
                    other.gameObject.activeInHierarchy=path!=22;
                    room.CastStage=new();
                    room.CastStage.Actors.Add(other);
                    break;
                case 18: Aim(target+Vector3.right*.115f); Physics.edgeZ=z+.09f;break;
            }
            bool pass=path is 0 or 9 or 17 or 21 or 22 or 23;
            bool landed=floor.Show(hand,pointer,true);
            Expect(landed==pass,$"Unexpected outcome {id} {height} {rate} {path}");
            Expect(!landed?body.transform.position.v==initial.v:
                Math.Abs(head.transform.position.x-target.x)<.002f && Math.Abs(head.transform.position.z-target.z)<.002f &&
                Math.Abs(body.transform.position.y-y-.024f)<.002f,"Active head offset lost");
            Expect(body.enabled,"Player disabled");
            Expect(path==16 || !ring.enabled,"Stale destination");
            floor.Dispose();
            if (path!=16) Expect(ring.sharedMaterial.name=="destroyed","Material leaked");
        }
        Console.WriteLine($"PASS {checks:N0} landing checks with synthetic room queries, floor changes, occlusion, geometry and interrupted release");
    }
}
