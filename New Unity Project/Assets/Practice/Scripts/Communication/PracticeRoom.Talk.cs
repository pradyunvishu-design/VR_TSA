using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        void DrawConversation()
        {
            if (!Talk || Suspended) return;
            if (!Talk.ControlsOpen)
            {
                float captionY=DrawSupplyTray();
                if (Talk.Subtitle(out var heading,out var message))
                {
                    // Keep the patient's face and the aiming area clear, even at arm's length.
                    float height=Mathf.Ceil(textStyle.CalcHeight(new GUIContent(message),390))+4;
                    Panel(new Rect(28,captionY,430,height+56));
                    Fill(new Rect(48,captionY+39,390,1),PulseSurface.Line);
                    Label(48,captionY+9,390,30,heading,panelCaption);
                    Label(48,captionY+40,390,height,message,textStyle);
                }
                Panel(new Rect(28,193,430,59));
                if (Button(35,200,214,45,session.voiceInput?"C   Talk   /   Hold V":"C   Talk")) Talk.ToggleControls();
                if (Button(255,200,196,45,"T   Practice phone")) Talk.OpenPhone();
                return;
            }
            // Keyboard shortcuts and clicks call the same listener-bound actions as speech.
            float x=28;
            Panel(new Rect(x,193,430,458));
            Fill(new Rect(x+18,242,394,1),PulseSurface.Line);
            Label(x+18,202,283,36,Talk.dial.Open?"Practice phone":Talk.Recipient,panelCaption);
            if (Button(x+300,202,115,36,"C   Close"))
            {
                Talk.CloseControls();
                return;
            }
            if (!Talk.dial.Open)
            {
                var choices=Talk.Choices;
                for(int i=0;i<choices.Length;i++)
                    if (Button(x+14,248+48*i,402,43,(i+1)+"    "+CommandGrammar.Text(choices[i])))
                    {
                        Talk.Pick(i);
                        return;
                    }
                if (Button(x+14,592,198,44,Talk.RequestPage?"G   Questions":"G   Requests")) Talk.SwitchPage();
                if (Button(x+218,592,198,44,"T   Practice phone")) Talk.OpenPhone();
                return;
            }
            if (Talk.dial.Page==PracticeDial.Mode.ShareLocation)
            {
                Label(x+25,268,370,63,"Where is the emergency?",titleStyle);
                Label(x+25,336,370,62,Definition.location,textStyle);
                if (Button(x+18,463,393,68,"Enter    Share location in simulation",true,Face.Action)) Talk.Keypad(11);
            }
            else
            {
                Label(x+22,248,384,49,Talk.DialLabel,titleStyle);
                for(int i=0;i<12;i++)
                {
                    int key=RoomTalk.KeyAt(i);
                    if (Button(x+16+(i%3)*134,315+(i/3)*65,129,57,RoomTalk.PadText(key),true,key==11?Face.Action:Face.Centre))
                    {
                        Talk.Keypad(key);
                        return;
                    }
                }
            }
            Label(x+21,576,389,54,"This practice phone cannot place real calls.",smallStyle);
        }
    }
}
