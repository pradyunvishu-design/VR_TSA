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
        Text stockState, trayAction, foldTitle, stockHint, meterTitle, reading, streak;
        readonly SpatialButton[] stock=new SpatialButton[3];
        readonly Text[] toolNames=new Text[3];
        Image needle, targetBand, contactFill;
        TechniqueGraphic diagram;
        string lastCaption;
        readonly RawImage[] models=new RawImage[3];
        readonly int[] shown=new int[3];
        Image plinth;
        readonly bool[] stickCaptured=new bool[2], tiltUsed=new bool[2];
        int lastSkill=-1, lastRun=-1;
        float gripPromptUntil;

        // Keep colour for focus and keep the same hit targets when the drawer folds.
        static readonly Color CareInk=new Color32(24,33,40,246);
        static readonly Color CareKey=new Color32(44,55,64,255);
        static readonly Color CareRule=new Color32(70,84,92,255);
        static readonly Color CareMark=new Color32(140,218,199,255);

        static void CareFace(SpatialButton button,Color colour)
        {
            var face=button.GetComponent<Image>();
            var edge=face.transform.GetChild(0).GetComponent<Image>();
            edge.color=CareMark;
            button.BindFace(face,colour,edge);
        }

        void BuildCareTools()
        {
            // Keep this plane anchored opposite the case record. Recenter moves
            // both together, and folding the decision panel hides both hit planes.
            var offset=Quaternion.Euler(0,-54f,0);
            tray=new PulseSurface(content,"Bedside supplies",offset*Vector3.forward*1.57f-
                Vector3.forward*1.85f-Vector3.up*.09f,.00104f,664,390);
            tray.root.localRotation=offset;
            tray.root.GetChild(0).GetComponent<Image>().color=CareInk;
            stockState=tray.Print("Stock","",26,10,278,64,30,Paper,true);
            foldTray=TrayButton("Fold tray",310,10,146,64,()=>
                room.focusCare.Fold(room.focusCare.Browsing),out foldTitle);
            returnRoom=TrayButton("Switch care view",466,10,180,64,()=>
            {
                if(room.WorkspaceOpen) room.focusCare.StepBack();
                else room.focusCare.Enter();
            },out trayAction);
            tray.Strip("Divider",23,83,618,2,CareRule);
            for(int i=0;i<3;i++)
            {
                int direction=i-1;
                bool centre=i==1;
                float w=centre?236:185;
                stock[i]=TrayButton("Supply "+i,0,91,w,226,()=>
                {
                    if(direction!=0) room.focusCare.Browse(direction);
                    else gripPromptUntil=Time.unscaledTime+2;
                },out toolNames[i]);
                CareFace(stock[i],Color.clear);
                // The cursor already marks the contact point. Keep the focus
                // edge local to the label instead of drawing a full-height bar.
                var line=(RectTransform)stock[i].transform.GetChild(0);
                line.sizeDelta=new Vector2(centre?100:70,4);
                line.anchoredPosition=new Vector2((w-line.sizeDelta.x)*.5f,-225);
                var label=toolNames[i];
                label.fontSize=centre?32:27;
                label.fontStyle=centre?FontStyle.Bold:FontStyle.Normal;
                label.rectTransform.sizeDelta=new Vector2(w,52);
                models[i]=tray.Picture("Instrument "+i,0,0,132,132,null);
            }
            plinth=tray.Strip("Selected instrument",0,316,100,4,CareMark);
            stockHint=tray.Print("Tool controls","",22,327,620,50,26,Dim,false,TextAnchor.MiddleCenter);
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
            var field=tray.Press(text,x,y,w,h,CareKey,()=>
            {
                if(room.Suspended || session.loading || room.Talk && room.Talk.OwnsInput) return;
                action();
                RefreshSupplies();
            });
            field.GetComponent<Collider>().enabled=false;
            label=tray.Print(text+" label",text,x+5,y+3,w-10,h-6,26,Paper,false,TextAnchor.MiddleCenter);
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
            bool show=focus.Browsing;
            stockState.text=focus.HasSupplies ? "Equipment" : focus.Status;
            foldTitle.text=show ? "Close" : "Open";
            foldTray.gameObject.SetActive(focus.HasSupplies);
            foldTitle.gameObject.SetActive(focus.HasSupplies);
            trayAction.text=open ? "Step back" : "Focus";
            stockHint.enabled=plinth.enabled=show;
            bool multiple=focus.DisplaySlot(1)>=0;
            bool pair=focus.DisplaySlot(-1)<0 && multiple;
            stockHint.text=Time.unscaledTime<gripPromptUntil || !multiple ?
                "Grip to pick up" : "Tilt to browse    ·    Grip to pick up";
            float centre=pair?201:332;
            plinth.rectTransform.anchoredPosition=new Vector2(centre-50,-316);
            for(int i=0;i<3;i++)
            {
                int slot=focus.DisplaySlot(i-1);
                shown[i]=slot;
                var field=stock[i];
                bool visible=slot>=0;
                field.SetAvailable(visible && focus.CanTake(slot));
                if (field.gameObject.activeSelf!=visible)
                {
                    field.gameObject.SetActive(visible);
                    toolNames[i].gameObject.SetActive(visible);
                }
                var model=models[i];
                model.texture=visible ? focus.Preview(slot) : null;
                model.enabled=model.texture;
                if (!visible) continue;
                bool main=i==1;
                float x=centre+(i-1)*(pair?262:217);
                var target=(RectTransform)field.transform;
                float left=x-target.sizeDelta.x/2;
                target.anchoredPosition=new Vector2(left,-91);
                toolNames[i].rectTransform.anchoredPosition=new Vector2(left,-259);
                toolNames[i].text=focus.Label(slot);
                toolNames[i].color=main ? Paper : Dim;
                float size=main ? 158+22*focus.Reveal : 132;
                model.rectTransform.sizeDelta=Vector2.one*size;
                model.rectTransform.anchoredPosition=new Vector2(x-size/2,-178+size/2);
                model.color=main ? Color.white : new Color(1,1,1,.85f);
            }
            // Resizing the canvas also shrinks the ray boundary. No invisible controls.
            float height=show ? 390 : 86;
            if (tray.root.sizeDelta.y!=height)
            {
                tray.root.sizeDelta=new Vector2(664,height);
                ((RectTransform)tray.root.GetChild(0)).sizeDelta=tray.root.sizeDelta;
            }
        }

        bool TakeSupply(SpatialButton field, Transform hand)
        {
            if(!trayPlane || !trayPlane.isActiveAndEnabled || field!=stock[1]) return false;
            bool taken=room.focusCare.Choose(shown[1],hand);
            RefreshSupplies();
            return taken;
        }

        // Claim one tilt only when it starts on an instrument. Keep it until
        // neutral so moving the pointer away cannot become a snap turn.
        internal bool BrowseSupplies(int hand, Transform pointer, Vector2 axis, bool busy)
        {
            if (axis.sqrMagnitude<=.18f*.18f)
            {
                stickCaptured[hand]=tiltUsed[hand]=false;
                return false;
            }
            if (busy || !pointer || !trayPlane || !trayPlane.isActiveAndEnabled || !room.focusCare.HasSupplies)
                return stickCaptured[hand];
            if (!stickCaptured[hand])
            {
                if (Mathf.Abs(axis.y)>Mathf.Abs(axis.x)) return false;
                var hit=trayPlane.MouseTarget(new Ray(pointer.position,pointer.forward));
                if (!hit || hit!=foldTray && hit!=stock[0] && hit!=stock[1] && hit!=stock[2]) return false;
                stickCaptured[hand]=true;
            }
            if (!tiltUsed[hand] && Mathf.Abs(axis.x)>.57f)
            {
                tiltUsed[hand]=true;
                room.focusCare.Browse(axis.x>0 ? 1 : -1);
                RefreshSupplies();
            }
            return true;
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
