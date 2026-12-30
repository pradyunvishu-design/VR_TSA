using UnityEngine;
using static First180.Practice.TakeAction;
using Point=System.Numerics.Vector3;

namespace First180.Practice
{
    // Built only for a flat, opt-in rehearsal. The owner checks XR state before
    // each frame. This class never moves the player root, a controller or a patient.
    internal sealed partial class RecordingView : ITakeView
    {
        readonly Camera lens;
        readonly PracticeRoom room;
        readonly TreatmentManager care;
        readonly Transform person;
        Vector3 focus,stance;
        string procedure;
        bool faceSet;
        public Ray Aim { get; private set; }
        internal string Shot { get; private set; }

        internal RecordingView(Camera lens,PracticeRoom room,TreatmentManager care)
        {
            this.lens=lens;
            this.room=room;
            this.care=care;
            if (room && room.patients!=null && room.patients.Length>0 && room.patients[0])
            {
                person=room.patients[0].transform;
            }
        }

        static Vector3 World(Point v)=>new(v.X,v.Y,v.Z);

        bool AimAt(Vector3 origin,Vector3 subject)
        {
            var direction=subject-origin;
            if (!(direction.sqrMagnitude>.0025f) || !float.IsFinite(direction.sqrMagnitude)) return false;
            Aim=new Ray(origin,direction.normalized);
            return true;
        }

        bool Position(string name,Vector3 eye,Vector3 look,float fov)
        {
            if (!lens || VRInteractionManager.Active || lens.stereoEnabled ||
                !AimAt(eye,look) || Mathf.Abs(Aim.direction.y)>.996f) return false;
            lens.transform.SetPositionAndRotation(eye,Quaternion.LookRotation(Aim.direction,Vector3.up));
            lens.fieldOfView=fov;
            Shot=name;
            return true;
        }

        Vector3 Front
        {
            get
            {
                var actor=room.CastStage ? room.CastStage.ActorFor(person) : null;
                Vector3 raw=actor ? actor.Facing : -person.forward;
                var flat=Vector3.ProjectOnPlane(raw,Vector3.up);
                return flat.sqrMagnitude>.01f ? flat.normalized : Vector3.back;
            }
        }

        internal bool Establish(RecordingPart part,double local)
        {
            if (RecordingShots.Sample(part,local,out var frame))
                return Position(frame.id,World(frame.eye),World(frame.look),frame.fov);
            if (part.kind==RecordingKind.Results)
                return Position("results",new(.06f,1.62f,-6.8f),new(.02f,3.23f,3.68f),58);
            if (!person || !care) return false;
            // A late arrival or the four full-length preparation cases wait for
            // the actual arrival and for the normal sight or sound opportunity.
            var lead=person.position;
            var front=Front;
            var near=front*1.45f+Vector3.Cross(Vector3.up,front)*.20f+Vector3.up*1.49f;
            // The longer offset crosses the dispatch cart at the south mark.
            var offset=part.place==2 ? near : front*2.35f+Vector3.up*1.52f;
            return Position("arrival",lead+offset,lead+Vector3.up*1.19f,54);
        }

        bool Face(bool reset)
        {
            if (reset || !faceSet)
            {
                var front=Front;
                stance=person.position+front*1.45f+Vector3.Cross(Vector3.up,front)*.20f+Vector3.up*1.49f;
                focus=Vector3.Lerp(care.ReferencePoint(0,CheckArea.Chest),care.ReferencePoint(0,CheckArea.Face),.36f);
                faceSet=true;
                procedure=null;
            }
            return Position("assessment",stance,focus,53);
        }

        public bool Frame(TakeCue cue,TreatmentTarget site,bool first,float delta)
        {
            if (!lens || !care || !person || VRInteractionManager.Active || lens.stereoEnabled) return false;
            switch(cue.action)
            {
                case Sweep:
                    if (!Face(false) || !room.SurroundingsVisible) return false;
                    Aim=new Ray(stance,Quaternion.Euler(0,cue.key*21f,0)*Aim.direction);
                    return true;
                case Observe:
                    if (!Face(false)) return false;
                    return AimAt(stance,care.ReferencePoint(0,(CheckArea)cue.key));
                case Unzip:
                    return !first || FramePouch(false);
                case Take:
                    if (!first) return true;
                    if (cue.item=="epinephrine") return FramePouch(true);
                    if (cue.item is "backblows" or "thrusts") return Procedure(cue,site,true);
                    return FindStock(cue.item);
                case AtSite:
                case Correction:
                case ContactFrame:
                    return Procedure(cue,site,false);
                case PutBack:
                    return true;
                case Reassess:
                    return Face(first);
                default:
                    return Face(false);
            }
        }

        bool Procedure(TakeCue cue,TreatmentTarget site,bool reset)
        {
            if (cue.item=="preserve") return AtTable(cue);
            if (!site) return false;
            Vector3 target=site.transform.position;
            if (reset || procedure!=cue.item)
            {
                var front=Front;
                var right=Vector3.Cross(Vector3.up,front);
                // Keep the shot still while the diner bends and the hands move.
                // Only the pointing ray tracks the contact, as with a mouse.
                if (cue.item is "backblows" or "thrusts")
                {
                    bool abdominal=cue.item=="thrusts";
                    // Stay on the same side across the cut. A straight rear
                    // view hides the entire fist behind the bending torso.
                    stance=person.position-.47f*front-(abdominal?.90f:.78f)*right+
                        Vector3.up*(abdominal?1.22f:1.52f);
                    focus=person.position+Vector3.up*(abdominal?1.08f:1.21f);
                }
                else
                {
                    Vector3 normal=care.Outward(site);
                    var flat=Vector3.ProjectOnPlane(normal,Vector3.up);
                    flat=flat.sqrMagnitude>.05f ? flat.normalized : front;
                    float rise=cue.item=="epinephrine"?.58f:.34f;
                    float reach=.98f;
                    if (cue.item=="tourniquet" && room.CastStage)
                    {
                        var worker=room.CastStage.ActorFor(person);
                        if (worker)
                        {
                            var band=Vector3.ProjectOnPlane(worker.BandNormal,Vector3.up);
                            if (float.IsFinite(band.sqrMagnitude) && band.sqrMagnitude>.05f)
                            {
                                flat=band.normalized;
                                reach=.76f;
                                rise=.42f;
                            }
                        }
                    }
                    stance=target+flat*reach+Vector3.up*rise;
                    focus=target+Vector3.up*.035f;
                }
                procedure=cue.item;
                faceSet=false;
            }
            return Position(cue.item,stance,focus,56) && AimAt(stance,target);
        }
    }
}
