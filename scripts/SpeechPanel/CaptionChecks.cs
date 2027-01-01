using System;
using UnityEngine;

namespace First180.Practice
{
    public sealed partial class RoomTalk
    {
        readonly SpatialPanel board=new();
        readonly RookInstructor robot=new();
        readonly Vector3[] first=new Vector3[16],second=new Vector3[16];
        int poses,upper,same,checks,eyes,travel;
        float gap=float.PositiveInfinity,maxAngle;
        RectTransform surface=>subtitles.root;
        bool visible=>subtitles!=null && surface.gameObject.activeSelf;

        void Need(bool ok,string what)
        {
            checks++;
            if (!ok) throw new Exception(what);
        }

        // Independent of the runtime's conservative bounds. Clip the actual
        // card polygon against a cone from each eye through the caption edges,
        // then integrate that polygon on the caption plane.
        float Overlap(RectTransform card,float lateral)
        {
            if (!card) return 0;
            float w=surface.width*surface.scale*.5f,h=surface.height*surface.scale*.5f;
            float distance=Vector3.Dot(surface.position-eye.position,surface.forward);
            var origin=eye.position+surface.right*lateral;
            var inverse=Quaternion.Inverse(surface.rotation);
            var seat=inverse*(surface.position-origin);
            var src=first;
            var dst=second;
            card.GetWorldCorners(src);
            for(int i=0;i<4;i++) src[i]=inverse*(src[i]-origin);
            int count=4;
            for(int k=0;k<5;k++)
            {
                Vector3 a=src[count-1];
                float da=Side(a,k);
                int used=0;
                for(int i=0;i<count;i++)
                {
                    Vector3 b=src[i];
                    float db=Side(b,k);
                    if ((da>0)!=(db>0)) dst[used++]=a+(b-a)*(da/(da-db));
                    if (db>0) dst[used++]=b;
                    a=b; da=db;
                }
                if (used<3) return 0;
                (dst,src)=(src,dst);
                count=used;
            }
            float twice=0;
            for(int i=0;i<count;i++)
            {
                var a=src[i];
                var b=src[(i+1)%count];
                twice+=(a.x*b.y-a.y*b.x)/(a.z*b.z);
            }
            return 100*Mathf.Abs(twice)*distance*distance/(8*w*h);
            float Side(Vector3 p,int face)=>face switch
            {
                0 => p.z-.05f,
                1 => p.x*distance+(w-seat.x)*p.z,
                2 => -p.x*distance+(w+seat.x)*p.z,
                3 => p.y*distance+(h-seat.y)*p.z,
                _ => -p.y*distance+(h+seat.y)*p.z
            };
        }

        void Clear()
        {
            Need(visible && line.text.Length>0 && speaker.text.Length>0,"missing transcript");
            var at=eye.InverseTransformPoint(surface.position);
            Need(Mathf.Abs(at.z-1.51f)<.0001f && Mathf.Abs(at.x)<.781f && Mathf.Abs(at.y)<.921f,
                "caption left the permitted reading envelope");
            float centre=Mathf.Abs(at.y)-surface.scale*surface.height*.5f;
            gap=Mathf.Min(gap,centre);
            maxAngle=Mathf.Max(maxAngle,Mathf.Atan2(new Vector3(at.x,at.y,0).magnitude,at.z)*Mathf.Rad2Deg);
            Need(centre>.338f,"aiming centre obscured");
            for(int i=-1;i<=1;i+=2)
            {
                var a=Overlap(board.CaptionObstacle,i*.039f);
                var b=Overlap(robot.CaptionObstacle,i*.039f);
                if (!(a<=.001f && b<=.001f))
                    throw new Exception($"Projected overlap at pose {poses} eye {i}, panel {a:F2}% ROOK {b:F2}%");
                eyes++;
            }
        }

