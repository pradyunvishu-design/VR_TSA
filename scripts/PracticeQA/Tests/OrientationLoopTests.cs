using System;
using System.Numerics;
using System.Linq;
using First180.Practice;

static partial class PulseTests
{
    static void OrientationLoop()
    {
        foreach (var person in CastRoster.Members.Where(p=>p.Adult))
        {
            var spans = new System.Collections.Generic.HashSet<float>();
            for (int seed=-128;seed<=128;seed++)
            {
                var duration=ActivityCadence.TasteDuration(seed,person.name);
                Check(duration>=2f && duration<2.7f,"same sampling range");
                spans.Add(duration);
            }
            Check(spans.Count==61,"all sip lengths available to every adult");
        }
        Check(ActivityCadence.MinimumActivity(0,.1f)>.66f && ActivityCadence.MinimumActivity(1,.1f)>.88f &&
            ActivityCadence.MinimumActivity(1,2.4f)==2.4f && ActivityCadence.MinimumActivity(4,.3f)==.3f,
            "food arrives before an incident but later scheduled responses are preserved");
        var from = new Vector3(4.9f,1.685f,-23.95f);
        var to = new Vector3(-3,1.5f,-15);
        var south = new Vector2(.45f,-13.70f);
        var north = new Vector2(0,-4.55f);
        foreach (int scene in new [] { 0,1,2,3,4 })
        {
            bool printed = scene is 1 or 4;
            Check(IncidentWindow.Screened(scene,from,to)==printed &&
                IncidentWindow.Screened(scene,to,from)==printed,"opaque sign in both directions");
            Check(!IncidentWindow.Screened(scene,from,from-.5f*Vector3.UnitZ) &&
                !IncidentWindow.Screened(scene,from+Vector3.UnitY,to+Vector3.UnitY) &&
                !IncidentWindow.Screened(scene,from-Vector3.UnitY,to-Vector3.UnitY),"no phantom occluder");
            for(int option=0;option<2;option++)
            {
                var subject=option==0?to:new Vector3(3,1.42f,-21);
                for(float eye=1.2f;eye<=1.96f;eye+=.05f)
                {
                    var scan=new Vector3(south.X,eye,south.Y);
                    Check(!IncidentWindow.Screened(scene,scan,subject),"approach around opaque sign");
                    Check((subject-scan).LengthSquared()<=81,"southern scan in range");
                }
            }

            var walk=new OrientationWalk();
            for (int n=0;n<50;n++)
                Check(walk.Step(scene,new Vector2(4.9f,-23.95f),Vector2.UnitY,.08f).Length==0,"ordinary first look");
            string message="";
            for(int n=0;n<30;n++) message=walk.Step(scene,new Vector2(4.9f,-23.95f),Vector2.UnitY,.1f);
            Check(message.Contains("to your left") && !walk.AtStop, "relative direction into open aisle");
            Check(walk.Step(scene,new Vector2(1.40f,-22.6f),Vector2.UnitY,.05f).Contains("ahead") &&
                walk.Leg==1,"long aisle");
            walk.Step(scene,new Vector2(1.40f,-15.5f),Vector2.UnitY,.05f);
            Check(walk.Leg==2,"southern overlook");
            for(int loop=0;loop<3;++loop)
            {
                for(int n=0;n<38;n++) message=walk.Step(scene,south,-Vector2.UnitY,.08f);
                Check(walk.AtStop && message.Contains("entrance"),"look back at entrance");
                for(int n=0;n<18;n++) message=walk.Step(scene,south,-Vector2.UnitY,.08f);
                Check(!walk.AtStop && walk.Leg==3 && message.Contains("behind you"),"scan other side on foot");
                for(int n=0;n<55;n++) walk.Step(scene,north,Vector2.UnitY,.08f);
                Check(!walk.AtStop && walk.Leg==2,"open-ended route when a visitor walks quickly");
            }
            for(int n=0;n<125;n++) walk.Step(scene,south,Vector2.UnitY,.1f);
            Check(walk.Leg==3,"orientation stop never locks travel");
        }

        foreach (int rate in new[] { 10, 15, 30, 60, 72, 90, 120, 144 })
        foreach (bool seen in new[] { false,true })
        foreach (bool needsSight in new[] { false,true })
        {
            var window = new IncidentWindow();
            float dt = 1f/rate;
            for (int n=0;n<rate;n++)
            {
                Check(!window.Advance(dt,81.01f,false,needsSight,seen),"never activate across far wing");
                Check(!window.Advance(dt,28,true,needsSight,seen),"controls, microphone and travel are private");
            }
            Check(!window.Advance(12,36,false,needsSight,seen),"one slow frame cannot open an incident");
            Check(!window.Advance(0,36,false,needsSight,true),"no time while paused");
            int first=-1;
            for(int n=1;n<=rate;++n)
                if(window.Advance(dt,81,false,needsSight,seen)) {first=n;break;}
            if (needsSight && !seen) Check(first<0,"muted certification and training require a view");
            else Check(first>=3 && first*dt>=.149f && first*dt<=.31f,"stable nearby look or sound");
            Check(!window.Advance(dt,float.NaN,false,false,true),"invalid target");
            Check(!window.Advance(dt,2,true,false,true),"block an existing look");
            Check(!window.Advance(dt,2,false,false,true),"reacquire after interruption");
        }
    }
}
