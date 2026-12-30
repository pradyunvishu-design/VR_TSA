using System;
using System.Collections.Generic;
using UnityEngine;
using Part=First180.Practice.RecoveryPractice.Handle;

namespace First180.Practice
{
    // Durations describe desktop button samples, not an instruction for patient care.
    // Each beat is delivered one real frame at a time, with a fresh ray to the moving
    // prop. The ray is still tested against the room, target, reach and stance.
    internal readonly struct RecordingStroke
    {
        internal readonly float seconds;
        internal readonly bool use,operate;
        internal readonly Part handle;
        internal RecordingStroke(float seconds,bool use=false,bool operate=false,Part handle=Part.None)
        {
            this.seconds=seconds;
            this.use=use;
            this.operate=operate;
            this.handle=handle;
        }

        internal bool Target(TreatmentManager care, TreatmentTarget site,out Vector3 point)
        {
            point=default;
            if (!care || !care.held) return false;
            var mark=handle==Part.None ? (site ? site.transform : null) : care.RecoveryPivot(handle);
            if (!mark) return false;
            point=mark.position;
            return true;
        }

        internal bool Sample(TreatmentManager care,TreatmentTarget site,Vector3 origin,float delta)
        {
            if (!float.IsFinite(delta) || delta<=0 || !Target(care,site,out var point)) return false;
            var ray=new Ray(origin,(point-origin).normalized);
            care.PointControls(ray,null,use,Mathf.Min(delta,.1f),operate);
            return true;
        }

        internal static IEnumerable<RecordingStroke> TrainerMistake()
        {
            yield return new(.36f,true);
            yield return new(.32f);
        }

        internal static IEnumerable<RecordingStroke> For(string item,int repeats=0)
        {
            switch (item)
            {
                case "epinephrine":
                    yield return new(.12f,false,true);
                    yield return new(.66f);
                    yield return new(3.16f,true);
                    yield return new(.72f);
                    yield return new(.18f,false,true);
                    break;
                case "backblows":
                case "thrusts":
                    if (repeats<1 || repeats>5) throw new ArgumentOutOfRangeException(nameof(repeats));
                    yield return new(.11f,false,true);
                    yield return new(.64f);
                    for (int i=0; i<repeats; ++i)
                    {
                        yield return new(.30f,true);
                        yield return new(.25f);
                    }
                    break;
                case "pressure":
                    yield return new(.76f,true);
                    yield return new(.50f,true,true);
                    break;
                case "tourniquet":
                    yield return new(.38f,true);
                    yield return new(.18f);
                    yield return new(.54f,false,true);
                    yield return new(.18f);
                    yield return new(2.18f,true);
                    yield return new(.18f);
                    yield return new(.36f,false,true);
                    yield return new(.18f);
                    yield return new(.31f,true);
                    break;
                case "preserve":
                    foreach(var part in new[] {Part.Cloth,Part.Seal,Part.Lid,Part.Parcel,Part.Bay,Part.Coolant,Part.Lid})
                    {
                        yield return new(.86f,true,false,part);
                        yield return new(.18f,false,false,part);
                    }
                    yield break;
                case "shelter":
                    yield return new(.53f,false,true);
                    yield return new(.21f);
                    yield return new(.53f,true);
                    break;
                case "protect":
                    yield return new(.46f,true);
                    yield return new(.21f);
                    yield return new(.46f,true);
                    break;
                default: throw new ArgumentException("No recording gesture for this grip.",nameof(item));
            }
            yield return new(.16f);
        }
    }
}