        void Trace()
        {
            eye.position=Vector3.up*1.65f;
            RefreshTranscript();
            Need(visible && surface.width==744 && surface.height==152 && surface.scale==.00134f,"caption dimensions");
            var start=surface.position;
            board.Set(876); // Board comes back after a line already started.
            RefreshTranscript();
            Need(surface.position!=start,"no layout on delayed panel");
            Clear();
            // Compare the previous pose using the same real panel and clipping algorithm.
            foreach(var (pitch,yaw,expected) in new[]{(0,0,8.2f),(6,0,22.9f),(6,12,55.8f)})
            {
                eye.rotation=Quaternion.Euler(-pitch,yaw,0);
                surface.SetPositionAndRotation(eye.TransformPoint(new Vector3(0,-.474f,1.51f)),eye.rotation);
                float before=Overlap(board.CaptionObstacle,0);
                Need(Mathf.Abs(before-expected)<.25f,"previous overlap no longer reproduced");
                Speaker="Observer "+yaw+" "+pitch;
                RefreshTranscript();
                Clear();
                Console.WriteLine($"Pitch {pitch}, yaw {yaw}   before {before:F2}%   after {Overlap(board.CaptionObstacle,0):F2}%");
            }
            var hold=surface.position;
            var facing=surface.forward;
            int reads=board.card.root.reads;
            for(int j=-40;j<=40;j++)
            {
                eye.rotation=Quaternion.Euler(j,j*.5f,j*.15f);
                RefreshTranscript();
                Need(surface.position==hold && facing==surface.forward,"caption follows the user");
            }
            Need(reads==board.card.root.reads,"unchanged card reprojected every frame");
            board.Set(0);
            RefreshTranscript();
            Need(surface.position==hold,"folding displaced caption");
            board.Set(876);
            RefreshTranscript();
            Clear();
            eye.rotation=Quaternion.Euler(-17,30,0);
            board.Recenter();
            robot.Set(192);
            RefreshTranscript();
            Clear();
            ControlsOpen=true;
            RefreshTranscript();
            Need(!visible && menu.root.gameObject.activeSelf,"conversation double display");
            CloseControls();
            RefreshTranscript();
            Clear();
            Status="Waiting";
            RefreshTranscript();
            Need(line.text==Status && speaker.text=="PULSE","status precedence");
            Status="";
            RefreshTranscript();
            Need(line.text==Caption && speaker.text==Speaker,"return to words");
            VRInteractionManager.Active=false;
            RefreshTranscript();
            Need(!visible,"stale desktop caption");
            VRInteractionManager.Active=true;
            CaptionsVisible=false;
            room.EmergencyActive=true;
            session.captions=false;
            session.CanHearIncident=false;
            for(room.scenarioId=0;room.scenarioId<5;room.scenarioId++)
            {
                room.elapsed=0;
                RefreshTranscript();
                Need(visible && speaker.text=="Nearby sound","muted fallback");
                room.elapsed=2.61f;
                RefreshTranscript();
                Need(!visible,"expired incident caption");
            }
            room.scenarioId=0;
            CaptionsVisible=true;
        }

        void Travel(float height)
        {
            board.Set(0);
            robot.Set(0);
            eye.position=new Vector3(1,height,1);
            foreach(int pitch in new[]{0,25,55,90})
            {
                eye.rotation=Quaternion.Euler(pitch,23,0);
                session.landingPreview=true;
                RefreshTranscript();
                var hold=surface.position;
                var facing=surface.forward;
                surface.GetWorldCorners(first);
                for(int i=0;i<4;i++)
                    Need(first[i].y>height+.29f && float.IsFinite(first[i].x) && float.IsFinite(first[i].z),"floor interference");
                for(int j=0;j<90;j++)
                {
                    eye.rotation=Quaternion.Euler(35+j*.35f,10+j*.4f,0);
                    if (j==40) Caption+=".";
                    RefreshTranscript();
                    Need(visible && surface.position==hold && surface.forward==facing && line.text==Caption,
                        "preview captions moved or froze");
                }
                eye.position+=new Vector3(2,0,3);
                session.landingPreview=false;
                board.Set(876);
                RefreshTranscript();
                Clear();
                Need(surface.position!=hold,"caption stayed behind after travel");
                board.Set(0);
                travel++;
            }
        }

