using System;

namespace First180.Practice
{
    // Short, original nonverbal stand-ins for testing interaction timing.
    // No voice, stinger, room conversation or music is synthesized here.
    internal static class RehearsalFoley
    {
        internal const int Rate = 22050;
        const float Turn = 2f*MathF.PI;
        enum Surface { Cloth, Paper, Metal, Cup, Tap, Click, Slosh, Velcro, Motor,
            Steam, Wind, Electrical, Fire, Foot, Sliding, Thud, Button, Connect, Back, Good, Retry, Sweep }

        static Surface Type(string key) => key switch
        {
            "footstep" => Surface.Foot,
            "book_leaf" or "parcel.paper_lift" or "parcel.paper_seat" or "cafe_ticket_tear" or
                "dining.paper" or "band.mark" => Surface.Paper,
            "dining.plate" or "dining.rim" or "dining.stack" or "cafe_cup_lift" => Surface.Cup,
            "boiler_tick" or "workshop.spanner_floor" or "workshop.bracket_lift" or
                "workshop.bracket_seat" or "parcel.bridge" or "trail.cup_rattle" => Surface.Metal,
            "care.back" or "care.thrust" or "care.pad" or "kit.arrive" or "kit.return" or
                "recovery.table" or "trail.mitten_snow" or "recovery.place" => Surface.Thud,
            "trainer.activate" or "trainer.guard" or "trainer.cap" or "band.buckle" or
                "band.lock" or "workshop.contact_trip" or "kit.latch" or "trail.peak_reset" or
                "recovery.open" or "recovery.close" or "cafe_ticket_press" => Surface.Click,
            "pocket.zip" or "band.strap" or "recovery.seal" => Surface.Velcro,
            "kit.open" or "kit.close" or "timber_flex" or "dining.slide" or "parcel.casters" => Surface.Sliding,
            "dining.lift" or "tool.pickup" or "tool.return" or "kit.lift" => Surface.Tap,
            "window_road" or "pine_sway" or "ropeway_roll" or "snow_sift" => Surface.Wind,
            "belt_motor" or "fan_blades" => Surface.Motor,
            "unit_idle" => Surface.Electrical,
            "stove_ember" => Surface.Fire,
            "cafe_espresso_pull" or "vent_soft" => Surface.Steam,
            "cafe_coffee_splash" or "recovery.cool" => Surface.Slosh,
            "phone_key" or "select" or "parcel.reader" => Surface.Button,
            "phone_connect" => Surface.Connect,
            "back" => Surface.Back, "transition" => Surface.Sweep,
            "training_success" => Surface.Good, "training_retry" => Surface.Retry,
            _ => Surface.Cloth
        };

        internal static bool Supports(CueSpec cue) => !string.IsNullOrEmpty(cue.key) &&
            !cue.RecordingOnly && !cue.key.StartsWith("incident_",StringComparison.Ordinal) &&
            !cue.key.StartsWith("room_",StringComparison.Ordinal) &&
            !cue.key.StartsWith("breath_",StringComparison.Ordinal) && cue.key!="heartbeat";

