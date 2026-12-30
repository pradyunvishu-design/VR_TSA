using System;
using System.Numerics;

namespace First180.Practice
{
    // These are input tolerances for the practice scene, not clinical durations.
    [Flags] internal enum CheckArea { None=0, Face=1, Chest=2, Dressing=4 }
    internal enum SurveyEvent { None, Face, Chest, Dressing, Assessed, Repeat, NeedsPermission, NeedsSurvey }

    internal sealed class VisualCheck
    {
        const float Dwell=.33f, Memory=10f, SurveyDwell=.24f;
        const float Width=.93969262f; // twenty degrees in the horizontal plane
        float sampled, last, sweep;
        int subject=-1;
        bool reviewing, ready, needsRelease;
        Vector3 first;
        CheckArea active, seen;
        internal bool Surveyed { get; private set; }
        internal CheckArea Seen => seen;
        internal float Progress => Math.Clamp(sampled/Dwell,0f,1f);

        internal void Release()
        {
            sampled=0;
            active=CheckArea.None;
            needsRelease=false;
            sweep=0;
            first=default;
        }

        internal void ChangeSubject()
        {
            Release();
            subject=-1;
            seen=CheckArea.None;
        }

        // The hand or the pointer can scan the scene. The head never has to turn.
        internal bool Sweep(Vector3 direction,float delta,bool clear)
        {
            if (Surveyed) return false;
            direction.Y=0;
            float length=direction.LengthSquared();
            if (!clear || !float.IsFinite(length) || length<.0025f || !float.IsFinite(delta) || delta<=0)
            {
                first=default;
                sweep=0;
                return false;
            }
            direction/=MathF.Sqrt(length);
            if (sweep==0) first=direction;
            sweep+=Math.Min(.1f,delta);
            if (sweep<SurveyDwell || Vector3.Dot(first,direction)>Width) return false;
            Surveyed=true;
            return true;
        }

        internal static float Aim(Vector3 origin, Vector3 direction, Vector3 centre)
        {
            float norm=direction.LengthSquared();
            if (!float.IsFinite(norm) || norm<.00001f) return float.PositiveInfinity;
            var delta=centre-origin;
            direction/=MathF.Sqrt(norm);
            float depth=Vector3.Dot(delta,direction);
            if (!(depth>=.16f && delta.LengthSquared()<=3.2f*3.2f)) return float.PositiveInfinity;
            float miss=(delta-depth*direction).LengthSquared();
            float radius=.125f+.022f*depth;
            return miss<=radius*radius ? miss : float.PositiveInfinity;
        }

        // The two observations can be made in either order. A live check is required
        // when the condition changes. An old record or a glance at a second person
        // cannot complete the current patient's follow-up.
        internal SurveyEvent Observe(int id,CheckArea area,float time,float delta,
            bool monitor,bool eligible,bool verifyDressing,bool consent)
        {
            if ((uint)id>=3 || !float.IsFinite(time) || !float.IsFinite(delta) || delta<=0)
                return SurveyEvent.None;
            if (id!=subject || reviewing!=monitor || ready!=eligible || time<last || time-last>Memory)
            {
                seen=CheckArea.None;
                sampled=0;
                active=CheckArea.None;
                subject=id;
                last=time;
                reviewing=monitor;
                ready=eligible;
            }
            if (needsRelease) return SurveyEvent.None;
            CheckArea required=CheckArea.Face|CheckArea.Chest;
            if (verifyDressing && monitor) required|=CheckArea.Dressing;
            if (area!=active)
            {
                active=area;
                sampled=0;
            }
            if (area is not (CheckArea.Face or CheckArea.Chest or CheckArea.Dressing) ||
                (required&area)==0 || (seen&area)!=0) return SurveyEvent.None;
            sampled+=Math.Min(.1f,delta);
            if (sampled+.000001f<Dwell) return SurveyEvent.None;
            last=time;
            sampled=0;
            seen|=area;
            if ((seen&required)!=required)
                return area==CheckArea.Face?SurveyEvent.Face:area==CheckArea.Chest?SurveyEvent.Chest:SurveyEvent.Dressing;
            seen=CheckArea.None;
            needsRelease=true;
            if (!monitor && !Surveyed) return SurveyEvent.NeedsSurvey;
            if (!monitor && !consent) return SurveyEvent.NeedsPermission;
            return eligible ? SurveyEvent.Assessed : SurveyEvent.Repeat;
        }
    }
}
