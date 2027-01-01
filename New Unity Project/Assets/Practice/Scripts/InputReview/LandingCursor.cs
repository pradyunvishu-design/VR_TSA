using UnityEngine;
using UnityEngine.Rendering;
using Point=System.Numerics.Vector3;

namespace First180.Practice
{
    // Uses the same CharacterController and head offset as ordinary movement.
    // Scene queries are performed only during a thumbstick hold or its release.
    internal sealed class LandingCursor
    {
        const int Segments=40;
        const float Range=8f;
        readonly PracticeRoom room;
        readonly Camera eye;
        readonly CharacterController body;
        readonly RaycastHit[] hits=new RaycastHit[18];
        readonly Collider[] space=new Collider[48];
        LandingHold hold;
        Material ink;
        LineRenderer ring;

        internal LandingCursor(PracticeRoom room,Camera eye,CharacterController body)
        {
            this.room=room;
            this.eye=eye;
            this.body=body;
        }

        // Only the player capsule is transparent to these casts. A saturated
        // buffer is treated as blocked, regardless of the order Unity returns.
        bool First(Vector3 start,Vector3 direction,float distance,out RaycastHit hit)
        {
            hit=default;
            int count=Physics.RaycastNonAlloc(start,direction,hits,distance,~0,QueryTriggerInteraction.Ignore);
            if (count==hits.Length) return false;
            for (int i=0;i<count;++i)
            {
                if (!hits[i].collider || hits[i].collider==body) continue;
                if (!hit.collider || hits[i].distance<hit.distance) hit=hits[i];
            }
            return true;
        }

        bool Clear(Vector3 start,Vector3 end)
        {
            Vector3 delta=end-start;
            float length=delta.magnitude;
            return length<=.015f || First(start,delta/length,length-.01f,out var hit) && !hit.collider;
        }

        bool Floor(RaycastHit hit)
        {
            var point=hit.point;
            return hit.collider && hit.normal.y>.90f &&
                LandingPolicy.Allows(room.scenarioId,hit.collider.name,new Point(point.x,point.y,point.z),room.court != null);
        }

        bool Supported(Vector3 point,float radius)
        {
            for (int i=0;i<8;++i)
            {
                float angle=i*(Mathf.PI*.25f);
                var above=point+new Vector3(Mathf.Cos(angle)*radius,.14f,Mathf.Sin(angle)*radius);
                if (!First(above,Vector3.down,.26f,out var support) || !Floor(support) ||
                    Mathf.Abs(support.point.y-point.y)>.095f) return false;
            }
            return true;
        }

        bool Fits(Vector3 point)
        {
            float radius=Mathf.Max(.25f,body.radius);
            if (!LandingPolicy.ExhibitsClear(room.scenarioId,new Point(point.x,point.y,point.z),radius)) return false;
            // Gallery visitors have no physical colliders. Moving actors can
            // also have a newer pose than the last physics synchronization.
            if (room.CastStage)
            {
                var people=room.CastStage.Actors;
                float spaceNeeded=radius+.275f;
                for(int i=0;i<people.Count;++i)
                {
                    var actor=people[i];
                    if (!actor || !actor.Anchor || !actor.gameObject.activeInHierarchy) continue;
                    Vector3 delta=actor.Anchor.position-point;
                    if (delta.y<2.2f && delta.y>-1.85f &&
                        delta.x*delta.x+delta.z*delta.z<spaceNeeded*spaceNeeded) return false;
                }
            }
            var bottom=point+Vector3.up*(radius+.024f);
            var top=point+Vector3.up*(Mathf.Max(body.height,eye.transform.localPosition.y+.12f)-radius+.025f);
            int count=Physics.OverlapCapsuleNonAlloc(bottom,top,radius,space,~0,QueryTriggerInteraction.Collide);
            if (count==space.Length) return false;
            for(int i=0;i<count;i++)
            {
                var item=space[i];
                if (!item || item==body) continue;
                if (!item.isTrigger || item.GetComponentInParent<PracticePatient>() ||
                    item.GetComponentInParent<CrowdBystander>() || item.GetComponentInParent<PracticePortal>())
                    return false;
            }
            return Supported(point,radius*.84f);
        }

        // Road tarmac and painted stripes sit up to 38 mm above its flat collider.
        // Move only the visual plane. The landing feet always use the hit point.
        float PreviewLift(Vector3 point) => room.scenarioId==2 ? .053f :
            room.scenarioId==4 && Mathf.Abs(point.z+23.471f)<.34f ? .056f : .017f;

