using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        bool galleryMenu;
        public GalleryStations Stations { get; private set; }
        internal bool GalleryVisible => Stations && Stations.ProgressReady && !galleryMenu;

        internal void OpenGallery(Scene scene)
        {
            if (!Stations && scenarioId<0) Stations=GalleryStations.Install(this,scene);
        }

        internal void ToggleGallery()
        {
            if (Stations && Stations.ProgressReady && !Suspended) galleryMenu=!galleryMenu;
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
            Panel(new Rect(side,24,222,61));
            if (Button(side+7,31,208,47,"H    Training record")) ToggleGallery();
            float y=HudHeight-73;
            string tools=equipment ? "F   Inspect        Q   Return item" :
                captured ? "Tab   Free cursor        E   Interact" : "Click   Select        Tab   Mouse look";
            Panel(new Rect(318,y,964,53));
            Label(340,y+7,920,39,"WASD   Walk        Arrows   Walk / turn        "+tools+
                "        Esc   Settings",hintStyle);
            DrawInteractionHint();
        }
    }
}