        internal static float[] Samples(CueSpec cue)
        {
            if (!Supports(cue)) return Array.Empty<float>();
            Surface kind=Type(cue.key);
            uint seed=331;
            foreach(char c in cue.key) seed=unchecked(seed*31u+c);
            float tune=.91f+(seed%97)*.0017f;
            var data=new float[(int)(Rate*(cue.loop?5.4f:Math.Min(cue.seconds,4f)))];
            float slow=0, mid=0, pitch=0, pop=0, phase=0, peak=0;
            for (int i=0;i<data.Length;i++)
            {
                float t=i/(float)Rate;
                float u=i/(float)(data.Length-1);
                seed=unchecked(seed*1664525u+1013904223u);
                float n=(seed>>8)*(2f/16777215f)-1f;
                slow+=.046f*(n-slow);
                mid+=.46f*(n-mid);
                float hiss=n-mid;
                float lift=MathF.Sin(MathF.PI*u);
                float attack=MathF.Exp(-6.9f*u);
                float tiny=MathF.Exp(-28f*u);
                float f=t*tune*Turn;
                float tone=kind switch
                {
                    Surface.Paper => lift*(.46f+hiss*.12f)*(.64f*mid+.36f*hiss)*
                        (.80f+.2f*MathF.Sin(43*f+slow)),
                    Surface.Metal => attack*(.5f*MathF.Sin(1773*f)+.29f*MathF.Sin(2432*f)+.17f*MathF.Sin(492*f))
                        +.6f*tiny*n,
                    Surface.Cup => attack*(.71f*MathF.Sin(982*f)+.19f*MathF.Sin(2363*f))+.48f*tiny*hiss,
                    Surface.Tap => tiny*.5f*n+attack*(.58f*MathF.Sin(308*f)+.48f*mid),
                    Surface.Click => (tiny+.58f*MathF.Exp(-57*MathF.Abs(u-.32f)))*(.8f*n+.45f*MathF.Sin(1530*f)),
                    Surface.Slosh => lift*(.38f*mid+slow+.12f*MathF.Sin(f*(655+u*380))),
                    Surface.Velcro => lift*(.24f+.72f*MathF.Abs(MathF.Sin(f*(42+u*22))))*(hiss+.61f*mid),
                    Surface.Motor => (.45f+.25f*MathF.Sin(f*3.4f))*(.22f*mid+slow)+.13f*MathF.Sin(78*f),
                    Surface.Steam => (.15f*mid+.8f*slow+.15f*hiss)*(.71f+.22f*MathF.Sin(f*.41f)),
                    Surface.Wind => (slow+.056f*mid)*(.75f+.25f*MathF.Sin(f*.51f)),
                    Surface.Electrical => slow+.10f*MathF.Sin(f*118)+.055f*MathF.Sin(f*238),
                    Surface.Foot => (.68f*slow+.25f*mid+.20f*MathF.Sin(f*(84-24*u)))*
                        (attack+.52f*MathF.Exp(-16*MathF.Abs(u-.44f))),
                    Surface.Sliding => lift*(.45f*mid+.59f*slow+.086f*MathF.Sin(f*(307+61*u))),
                    Surface.Thud => attack*(.57f*MathF.Sin(f*(129-49*u))+.80f*slow)+.26f*tiny*mid,
                    Surface.Button => attack*(.44f*MathF.Sin(f*716)+.25f*mid),
                    Surface.Back => attack*(.42f*MathF.Sin(f*407)+.16f*mid),
                    Surface.Good => lift*attack*MathF.Sin(f*(616+170*u)),
                    Surface.Retry => lift*attack*MathF.Sin(f*(359-105*u)),
                    Surface.Connect => lift*attack*MathF.Sin(f*624),
                    Surface.Sweep => lift*lift*(slow+.13f*mid),
                    _ => (slow+.32f*mid+.055f*hiss)*(.78f+.20f*MathF.Sin(f*3.1f))
                };
                if (kind==Surface.Fire)
                {
                    if (n>.9996f) { pop=.32f; pitch=1330+430*mid; }
                    phase+=pitch*Turn/Rate;
                    tone=slow*.33f+pop*MathF.Sin(phase);
                    pop*=.987f;
                }
                else if (!cue.loop && kind==Surface.Cloth) tone*=lift;
                float fade=cue.loop?.086f:.0022f;
                float edge=MathF.Min(1,MathF.Min(i,data.Length-1-i)/(Rate*fade));
                float sample=tone*edge;
                data[i]=sample;
                peak=MathF.Max(peak,MathF.Abs(sample));
            }
            // Only the temporary clip is levelled. Never rewrite a team's take.
            float gain=.76f/MathF.Max(.001f,peak);
            for (int i=0;i<data.Length;i++) data[i]*=gain;
            return data;
        }
    }
}
