using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        FocusSurface overlay;
        readonly Text[] keys=new Text[PracticeOptions.Rows], values=new Text[PracticeOptions.Rows];
        readonly Image[] tabs=new Image[PracticeOptions.Pages];
        readonly Text[] tabLabels=new Text[PracticeOptions.Pages];
        Text muteLabel,exitLabel,foot,section;
        int selectionFrame=-1;

        internal bool PersonalControl()
        {
            if (!room || !content || !room.Paused && room.result==null && !session.dashboard) return false;
            if (stage!=(room.Paused?PanelMode.Paused:session.dashboard?PanelMode.Review:PanelMode.Recorded)
                || !overlay || !overlay.isActiveAndEnabled) RefreshPanel(true);
            return overlay && overlay.isActiveAndEnabled;
        }

        internal SpatialButton PointControl(int index,Ray ray,out Vector3 point)
        {
            point=ray.origin;
            return PersonalControl() ? overlay.Point(index,ray,out point) : null;
        }
        internal bool SideControl(int index,Ray ray,out SpatialButton button,out Vector3 point)
        {
            point=ray.origin;
            button=null;
            if (!overlay || !overlay.isActiveAndEnabled || flow.Personal || room.Suspended || session.dashboard ||
                session.landingPreview || room.Talk && room.Talk.OwnsInput) return false;
            var surface=overlay;
            if(trayPlane && trayPlane.isActiveAndEnabled)
            {
                button=trayPlane.Point(index,ray,out point);
                if(trayPlane.Contains(index))
                {
                    overlay.Hide(index);
                    surface=trayPlane;
                }
            }
            if(surface==overlay) button=overlay.Point(index,ray,out point);
            if (!surface.Contains(index)) return false;
            if (Physics.Raycast(ray,out var hit,1.25f,~0,QueryTriggerInteraction.Collide) &&
                (hit.collider.GetComponentInParent<PracticePatient>() ||
                 hit.collider.GetComponentInParent<CrowdBystander>() ||
                 hit.collider.GetComponentInParent<TreatmentTarget>() ||
                 hit.collider.GetComponentInParent<TreatmentTool>() ||
                 hit.collider.GetComponentInParent<ScenarioProp>()) && Camera.main)
            {
                var eye=Camera.main.transform;
                System.Numerics.Vector3 Axis(Vector3 v)=>new System.Numerics.Vector3(v.x,v.y,v.z);
                if (PanelPoint.PreferReach(Axis(eye.forward),Axis(hit.point-eye.position),Axis(point-eye.position)))
                {
                    button=null;
                    surface.Hide(index);
                    return false;
                }
            }
            return true;
        }
        internal void HideCursor(int index) { if (overlay) overlay.Hide(index); if(trayPlane) trayPlane.Hide(index); }

        void BuildSettings()
        {
            var panel=new PulseSurface(content,"Personal settings",Vector3.zero,.00118f,1280,832);
            panel.Frame();
            panel.RailStrip("Sidebar",14,14,292,804,Rail);
            panel.Picture("PULSE",42,42,154,44,pulseWordmark);
            string mode=session.certification?"Certification":room.scenarioId<0?"Training hub":"Training";
            panel.Print("State",mode+"   /   Paused",42,96,252,40,22,Dim);
            for (int i=0;i<tabs.Length;i++)
            {
                int pageIndex=i;
                float y=166+i*84;
                tabs[i]=panel.Strip("Selection fill",30,y,260,72,RailPick);
                panel.Strip("Selection bar",24,65,56,3,Mint).transform.SetParent(tabs[i].transform,false);
                var nav=panel.Press(PracticeOptions.Sections[i],30,y,260,72,Color.clear,()=>
                {
                    if (selectionFrame==Time.frameCount || !room.Paused || session.loading) return;
                    selectionFrame=Time.frameCount;
                    room.CancelPauseDecision();
                    room.settingsPage=pageIndex;
                    RefreshSettings();
                });
                nav.GetComponent<Collider>().enabled=false;
                tabLabels[i]=panel.Print("Section",PracticeOptions.Sections[i],54,y,218,72,28,Paper);
            }
            panel.Strip("Actions divider",42,434,236,2,Line);
            muteLabel=Add("Toggle sound",30,466,260,72,26,()=>
            {
                room.CancelPauseDecision();
                session.ToggleMute();
            });
            exitLabel=Add(room.PauseAction,30,550,260,72,26,room.PressPauseAction);
            section=panel.Print("Page","",340,28,640,66,43,Paper,true);
            Add("Close",1162,24,82,72,43,()=>room.TogglePause()).text="×";
            panel.Strip("Section rule",340,110,904,2,Line);
            for (int i=0;i<PracticeOptions.Rows;++i)
            {
                int row=i;
                float y=130+i*96;
                // The stepper and label polygons never overlap. A press near the
                // edge of the minus control must not advance in the other direction.
                if (i>0) panel.Strip("Preference divider",340,y-6,904,1,Line);
                Click("Adjust "+row,340,y,438,84,Color.clear,()=>Change(row,1));
                keys[i]=panel.Print("Preference","",360,y,412,84,29,Paper);
                Add("–",784,y+6,80,72,36,()=>Change(row,-1));
                values[i]=panel.Print("Value","",870,y,276,84,28,Paper,true,TextAnchor.MiddleCenter);
                Add("+",1152,y+6,80,72,36,()=>Change(row,1));
            }
            foot=panel.Print("Instructions","",340,608,904,104,25,Dim,false,TextAnchor.MiddleLeft,true);
            panel.Strip("Footer divider",340,722,904,2,Line);
            panel.Print("Settings storage","Saved on this device.",340,738,578,72,25,Dim);
            Add("Resume",980,738,264,72,30,()=>room.TogglePause(),true);
            overlay=FocusSurface.Mount(panel,true);
            RefreshSettings();

            Text Add(string name,float x,float y,float w,float h,int size,System.Action run,bool accent=false)
            {
                Click(name,x,y,w,h,accent?Mint:Sea,run);
                return panel.Print("Control",name,x+8,y,w-16,h,size,accent?Ink:Paper,accent,TextAnchor.MiddleCenter);
            }

            void Click(string name,float x,float y,float w,float h,Color tint,System.Action run)
            {
                var button=panel.Press(name,x,y,w,h,tint,()=>
                {
                    if (selectionFrame==Time.frameCount || !room.Paused || session.loading) return;
                    selectionFrame=Time.frameCount;
                    run();
                    if (!room.Paused) RefreshPanel(true);
                    else RefreshSettings();
                });
                // The local plane is the input surface. Trigger shapes on its
                // buttons are retained for Editor inspection and dispatch tests.
                button.GetComponent<Collider>().enabled=false;
            }
        }

        void Change(int row,int direction)
        {
            room.CancelPauseDecision();
            session.Adjust(PracticeOptions.At(room.settingsPage,row),direction);
        }

        void RefreshSettings()
        {
            section.text=PracticeOptions.Sections[room.settingsPage];
            for (int i=0;i<tabs.Length;i++)
            {
                bool current=room.settingsPage==i;
                tabs[i].gameObject.SetActive(current);
                tabLabels[i].fontStyle=current?FontStyle.Bold:FontStyle.Normal;
                tabLabels[i].color=current?Mint:Paper;
            }
            for (int i=0;i<keys.Length;i++)
            {
                Choice option=PracticeOptions.At(room.settingsPage,i);
                keys[i].text=PracticeOptions.Name(option);
                values[i].text=session.options.Value(option);
            }
            foot.color=room.AskingForConfirmation ? Brass : Dim;
            foot.text=room.AskingForConfirmation ? room.PauseQuestion : PracticeOptions.Details(room.settingsPage,true);
            muteLabel.text=session.muted?"Unmute audio":"Mute audio";
            exitLabel.color=room.AskingForConfirmation ? Brass : Paper;
            exitLabel.text=room.PauseAction;
        }
    }
}