        bool Valid(Vector3 start,RaycastHit hit)
        {
            var point=hit.point;
            var view=eye.transform.position;
            float x=view.x-point.x, z=view.z-point.z;
            return Floor(hit) && x*x+z*z>.42f*.42f && (view-point).sqrMagnitude<=(Range+1f)*(Range+1f)
                && Vector3.Dot(eye.transform.forward,(point-view).normalized)>.766f
                && Clear(view,start) && Clear(view,point+hit.normal*PreviewLift(point)) && Fits(point);
        }

        internal bool Show(Transform grip,LineRenderer pointer,bool release)
        {
            var from=grip.position;
            bool seen=First(from,grip.forward,Range,out var hit) && hit.collider;
            var target=seen?hit.point:from+grip.forward*Range;
            bool valid=seen && Valid(from,hit);
            bool commit=hold.Sample(valid,new Point(target.x,target.y,target.z),Time.deltaTime,release);
            if (release)
            {
                if (!commit || !ring || !ring.enabled || !body.enabled) { Cancel(); return false; }
                // Recheck the position shown to the user, not just this frame's ray.
                var approved=new Vector3(hold.Target.X,hold.Target.Y,hold.Target.Z);
                var delta=approved-from;
                Cancel();
                if (delta.sqrMagnitude>Range*Range || !First(from,delta.normalized,delta.magnitude+.05f,out var last) ||
                    !Valid(from,last) || (last.point-approved).sqrMagnitude>.015f*.015f) return false;
                var rig=body.transform;
                var foot=eye.transform.position;
                var shift=new Vector3(last.point.x-foot.x,last.point.y+.024f-rig.position.y,last.point.z-foot.z);
                body.enabled=false;
                try { rig.position+=shift; }
                finally { body.enabled=true; }
                return true;
            }
            if (!seen) { if (ring) ring.enabled=false; return false; }
            if (!ring) Create();
            if (!ring) { hold=default; return false; }
            var shown=valid ? new Vector3(hold.Target.X,hold.Target.Y,hold.Target.Z) : target;
            pointer.SetPosition(1,shown);
            Paint(shown,hit.normal,valid);
            return false;
        }

        void Create()
        {
            var shader=Resources.Load<Shader>("PracticePanelSurface");
            if (!shader || !shader.isSupported) return;
            ink=new Material(shader){name="PULSE | destination"};
            ring=new GameObject("Teleport preview").AddComponent<LineRenderer>();
            ring.transform.SetParent(room.transform,false);
            ring.sharedMaterial=ink;
            ring.shadowCastingMode=ShadowCastingMode.Off;
            ring.receiveShadows=false;
            ring.startWidth=ring.endWidth=.016f;
            ring.useWorldSpace=true;
        }

        void Paint(Vector3 centre,Vector3 normal,bool valid)
        {
            centre+=normal*PreviewLift(centre);
            ring.enabled=true;
            if (!valid)
            {
                // The crossed lines remain distinguishable without color.
                ink.color=new Color(1f,.42f,.23f);
                var a=Vector3.Cross(normal,Mathf.Abs(normal.y)>.8f?Vector3.right:Vector3.up).normalized*.091f;
                var b=Vector3.Cross(normal,a);
                ring.positionCount=5;
                ring.SetPosition(0,centre+a+b); ring.SetPosition(1,centre-a-b);
                ring.SetPosition(2,centre); ring.SetPosition(3,centre-a+b); ring.SetPosition(4,centre+a-b);
                return;
            }
            int steps=hold.Ready?Segments:Segments*3/4;
            ink.color=hold.Ready?new Color(.10f,.94f,.77f):new Color(1f,.78f,.41f);
            ring.positionCount=steps+1;
            var tangent=Vector3.Cross(normal,Vector3.right).normalized;
            var cross=Vector3.Cross(normal,tangent);
            for(int i=0;i<=steps;i++)
            {
                float angle=i*(2f*Mathf.PI/Segments);
                ring.SetPosition(i,centre+(tangent*Mathf.Sin(angle)+cross*Mathf.Cos(angle))*body.radius);
            }
        }

        internal void Cancel()
        {
            hold=default;
            if (ring) ring.enabled=false;
        }
        internal void Dispose()
        {
            Cancel();
            if (ring) Object.Destroy(ring.gameObject);
            if (ink) Object.Destroy(ink);
        }
    }
}
