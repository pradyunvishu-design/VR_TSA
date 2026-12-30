// Offline only. Reuse the actual deterministic visit rules and the DiscoveryStudy route adapter.
using System;
using System.Linq;
using System.Numerics;
using System.Text.Json;
using First180.Practice;

internal static partial class VisitStudy
{
    static Vector3 Floor(float x, float z) => new(x, 0, z);
    static float Clamp01(float n) => Math.Clamp(n, 0, 1);
    static Vector3 Project(Vector3 v, Vector3 n) => v - Vector3.Dot(v, n) * n;
    static Vector3 Move(Vector3 a, Vector3 b, float delta) =>
        Vector3.Distance(a,b) <= delta ? b : a + delta * Vector3.Normalize(b-a);

    static float[] XZ(Vector3 point) => new[] {point.X,point.Z};

    // Unobstructed gallery stroll. A blocked or turning visitor will wait longer.
    static float[][] GalleryPath(int slot,int seed)
    {
        var plan=new GalleryWalkPlan(slot,seed);
        var stops=GalleryVisits.Lanes[slot];
        var first=stops[slot==0?0:stops.Length-1];
        var point=Floor(first.x,first.z);
        var samples=new float[401][];
        for (int i=0;i<samples.Length;i++)
        {
            samples[i]=XZ(point);
            var target=Floor(plan.Destination.x,plan.Destination.z);
            float speed=plan.Step(.05f,false,true);
            if (speed<=0f) continue;
            point=Move(point,target,.05f*speed);
            if (point==target) plan.Arrive();
        }
        return samples;
    }

    static void Main(string[] args)
    {
        for (int id=-1;id<5;++id)
        {
            int seed=int.Parse(args[id+1]);
            object Profile(CastMember member,int slot,bool seated=false) => new {
                name=member.name,slot,height=member.height,
                outfit=WardrobePlan.For(id,slot,member,seated).ToString()
            };
            if (id==-1)
            {
                var plan=CastRoster.Gallery(seed).Select((member,i)=>Profile(member,i));
                var walks=new[]{GalleryPath(0,seed),GalleryPath(1,seed)};
                Console.WriteLine(JsonSerializer.Serialize(new {id,seed,cast=plan,walks}));
                continue;
            }
            var visit=EmergencyDirector.Rehearse(id,id!=0,seed);
            var marks=Enumerable.Range(0,3).Select(i=>Marks[id][2*visit.marks[i]+visit.variants[i]]).ToArray();
            int peer=CastRoster.OtherErrand(id);
            int first=visit.firstCounter?0:peer,second=visit.firstCounter?peer:0;
            var a=Journey(id,0,marks,first);
            var b=Journey(id,1,marks,second);
            SpaceCrossingPaths(a,b);
            var seats=CastRoster.Seated(id,visit.castSeed,visit.cast,int.Parse(args[6+id]),visit.firstCounter);
            var cast=visit.cast.Take(CastRoster.WalkingCount).Select((m,i)=>Profile(m,i))
                .Concat(seats.Select((m,i)=>Profile(m,CastRoster.Nursery+i+1,true)));
            object Path(int slot, Errand e) => new {
                slot, delay=e.startDelay, arrival=e.Duration+e.startDelay,
                pickup=Vector3.Distance(e.start,e.pickup)/1.16f+e.startDelay,
                route=new[]{e.start,e.pickup}.Concat(e.path).Select(XZ),
                samples=Enumerable.Range(0,601).Select(n=>XZ(e.PositionAt(Math.Max(0,n*.05f-e.startDelay))))
            };
            var record=new {id,seed,cast,marks=marks.Select(XZ),paths=new[]{Path(first,a),Path(second,b)}};
            Console.WriteLine(JsonSerializer.Serialize(record));
        }
    }
}
