using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        bool galleryMenu, fieldGuideOpen;
        internal bool DesktopRecordOpen => scenarioId<0 && session && !GalleryVisible && !session.dashboard;
        public GalleryStations Stations { get; private set; }
        internal bool GalleryVisible => Stations && Stations.ProgressReady && !galleryMenu && session && !session.GalleryUnavailable;

        internal void OpenGallery(Scene scene)
        {
            if (!Stations && scenarioId<0) Stations=GalleryStations.Install(this,scene);
        }

        internal void ToggleGallery()
        {
            if (!Stations || !Stations.ProgressReady || Suspended) return;
            galleryMenu=!galleryMenu;
            OpenShelf(Shelf.Cases);
            if (galleryMenu && !VRInteractionManager.Active)
            {
                if (!desktopPlayer) desktopPlayer=FindAnyObjectByType<PracticePlayer>();
                if (desktopPlayer) desktopPlayer.ReleaseView();
            }
        }

        void DrawOpenGallery(float left,float width)
        {
            if (!desktopPlayer) desktopPlayer=FindAnyObjectByType<PracticePlayer>();
            var care=GetComponent<TreatmentManager>();
            bool equipment=care && care.held;
            bool captured=desktopPlayer && desktopPlayer.MouseLookActive;
            Panel(new Rect(left+24,24,205,61));
            GUI.DrawTexture(new Rect(left+35,29,183,51),pulseWordmark,ScaleMode.ScaleToFit);
            float side=left+width-246;
            Panel(new Rect(side,24,222,173));
            if (Button(side+7,31,208,47,"H    Training record")) ToggleGallery();
            if (Button(side+7,94,208,47,fieldGuideOpen?"Close map":"Map & field guide")) fieldGuideOpen=!fieldGuideOpen;
            if(Button(side+7,147,208,42,session.PlayerName+"   /   "+session.Player.XP+" XP",true,Face.Centre))
            {ToggleGallery();OpenShelf(Shelf.People);}
            if (fieldGuideOpen) { DrawFieldGuide(left); DrawCampusMap(left); }
            else if (!equipment && !captured && session.wing!=null && session.wing.Logged==0 &&
                session.best[0]+session.best[1]+session.best[2]+session.best[3]+session.best[4]==0)
            {
                float x=left+24;
                Sheet(x,100,326,139);
                Label(x+17,114,292,32,"Start here",panelCaption);
                Label(x+17,146,292,85,"Walk to a window with WASD. Press Tab to look around and E to enter.",textStyle);
            }
            DrawWingNotice(left,width);
            float y=HudHeight-73;
            string tools=equipment ? "F   Inspect    Q   Return item" :
                captured ? "Tab   Free cursor    E   Interact" : "Click   Select    Tab   Mouse look";
            Panel(new Rect(272,y,1056,53));
            Label(294,y+7,1012,39,"WASD   Walk    Shift   Brisk    Arrows   Walk / turn    "+tools+
                "    Esc   Settings",hintStyle);
            DrawInteractionHint();
        }

        // Left-column Field Guide summary for the optional south wing. Notes are
        // exploration only and never change training or certification credit.
        void DrawFieldGuide(float left)
        {
            if (session.wing==null) return;
            float x=left+28, y=103, w=315, h=270;
            Panel(new Rect(x,y,w,h));
            Fill(new Rect(x+18,y+43,w-36,1),PulseSurface.Line);
            Label(x+18,y+12,190,32,"Field Guide",textStyle);
            string count=session.wing.Logged+" / "+FieldWingProgress.Count;
            Label(x+190,y+13,105,30,count,textStyle);
            Label(x+18,y+46,w-36,24,"South wing   /   Five field posts",panelCaption);
            for (int i=0;i<FieldWingProgress.Count;i++)
            {
                bool logged=session.wing.Has(i);
                float row=y+80+i*26;
                if (logged) Fill(new Rect(x+14,row+3,3,18),accent);
                var normal=smallStyle.normal.textColor;
                smallStyle.normal.textColor=logged ? accent : PulseSurface.Dim;
                Label(x+26,row,w-42,24,(logged ? "[+]  " : "[ ]  ")+"0"+(i+1)+"   "+FieldWingProgress.Title(i),smallStyle);
                smallStyle.normal.textColor=normal;
            }
            Fill(new Rect(x+18,y+214,w-36,1),new Color(.2f,.35f,.39f));
            Label(x+18,y+222,w-36,42,session.wing.Complete ?
                "Field Guide complete. Every post logged." : session.wing.NextHint,smallStyle);
        }

        // North-up campus map: gallery disc footprint, the south wing cut through
        // its wall, stations, exhibits, field posts, beacon and the player arrow.
        void DrawCampusMap(float left)
        {
            float x=left+28, y=385, w=315, h=Mathf.Max(360,HudHeight-385-85);
            Panel(new Rect(x,y,w,h));
            Label(x+18,y+8,w-36,24,"Campus map",panelCaption);
            Label(x+w-38,y+8,22,24,"N",panelCaption);
            const float xMin=-15f,xMax=15f,zMin=-36f,zMax=19f;
            float areaW=w-76, areaH=h-56;
            float scale=Mathf.Min(areaW/(xMax-xMin),areaH/(zMax-zMin));
            float ox=x+(w-(xMax-xMin)*scale)*.5f, oy=y+42;
            float MapX(float worldX)=>ox+(worldX-xMin)*scale;
            float MapZ(float worldZ)=>oy+(zMax-worldZ)*scale;
            void Block(float x1,float z1,float x2,float z2,Color color)
            {
                float lx=Mathf.Min(MapX(x1),MapX(x2)), ly=Mathf.Min(MapZ(z1),MapZ(z2));
                float lw=Mathf.Abs(MapX(x2)-MapX(x1)), lh=Mathf.Abs(MapZ(z2)-MapZ(z1));
                if (lw>0&&lh>0) Fill(new Rect(lx,ly,lw,lh),color);
            }
            void Dot(float worldX,float worldZ,float size,Color color)
            {
                Fill(new Rect(MapX(worldX)-size*.5f,MapZ(worldZ)-size*.5f,size,size),color);
            }
            Color sea=new Color(.11f,.27f,.31f,.95f);
            Color line=new Color(.25f,.45f,.48f,.8f);
            // Gallery footprint (old perimeter) and the wing cut through it.
            Block(-14.6f,-10.6f,14.6f,18.6f,sea);
            Block(-GalleryWing.HalfWidth,GalleryWing.SouthZ,GalleryWing.HalfWidth,GalleryWing.NorthZ,sea);
            // Open threshold across the old wall.
            Block(-GalleryWing.GatewayHalfWidth,-11.2f,GalleryWing.GatewayHalfWidth,-9.6f,new Color(.16f,.36f,.4f,.95f));
            // Border frame.
            Fill(new Rect(ox-1,oy-1,(xMax-xMin)*scale+2,1),line);
            Fill(new Rect(ox-1,oy+areaH+1,(xMax-xMin)*scale+2,1),line);
            // Tree well and the two staffed stations.
            Block(-2.6f,1.4f,2.6f,6.4f,new Color(.2f,.42f,.3f,.9f));
            Block(-5.7f,-2.0f,-4.5f,-0.9f,new Color(.8f,.8f,.72f,.9f));
            Block(4.5f,-2.0f,5.7f,-0.9f,new Color(.8f,.8f,.72f,.9f));
            // Five exhibit markers around the north arc.
            for (int i=0;i<5;i++)
            {
                Vector3 world=new Vector3(0,0,4)+Quaternion.Euler(0,29*(i-2),0)*Vector3.forward*11.8f;
                Color mark=session.best[i]>=100 ? accent : session.best[i]>0 ? new Color(.97f,.79f,.5f) : new Color(.9f,.95f,.94f);
                Dot(world.x,world.z,7,mark);
                // Short tick from the exhibit inward so the arc reads as doorways.
                Dot(world.x*.86f,4+(world.z-4)*.86f,3,new Color(mark.r,mark.g,mark.b,.55f));
            }
            // Field posts and the Field Guide beacon.
            for (int i=0;i<GalleryWing.PostPositions.Length;i++)
            {
                var spot=GalleryWing.PostPositions[i];
                Color mark=session.wing.Has(i) ? accent : new Color(.97f,.79f,.5f,.95f);
                Dot(spot.x,spot.y,7,mark);
                if (session.wing.Has(i)) Dot(spot.x,spot.y,3,new Color(.05f,.2f,.2f,.9f));
            }
            Color beacon=session.wing.Complete ? accent : new Color(.8f,.86f,.86f,.9f);
            Block(GalleryWing.Beacon.x-1.5f,GalleryWing.Beacon.y-1.5f,GalleryWing.Beacon.x+1.5f,GalleryWing.Beacon.y+1.5f,beacon);
            // Player marker with a short facing trail.
            var player=desktopPlayer ? desktopPlayer : FindAnyObjectByType<PracticePlayer>();
            if (player)
            {
                Vector3 at=player.transform.position, forward=player.transform.forward;
                for (int k=4;k>=1;k--)
                {
                    Vector3 trail=at+forward*(k*.5f);
                    Dot(trail.x,trail.z,k==4?2:3,new Color(accent.r,accent.g,accent.b,k==4?.45f:.8f));
                }
                Dot(at.x,at.z,9,Color.white);
                Dot(at.x,at.z,5,accent);
            }
            // Region captions beside the map.
            Label(ox-8,oy-2,60,20,"GALLERY",panelCaption);
            Label(ox+70,MapZ(-15.5f),90,20,"SOUTH WING",panelCaption);
            Label(ox+24,oy+areaH+6,160,20,session.wing.Logged+"/5 posts  /  "+MapLabel(player),smallStyle);
        }

        static string MapLabel(PracticePlayer player)
        {
            if (!player) return "hub";
            Vector3 p=player.transform.position;
            if (p.z<GalleryWing.NorthZ-1f && Mathf.Abs(p.x)<GalleryWing.HalfWidth+.5f) return "in wing";
            if (p.z>13.5f) return "exhibit arc";
            return "in gallery";
        }

        void DrawWingNotice(float left,float width)
        {
            int note=session.latestWingNote;
            if (note<0 || note>=FieldWingProgress.Count || Time.realtimeSinceStartup>=session.wingNoticeUntil) return;
            float w=Mathf.Min(740f,width-80f), h=84, x=left+(width-w)*.5f, y=HudHeight-174f;
            Panel(new Rect(x,y,w,h));
            Round(new Rect(x+8,y+20,3,h-40),accent,1.5f);
            Label(x+22,y+9,w-44,26,"Field note logged   "+session.wing.Logged+" / "+FieldWingProgress.Count,panelCaption);
            Label(x+22,y+37,w-44,h-42,FieldWingProgress.Note(note),smallStyle);
        }
    }
}
