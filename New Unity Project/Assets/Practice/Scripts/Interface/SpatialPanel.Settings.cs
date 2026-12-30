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
        Text muteLabel,exitLabel,foot;
        bool confirm;
        float armedAt;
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
        bool InHub => room.scenarioId<0 && !session.dashboard;

        void BuildSettings()
        {
            confirm=false;
            var panel=new PulseSurface(content,"Personal settings",Vector3.zero,.00124f,1110,900);
            panel.Strip("Header accent",0,0,1110,6,Mint);
            panel.Picture("PULSE",42,29,166,46,pulseWordmark);
            panel.Print("State","PAUSED    /    SETTINGS",510,26,555,46,28,Mint,true,TextAnchor.MiddleRight);
            for (int i=0;i<tabs.Length;i++)
            {
                int pageIndex=i;
                float x=40+346*i;
                Add(PracticeOptions.Sections[i],x,100,336,70,30,()=>room.settingsPage=pageIndex);
                tabs[i]=panel.Strip("Selection",x,166,336,5,Mint);
            }
            for (int i=0;i<PracticeOptions.Rows;++i)
            {
                int row=i;
                float y=193+87*i;
                keys[i]=panel.Print("Preference","",50,y,442,71,32,Paper);
                Add("–",493,y,101,71,42,()=>Change(row,-1));
                values[i]=panel.Print("Value","",602,y,353,71,32,Mint,true,TextAnchor.MiddleCenter);
                Add("+",963,y,101,71,42,()=>Change(row,1));
                panel.Strip("Divider",49,y+78,1015,1,Hairline);
            }
            foot=panel.Print("Instructions","",50,632,1010,126,27,Dim,false,TextAnchor.MiddleLeft,true);
            Add("Resume",40,775,284,82,32,()=>room.TogglePause(),true);
            muteLabel=Add("Toggle sound",336,775,295,82,29,session.ToggleMute);
            exitLabel=Add(InHub?"Reset scores":"Return to hub",643,775,423,82,28,Exit);
            overlay=FocusSurface.Mount(panel,true);
            RefreshSettings();

            Text Add(string name,float x,float y,float w,float h,int size,System.Action run,bool accent=false)
            {
                var button=panel.Press(name,x,y,w,h,accent?Mint:Sea,()=>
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
                return panel.Print("Control",name,x+5,y,w-10,h,size,accent?Ink:Paper,true,TextAnchor.MiddleCenter);
            }
        }

        void Exit()
        {
            bool canLeave=room.result!=null || session.dashboard;
            if (!canLeave && !confirm)
            {
                confirm=true;
                armedAt=Time.unscaledTime;
                return;
            }
            if (!canLeave && Time.unscaledTime-armedAt<.65f) return;
            confirm=false;
            if (InHub) session.ResetTraining();
            else { room.TogglePause(); session.BackToHub(); }
        }

        void Change(int row,int direction)
        {
            confirm=false;
            session.Adjust(PracticeOptions.At(room.settingsPage,row),direction);
        }

        void RefreshSettings()
        {
            if (confirm && Time.unscaledTime-armedAt>6) confirm=false;
            for (int i=0;i<tabs.Length;i++) tabs[i].enabled=room.settingsPage==i;
            for (int i=0;i<keys.Length;i++)
            {
                Choice option=PracticeOptions.At(room.settingsPage,i);
                keys[i].text=PracticeOptions.Name(option);
                values[i].text=session.options.Value(option);
            }
            foot.text=!confirm ? PracticeOptions.Details(room.settingsPage,true) :
                InHub?"Erase saved results for all five training cases? Resume to keep them." :
                "Leave this case and return to the hub? This attempt will end. Resume to keep going.";
            muteLabel.text=session.muted?"Enable sound":"Mute sound";
            exitLabel.text=confirm ? (InHub?"Confirm reset":"Confirm leave") : InHub?"Reset scores":"Return to hub";
        }
    }
}
