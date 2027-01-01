using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        bool choosingHands;
        readonly SpatialButton[] poses = new SpatialButton[TreatmentManager.HandActionCount];
        readonly Text[] poseTitles = new Text[TreatmentManager.HandActionCount];
        SpatialButton choose, leave;
        Text chooseTitle, leaveTitle, handHint;

        float trayWidth;

        void BuildEquipment(float x,float y)
        {
            trayWidth=card.width-2*x;
            card.Strip("Equipment tray",x,y,trayWidth,116,flow.CareDetails?Deep:CareInk);
            equipment=Fit("Equipment","",x+20,y+3,trayWidth-40,105,28,Paper);
            fill=card.Strip("Contact time",x,y+110,1,6,Mint);
            choosingHands = false;
            choose = Select("Hand poses","Hand poses",x+trayWidth-246,y+13,232,84,() => choosingHands = true,out chooseTitle);
            if(!flow.CareDetails)
            {
                CareFace(choose,CareKey);
                chooseTitle.fontStyle=FontStyle.Normal;
                chooseTitle.resizeTextMaxSize=28;
                equipment.color=Dim;
            }
            const float gap=8;
            float step=(trayWidth+gap)/(poses.Length+1);
            leave = Select("Close poses","Back",x+step*poses.Length,y+37,step-gap,72,() => choosingHands = false,out leaveTitle);
            handHint = Fit("Grip hint","Hold the grip on a pose. Release to put your hand down.",
                x+10,y,trayWidth-20,36,25,Mint);
            for (int i=0;i<poses.Length;++i)
            {
                string label = TreatmentManager.HandLabel(i);
                // A trigger click is never a substitute for gripping a pose.
                poses[i] = Select("Grip "+label,label,x+step*i,y+37,step-gap,72,() =>
                    handHint.text = "Use the grip beside your middle finger and keep holding.",out poseTitles[i]);
            }
        }

        void RefreshHandRow(bool occupied)
        {
            if (occupied || !treatment) choosingHands = false;
            bool ready = !occupied && treatment;
            bool open = ready && choosingHands;
            equipment.gameObject.SetActive(!open);
            float width = trayWidth-(ready?285:40);
            if (equipment.rectTransform.sizeDelta.x != width)
                equipment.rectTransform.SetSizeWithCurrentAnchors(RectTransform.Axis.Horizontal,width);
            Visible(choose,chooseTitle,ready && !open);
            Visible(leave,leaveTitle,open);
            handHint.gameObject.SetActive(open);
            for (int i=0;i<poses.Length;++i) Visible(poses[i],poseTitles[i],open);

            static void Visible(SpatialButton button,Text title,bool show)
            {
                if (button.gameObject.activeSelf != show) button.gameObject.SetActive(show);
                if (title.gameObject.activeSelf != show) title.gameObject.SetActive(show);
            }
        }

        internal bool GripPose(SpatialButton face, Transform physicalHand)
        {
            if (!face || !face.isActiveAndEnabled || !face.Available ||
                stage != PanelMode.Care || !treatment) return false;
            if (TakeSupply(face,physicalHand)) return true;
            if (!choosingHands) return false;
            for (int i=0;i<poses.Length;++i)
            {
                if (face != poses[i]) continue;
                if (!treatment.TakeHandAction(i,physicalHand)) return false;
                choosingHands = false;
                RefreshPanel(true);
                return true;
            }
            return false;
        }
    }
}
