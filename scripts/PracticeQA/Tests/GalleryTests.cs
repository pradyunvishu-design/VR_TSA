using First180.Practice;
using System;
using System.Linq;
using System.Collections.Generic;

static partial class PulseTests
{
    static void Gallery()
    {
        var casts = new HashSet<string>();
        for (int seed = -90; seed < 90; ++seed)
        {
            var guests = CastRoster.Gallery(seed);
            Check(guests.Length == 5 && guests.All(x=>x.Adult) && guests.Distinct().Count()==5,
                "Age and gallery casting");
            Check(CastRoster.Gallery(seed).SequenceEqual(guests),"Non-repeatable gallery cast");
            casts.Add(string.Join(" ",guests.Select(x=>x.name)));
        }
        Check(casts.Count>75,"Cast variety");
        foreach (var hz in new[] {15,30,60,72,90,120,144})
        for (int path=0; path<2; path++)
        {
            var itinerary = new GalleryWalkPlan(path,180);
            int length = GalleryVisits.Lanes[path].Length;
            var stops = GalleryVisits.Lanes[path];
            float dt = 1f/hz;
            var first = stops[path==0 ? 0:length-1];
            float x=first.x,z=first.z;
            int visits=0;
            bool beganWalking=false;
            for (int i=0; i<hz*100; i++)
            {
                var next = itinerary.Destination;
                float dx=next.x-x, dz=next.z-z;
                float distance = MathF.Sqrt(dx*dx+dz*dz);
                if (distance < .012f)
                {
                    if (itinerary.Next==0 || itinerary.Next==length-1) ++visits;
                    itinerary.Arrive();
                    Check(itinerary.Next>=0 && itinerary.Next<length,"Out of surveyed route");
                    continue;
                }
                float speed = itinerary.Step(dt,false,true);
                if (speed==0) continue;
                if (!beganWalking)
                {
                    beganWalking=true;
                    Check(speed<.15f,"Walk starts without acceleration");
                }
                var travel=Math.Min(distance,speed*dt);
                x+=travel*dx/distance;
                z+=travel*dz/distance;
            }
            Check(visits>=5 && visits<=11,"Route not patrolled or dwells omitted");
            Check(itinerary.Step(float.NaN,false,true)==0 && itinerary.Step(.01f,false,false)==0,
                "Walk while turning or invalid clock");
            itinerary = new GalleryWalkPlan(path,5319);
            for (int i=0;i<6*hz;i++) itinerary.Step(dt,false,true);
            int before = itinerary.Next;
            bool reversed=false;
            for (int i=0; i<3*hz; i++)
            {
                float speed = itinerary.Step(dt,true,true);
                if (speed!=0) throw new Exception("Crossing guest moved");
                reversed |= itinerary.Reversed;
            }
            Check(reversed && Math.Abs(itinerary.Next-before)==1,"Guest failed to backtrack");
        }
        var point = new GalleryPoint(0,4);
        Check(GalleryVisits.Crossing(0,0,point,0,.85f),"Intersecting player");
        Check(!GalleryVisits.Crossing(0,0,point,0,-.75f),"Receding player");
        Check(!GalleryVisits.Crossing(0,0,point,.8f,.1f),"Player alongside");
        Check(!GalleryVisits.Crossing(0,0,point,0,2),"Distant player");
        Console.WriteLine("PASS gallery casts, gait, stops, player crossings and turns at seven frame rates");
    }
}
