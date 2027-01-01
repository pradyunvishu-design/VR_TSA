using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        FocusSurface trayPlane;
        PulseSurface tray, instrument;
        SpatialButton returnRoom, foldTray;
        Text stockState, trayAction, foldTitle, meterTitle, reading, streak;
        readonly SpatialButton[] stock=new SpatialButton[FocusedCare.SlotCount];
        readonly Text[] toolNames=new Text[FocusedCare.SlotCount];
        Image needle, targetBand, contactFill;
        TechniqueGraphic diagram;
        string lastCaption;
        bool compactTray;
        int lastSkill=-1, lastRun=-1;
        float gripPromptUntil;

        void BuildCareTools()
        {
            // Keep this plane anchored opposite the case record. Recenter moves
            // both together, and folding the decision panel hides both hit planes.
            var offset=Quaternion.Euler(0,-54f,0);
            tray=new PulseSurface(content,"Bedside supplies",offset*Vector3.forward*1.57f-
                Vector3.forward*1.85f-Vector3.up*.22f,.00104f,664,490);
            tray.root.localRotation=offset;
            tray.Strip("Tray rule",24,81,616,2,Line);
            stockState=tray.Print("Stock","",24,12,433,64,29,Mint,true);
            foldTray=TrayButton("Fold tray",468,12,172,64,()=>compactTray=!compactTray,out foldTitle);
            for(int i=0;i<stock.Length;i++)
            {
                int slot=i;
                stock[i]=TrayButton("Supply "+i,24+311*(i%2),94+96*(i/2),304,86,()=>
                {
                    if(room.focusCare && room.focusCare.CanTake(slot)) gripPromptUntil=Time.unscaledTime+2;
                },out toolNames[i]);
                toolNames[i].text=room.focusCare.Label(i);
            }
            returnRoom=TrayButton("Switch care view",24,388,616,78,()=>
            {
                if(room.WorkspaceOpen) room.focusCare.StepBack();
                else room.focusCare.Enter();
            },out trayAction);
            trayPlane=FocusSurface.Mount(tray,true);

            // This instrument is display-only. It cannot eat a grip, trigger or ray.
            instrument=new PulseSurface(content,"Hand instrument",Vector3.zero,.00078f,532,room.Assessment?135:193);
            instrument.Frame();
            meterTitle=instrument.Print("Reading","",25,6,380,61,30,Mint,true);
            reading=instrument.Print("Value","",406,6,98,61,33,Paper,true,TextAnchor.MiddleRight);
            instrument.Strip("Scale",27,89,478,10,Hairline);
            if(!room.Assessment)
            {
                instrument.Strip("Diagram backing",-152,0,152,193,Ink);
                var shape=new GameObject("Motion diagram",typeof(RectTransform),typeof(CanvasRenderer));
                shape.layer=instrument.root.gameObject.layer;
                var r=(RectTransform)shape.transform;
                r.SetParent(instrument.root,false);
                r.anchorMin=r.anchorMax=r.pivot=new Vector2(0,1);
                r.sizeDelta=new Vector2(80,80);
                r.anchoredPosition=new Vector2(-139,-35);
                r.localScale=Vector3.one*1.55f;
                diagram=shape.AddComponent<TechniqueGraphic>();
                diagram.raycastTarget=false;
                targetBand=instrument.Strip("Target band",27,79,478,28,new Color32(65,145,109,255));
                contactFill=instrument.Strip("Movement progress",0,185,1,8,Mint);
                streak=instrument.Print("Run","",25,121,490,56,26,Dim);
            }
            needle=instrument.Strip("Marker",27,70,7,46,Paper);
            FocusSurface.Mount(instrument,false);
            instrument.root.gameObject.SetActive(false);
            lastSkill=lastRun=-1;
        }

        SpatialButton TrayButton(string text,float x,float y,float w,float h,System.Action action,out Text label)
        {
            var field=tray.Press(text,x,y,w,h,Sea,()=>
            {
                if(room.Suspended || session.loading || room.Talk && room.Talk.OwnsInput) return;
                action();
                RefreshSupplies();
            });
            field.GetComponent<Collider>().enabled=false;
            label=tray.Print(text+" label",text,x+5,y+3,w-10,h-6,29,Paper,true,TextAnchor.MiddleCenter);
            return field;
        }

        void RefreshSupplies()
        {
            var focus=room.focusCare;
            if(!trayPlane || !focus) return;
            bool ready=focus.Ready;
            if(tray.root.gameObject.activeSelf!=ready) tray.root.gameObject.SetActive(ready);
            if(!ready) return;
            bool open=focus.Active;
            bool show=open && !compactTray;
            stockState.text=Time.unscaledTime<gripPromptUntil && open ? "Grip to take a tool" : focus.Status;
            foldTitle.text=show ? "Fold" : "Expand";
            foldTray.gameObject.SetActive(open);
            foldTitle.gameObject.SetActive(open);
            for(int i=0;i<stock.Length;i++)
            {
                var field=stock[i];
                bool enabled=show && focus.CanTake(i);
                field.SetAvailable(enabled);
                toolNames[i].color=enabled ? Paper : Dim;
                if(field.gameObject.activeSelf==show) continue;
                field.gameObject.SetActive(show);
                toolNames[i].gameObject.SetActive(show);
            }
            trayAction.text=open ? "Back to room" : "Focus on care";
            float y=show ? 388 : 92;
            var button=(RectTransform)returnRoom.transform;
            if (Mathf.Abs(button.anchoredPosition.y+y)>.01f)
            {
                button.anchoredPosition=new Vector2(24,-y);
                trayAction.rectTransform.anchoredPosition=new Vector2(29,-y-3);
                // Keep the same root and collider plane. Shrinking the plate
                // also shrinks the ray boundary, exposing the world below it.
                float h=show ? 490 : 194;
                tray.root.sizeDelta=new Vector2(664,h);
                var plate=(RectTransform)tray.root.GetChild(0);
                plate.sizeDelta=tray.root.sizeDelta;
            }
        }

        bool TakeSupply(SpatialButton field, Transform hand)
        {
            if(!trayPlane || !trayPlane.isActiveAndEnabled || !room.WorkspaceOpen || compactTray) return false;
            for(int i=0;i<stock.Length;i++)
            {
                if(stock[i]!=field) continue;
                bool taken=room.focusCare.Take(i,hand);
                RefreshSupplies();
                return taken;
            }
            return false;
        }

        void LateUpdate()
        {
            if(stage!=PanelMode.Care || instrument==null || !instrument.root || !content.gameObject.activeInHierarchy) return;
            var skill=treatment.Skill;
            bool visible=skill.Active && !room.Suspended && !(room.Talk && room.Talk.OwnsInput);
            var node=instrument.root;
            bool appeared=visible && !node.gameObject.activeSelf;
            if(visible!=node.gameObject.activeSelf) node.gameObject.SetActive(visible);
            if(!visible || !Camera.main) return;
            var head=Camera.main.transform;
            var aim=head.InverseTransformPoint(treatment.held.transform.position);
            // Keep the meter beside the working hand with a dead zone for small motion.
            var point=head.TransformPoint(new Vector3(Mathf.Clamp(aim.x,-.14f,.14f),-.41f,1.16f));
            if(appeared || session.reducedMotion || (node.position-point).sqrMagnitude>1f)
                node.position=point;
            else if ((node.position-point).sqrMagnitude>.003f)
                node.position=Vector3.Lerp(node.position,point,1-Mathf.Exp(-12f*Time.unscaledDeltaTime));
            node.rotation=Quaternion.LookRotation(node.position-head.position,head.up);
            meterTitle.text=skill.Label;
            int value=Mathf.RoundToInt(skill.Value*100);
            if(lastSkill!=value) { reading.text=value.ToString();lastSkill=value; }
            needle.rectTransform.anchoredPosition=new Vector2(24+478*skill.Value,-70);
            if(room.Assessment) return;
            diagram.path.Read(treatment,skill);
            diagram.SetVerticesDirty();
            targetBand.rectTransform.anchoredPosition=new Vector2(27+478*skill.TargetMin,-79);
            ResizeBar(targetBand,478*(skill.TargetMax-skill.TargetMin));
            ResizeBar(contactFill,532*skill.Progress);
            int run=skill.Streak*2+(skill.InZone?1:0);
            if(lastRun==run && lastCaption==diagram.path.caption) return;
            lastRun=run;
            lastCaption=diagram.path.caption;
            streak.text=lastCaption+"     /     Streak   "+skill.Streak;
        }
    }
}