        // The board is deliberately world-locked. At arm's length its
        // footprint can fill the reading envelope. Measure those limits
        // separately and exercise the actual recenter method used by B/Y.
        void Crossings()
        {
            var home=Vector3.up*1.20f;
            foreach(var shift in new[]{new Vector3(.3f,.2f,.55f),new Vector3(.3f,.1f,.8f),new Vector3(.4f,.3f,1.15f)})
            {
                int count=0,overlaps=0,recalled=0;
                float worst=0f;
                eye.position=home;
                eye.rotation=Quaternion.identity;
                board.Set(876);
                robot.Set(192);
                eye.position=home+shift;
                for(int pitch=-45;pitch<=75;pitch+=5)
                for(int yaw=-180;yaw<=180;yaw+=5)
                for(int roll=-8;roll<=8;roll+=8)
                {
                    eye.rotation=Quaternion.Euler(-pitch,yaw,roll);
                    Caption=(count++&1)==0?"C":"D";
                    RefreshTranscript();
                    var seat=eye.InverseTransformPoint(surface.position);
                    float angle=Mathf.Atan2(new Vector3(seat.x,seat.y,0).magnitude,seat.z)*Mathf.Rad2Deg;
                    Need(angle<40,"fallback out of reading envelope");
                    int before=overlaps;
                    for(int k=-1;k<=1;k+=2)
                    {
                        float blocked=Overlap(board.CaptionObstacle,.039f*k)+Overlap(robot.CaptionObstacle,.039f*k);
                        Need(float.IsFinite(blocked),"invalid clipping result");
                        if (blocked<=.001f) continue;
                        overlaps++;
                        worst=Mathf.Max(worst,blocked);
                    }
                    if (before==overlaps) continue;
                    var origin=board.content.position;
                    var rotation=board.content.rotation;
                    var instructor=robot.card.position;
                    var turn=robot.card.rotation;
                    board.Recenter();
                    robot.Set(192);
                    RefreshTranscript();
                    Clear();
                    recalled++;
                    board.content.SetPositionAndRotation(origin,rotation);
                    robot.card.SetPositionAndRotation(instructor,turn);
                }
                Console.WriteLine($"Crossing {shift.z:F2} m   {overlaps}/{count*2} eyes with overlap   upper bound {worst:F2}%   cleared {recalled} poses by recall");
                Need(overlaps==0,"unexpected turning coverage");
                eye.rotation=Quaternion.Euler(5,28,0);
                board.Recenter();
                robot.Set(192);
                RefreshTranscript();
                Clear();
            }
        }

        void Sweep(float height)
        {
            var home=new Vector3(-4.5f,height,2.25f);
            // Arrival variants, assessment receipt, training debrief and active care.
            foreach(int panel in new[]{0,472,558,566,652,600,700,876})
            foreach(int lesson in new[]{0,134,192})
            {
                eye.position=home;
                eye.rotation=Quaternion.identity;
                board.Set(panel);
                robot.Set(lesson);
                foreach(var offset in new[]{Vector3.zero,new Vector3(.20f,.15f,.35f),new Vector3(-.20f,0,.35f)})
                for(int pitch=-30;pitch<=45;pitch+=3)
                for(int yaw=-60;yaw<=60;yaw+=3)
                for(int roll=-8;roll<=8;roll+=8)
                {
                    eye.position=home+offset;
                    eye.rotation=Quaternion.Euler(-pitch,yaw,roll);
                    Caption=(poses&1)==0?"A":"B";
                    RefreshTranscript();
                    Clear();
                    var point=eye.InverseTransformPoint(surface.position);
                    if (point.y>0) upper++;
                    if (Mathf.Abs(point.x)<.0001f && Mathf.Abs(point.y+.474f)<.0001f) same++;
                    poses++;
                }
            }
        }

        void Test()
        {
            Camera.main=new Camera();
            eye=Camera.main.transform;
            transform.parts.Add(board);
            transform.parts.Add(robot);
            robot.Set(0);
            Trace();
            Crossings();
            var options=new PracticeOptions();
            for(int i=0;i<5;i++)
            {
                options.Restore(Choice.EyeHeight,i);
                Travel(options.EyeHeight);
                Sweep(options.EyeHeight);
            }
            Need(poses==1151280 && travel==20,"incomplete geometry sweep");
            Console.WriteLine($"PASS {poses} poses, {eyes} stereo eye checks, {travel} travel returns, {checks} assertions");
            Console.WriteLine($"Home {same}, lower shift {poses-same-upper}, upper {upper}, centre gap ≥ {gap:F3} m, max centre angle {maxAngle:F1} degrees");
        }
        static void Main()=>new RoomTalk().Test();
    }
}
