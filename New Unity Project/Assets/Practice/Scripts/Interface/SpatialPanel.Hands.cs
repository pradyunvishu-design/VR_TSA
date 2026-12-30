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

        void BuildHandRow()
        {
            choosingHands = false;
            choose = Select("Hand poses","Hand poses",714,442,232,87,() => choosingHands = true,out chooseTitle);
            leave = Select("Close poses","Back",782,466,178,70,() => choosingHands = false,out leaveTitle);
            handHint = Fit("Grip hint","Grip a pose and hold it. Release to put your hand down.",
                48,428,900,36,25,Mint);
            for (int i=0;i<poses.Length;++i)
            {
                string label = TreatmentManager.HandLabel(i);
                // A trigger click is never a substitute for gripping a pose.
                poses[i] = Select("Grip "+label,label,40+185*i,466,178,70,() =>
                    handHint.text = "Use the grip beside your middle finger and keep holding.",out poseTitles[i]);
            }
        }

        void RefreshHandRow(bool occupied)
        {
            if (occupied || !treatment) choosingHands = false;
            bool ready = !occupied && treatment;
            bool open = ready && choosingHands;
            equipment.gameObject.SetActive(!open);
            float width = ready ? 635 : 880;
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
            if (!face || !face.isActiveAndEnabled || !face.Available || !choosingHands ||
                stage != PanelMode.Care || !treatment) return false;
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
