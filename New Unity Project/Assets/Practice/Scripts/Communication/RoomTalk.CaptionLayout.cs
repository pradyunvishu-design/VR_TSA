using UnityEngine;

namespace First180.Practice
{
    public sealed partial class RoomTalk
    {
        const float CaptionScale=.00134f, CaptionWidth=744f, CaptionHeight=152f;
        const float HalfWidth=CaptionWidth*CaptionScale*.5f, HalfHeight=CaptionHeight*CaptionScale*.5f;
        const float Gutter=.032f;
        const float Depth=1.51f, Below=-.474f;
        readonly Vector3[] captionCorners=new Vector3[4];
        SpatialPanel captionPanel;
        RookInstructor captionCoach;
        CaptionAnchor lastPanel,lastCoach;
        bool previewCaption;

        // Captions stay in the world. A card may return a few frames after
        // conversation closes or be recalled while the same reply is playing.
        struct CaptionAnchor
        {
            RectTransform last;
            Vector3 at,normal;
            float height;

            internal bool Moved(RectTransform active)
            {
                if (!active) { last=null; return false; }
                if (last==active && (active.position-at).sqrMagnitude<.000001f &&
                    (active.forward-normal).sqrMagnitude<.000001f && active.rect.height==height) return false;
                last=active;
                at=active.position;
                normal=active.forward;
                height=active.rect.height;
                return true;
            }
        }

        void PositionCaption(bool fresh)
        {
            if (session.landingPreview)
            {
                // Keep even a new reply on the same shelf above the horizon
                // throughout the hold. The floor preview is below eye level.
                if (!previewCaption || !subtitles.root.gameObject.activeSelf)
                {
                    var flat=Vector3.ProjectOnPlane(eye.forward,Vector3.up);
                    if (flat.sqrMagnitude<.001f) flat=Vector3.Cross(eye.right,Vector3.up);
                    var yaw=Quaternion.LookRotation(flat);
                    subtitles.root.SetPositionAndRotation(eye.position+yaw*new Vector3(-.52f,.40f,Depth),yaw);
                }
                previewCaption=true;
                return;
            }
            if (fresh || previewCaption)
            {
                if (!captionPanel) captionPanel=GetComponent<SpatialPanel>();
                if (!captionCoach) captionCoach=GetComponent<RookInstructor>();
            }
            var panel=captionPanel ? captionPanel.CaptionObstacle : null;
            var coach=captionCoach ? captionCoach.CaptionObstacle : null;
            bool changed=lastPanel.Moved(panel) | lastCoach.Moved(coach);
            if (!fresh && !previewCaption && !changed) return;
            previewCaption=false;
            var origin=eye.position;
            var gaze=eye.rotation;
            var inverse=Quaternion.Inverse(gaze);
            var offset=CaptionSeat(ProjectCard(panel,origin,inverse),ProjectCard(coach,origin,inverse));
            subtitles.root.SetPositionAndRotation(origin+gaze*offset,gaze);
        }

        struct Block
        {
            internal float left,right,bottom,top;
            internal bool Covers(float x,float y) => x>left && x<right && y>bottom && y<top;
            internal float Overlap(float x,float y)
            {
                if (!Covers(x,y)) return 0f;
                float across=Mathf.Min(x+HalfWidth,right-HalfWidth)-Mathf.Max(x-HalfWidth,left+HalfWidth);
                float high=Mathf.Min(y+HalfHeight,top-HalfHeight)-Mathf.Max(y-HalfHeight,bottom+HalfHeight);
                return across*high;
            }
        }

        // Bound both eye projections on the caption plane. Grow the exclusion
        // region by half a caption plus a gutter, so only its centre needs testing.
        Block ProjectCard(RectTransform card,Vector3 origin,Quaternion inverse)
        {
            if (!card) return default;
            const float near=.05f, halfEyes=.04f;
            const float w=HalfWidth+Gutter, h=HalfHeight+Gutter;
            card.GetWorldCorners(captionCorners);
            var b=new Block { left=float.PositiveInfinity,right=float.NegativeInfinity,
                bottom=float.PositiveInfinity,top=float.NegativeInfinity };
            var previous=inverse*(captionCorners[3]-origin);
            for (int i=0;i<4;i++)
            {
                var p=inverse*(captionCorners[i]-origin);
                if ((previous.z>=near)!=(p.z>=near))
                    Include(Vector3.Lerp(previous,p,(near-previous.z)/(p.z-previous.z)));
                if (p.z>=near) Include(p);
                previous=p;
            }
            return b.left<=b.right ? b : default;

            void Include(Vector3 point)
            {
                float scale=Depth/point.z;
                float parallax=halfEyes*Mathf.Abs(1f-scale);
                b.left=Mathf.Min(b.left,point.x*scale-parallax-w);
                b.right=Mathf.Max(b.right,point.x*scale+parallax+w);
                b.bottom=Mathf.Min(b.bottom,point.y*scale-h);
                b.top=Mathf.Max(b.top,point.y*scale+h);
            }
        }

        // Test the corners of the two blocked ranges. Prefer a small shift
        // below the task, then the upper edge if both lower sides are occupied.
        static Vector3 CaptionSeat(Block panel,Block coach)
        {
            var best=new Vector3(0,Below,Depth);
            if (!panel.Covers(0,Below) && !coach.Covers(0,Below)) return best;
            float cost=float.PositiveInfinity;
            Column(0);
            Column(panel.left); Column(panel.right);
            Column(coach.left); Column(coach.right);
            if (float.IsPositiveInfinity(cost))
            {
                // A player may have walked into a parked panel. Keep the
                // caption centre within 40 degrees and minimize hidden area.
                float least=float.PositiveInfinity;
                for(int i=-2;i<=2;i++)
                    for(int j=-1;j<=1;j+=2)
                    {
                        float x=i*.39f, y=j*(Mathf.Abs(i)<2 ? 1.10f : .98f);
                        float area=panel.Overlap(x,y)+coach.Overlap(x,y);
                        if (area>least || area==least && Mathf.Abs(x)>=Mathf.Abs(best.x)) continue;
                        least=area;
                        best=new Vector3(x,y,Depth);
                    }
            }
            return best;

            void Column(float x)
            {
                if (Mathf.Abs(x)>.78f) return;
                Consider(x,Below); Consider(x,-Below);
                Consider(x,panel.bottom); Consider(x,panel.top);
                Consider(x,coach.bottom); Consider(x,coach.top);
            }

            void Consider(float x,float y)
            {
                float height=Mathf.Abs(y);
                if (height<.441f || height>.92f || panel.Covers(x,y) || coach.Covers(x,y)) return;
                float change=.8f*Mathf.Abs(x)+Mathf.Abs(height+Below)+(y>0f ? .925f : 0f);
                if (change>=cost) return;
                best=new Vector3(x,y,Depth);
                cost=change;
            }
        }
    }
}
