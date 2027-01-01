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
            button=overlay.Point(index,ray,out point);
            if (!overlay.Contains(index)) return false;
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
                    overlay.Hide(index);
                    return false;
                }
            }
            return true;
        }
        internal void HideCursor(int index) { if (overlay) overlay.Hide(index); }

        void BuildSettings()
        {
            var panel=new PulseSurface(content,"Personal settings",Vector3.zero,.00118f,1280,900);
            panel.RailStrip("Sidebar",0,0,292,900,Deep);
            panel.Strip("Sidebar edge",292,86,2,814,Line);
            panel.RailStrip("Header",0,0,1280,86);
            panel.Frame();
            panel.Picture("PULSE",22,22,132,42,pulseWordmark);
            panel.Print("Title","Settings",168,22,280,42,34,Paper,true);
            panel.Print("State","Paused",980,24,270,40,28,Mint,true,TextAnchor.MiddleRight);
            for (int i=0;i<tabs.Length;i++)
            {
                int pageIndex=i;
                float y=108+i*78;
                tabs[i]=panel.Strip("Selection fill",22,y,248,68,RailPick);
                panel.Strip("Selection bar",0,0,6,68,Mint).transform.SetParent(tabs[i].transform,false);
                var nav=panel.Press(PracticeOptions.Sections[i],22,y,248,68,Color.clear,()=>
                {
                    if (selectionFrame==Time.frameCount || !room.Paused || session.loading) return;
                    selectionFrame=Time.frameCount;
                    room.CancelPauseDecision();
                    room.settingsPage=pageIndex;
                    RefreshSettings();
                });
                nav.GetComponent<Collider>().enabled=false;
                tabLabels[i]=panel.Print("Section",PracticeOptions.Sections[i],44,y,210,68,28,Paper);
            }
            section=panel.Print("Page","",340,103,448,54,32,Paper,true);
            panel.Print("Controls","Select a row or use – / +",800,104,408,52,23,Dim,false,TextAnchor.MiddleRight);
            panel.Strip("Section rule",320,164,928,2,Line);
            for (int i=0;i<PracticeOptions.Rows;++i)
            {
                int row=i;
                float y=181+i*97;
                // Register the row first. FocusSurface checks front to back,
                // so a hit on a stepper always performs exactly one change.
                Click("Adjust "+row,320,y,912,84,Color.clear,()=>Change(row,1));
                keys[i]=panel.Print("Preference","",340,y,416,84,30,Paper);
                panel.Strip("Value chip",774,y+7,436,70,Deep);
                Add("–",774,y+7,76,70,36,()=>Change(row,-1));
                values[i]=panel.Print("Value","",854,y+7,276,70,28,Mint,true,TextAnchor.MiddleCenter);
                Add("+",1134,y+7,76,70,36,()=>Change(row,1));
                panel.Strip("Divider",320,y+90,912,2,Line);
            }
            panel.RailStrip("Explanation",320,695,912,171,Deep);
            foot=panel.Print("Instructions","",344,705,864,151,26,Dim,false,TextAnchor.MiddleLeft,true);
            Add("Resume",22,620,248,76,30,()=>room.TogglePause(),true);
            muteLabel=Add("Toggle sound",22,708,248,68,24,session.ToggleMute);
            exitLabel=Add(room.PauseAction,22,788,248,78,24,room.PressPauseAction);
            overlay=FocusSurface.Mount(panel,true);
            RefreshSettings();

            Text Add(string name,float x,float y,float w,float h,int size,System.Action run,bool accent=false)
            {
                Click(name,x,y,w,h,accent?Mint:Sea,run);
                return panel.Print("Control",name,x+8,y,w-16,h,size,accent?Ink:Paper,true,TextAnchor.MiddleCenter);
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
            muteLabel.text=session.muted?"Enable sound":"Mute sound";
            exitLabel.text=room.PauseAction;
        }
    }
}
