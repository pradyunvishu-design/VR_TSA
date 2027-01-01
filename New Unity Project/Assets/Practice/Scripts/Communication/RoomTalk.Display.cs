using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public sealed partial class RoomTalk
    {
        PulseSurface menu,subtitles;
        FocusSurface focusPlane;
        static readonly float[] menuYaw={ -23f,-32f,-42f,23f,32f,42f };
        readonly Text[] lines=new Text[7],numbers=new Text[12];
        readonly SpatialButton[] actions=new SpatialButton[7],keys=new SpatialButton[12];
        Text title, change, dialText, line, speaker, phonePrompt, place;
        SpatialButton more,phoneButton,share;
        Text shareText;
        string lastText,lastTitle;
        static readonly int[] pad={1,2,3,4,5,6,7,8,9,10,0,11};
        internal static int KeyAt(int slot)=>pad[slot];
        internal static string PadText(int index)=>index switch {10=>"Undo",11=>"Dial",_=>index.ToString()};

        void BuildMenu()
        {
            menu=new PulseSurface(transform,"Conversation controls",Vector3.zero,.00131f,624,714);
            menu.Strip("Actions divider",18,611,588,2,PulseSurface.Line);
            menu.Frame();
            title=menu.Print("Recipient","",24,14,440,62,32,Paper,true);
            Button("Close",478,13,128,64,"Close",CloseControls,out _,accent:true);
            menu.Strip("Rule",18,88,588,2,Hairline);
            for(int i=0;i<7;i++)
            {
                int j=i;
                actions[i]=Button("Message "+i,18,102+72*i,588,66,"",()=>Pick(j),out lines[i],bold:false);
            }
            dialText=menu.Print("Display","",14,98,596,64,36,Mint,true,TextAnchor.MiddleCenter);
            phonePrompt=menu.Print("Prompt","Where is the emergency?",30,180,564,100,34,Paper,true,
                TextAnchor.MiddleCenter,true);
            place=menu.Print("Location",room.Definition.location,24,277,576,112,38,Mint,true,TextAnchor.MiddleCenter,true);
            for(int i=0;i<12;i++)
            {
                int key=KeyAt(i);
                keys[i]=Button("Key "+key,20+196*(i%3),172+108*(i/3),189,100,
                    PadText(key),()=>Keypad(key),out numbers[i],key<10?36:27,accent:key>=10);
            }
            // Use a separate target for this step so no invisible dial key
            // remains active behind the location prompt.
            share=menu.Press("Share location",48,442,528,94,Mint,()=>Keypad(11));
            shareText=menu.Print("Confirm location","Share location",60,442,504,94,30,Ink,true,TextAnchor.MiddleCenter);
            more=Button("Change channel",18,622,286,70,"",SwitchPage,out change,accent:true);
            phoneButton=Button("Phone",310,622,296,70,"Practice phone",OpenPhone,out _);
            focusPlane=FocusSurface.Mount(menu,true);
            SpatialButton Button(string label,float x,float y,float w,float h,string value,System.Action click,out Text face,
                int pixels=27,bool bold=false,bool accent=false)
            {
                bool reply=label.StartsWith("Message ",System.StringComparison.Ordinal);
                var b=menu.Press(label,x,y,w,h,reply?Deep:Sea,click);
                face=menu.Print("Label "+label,value,x+12,y,w-24,h,pixels,accent?Mint:Paper,bold,reply?TextAnchor.MiddleLeft:TextAnchor.MiddleCenter,true);
                return b;
            }
        }
        void UpdateChoices()
        {
            if (!ControlsOpen || !VRInteractionManager.Active || menu==null) return;
            RefreshChoices();
        }
        void RefreshChoices()
        {
            bool keypad=dial.Page==PracticeDial.Mode.Keypad;
            bool confirm=dial.Page==PracticeDial.Mode.ShareLocation;
            title.text=dial.Open?"Simulation only":Recipient;
            for(int i=0;i<actions.Length;i++)
            {
                bool enabled=!dial.Open && i<Choices.Length;
                actions[i].gameObject.SetActive(enabled);
                lines[i].gameObject.SetActive(enabled);
                if (enabled) lines[i].text=CommandGrammar.Text(Choices[i]);
            }
            for(int i=0;i<keys.Length;i++)
            {
                bool visible=keypad;
                keys[i].gameObject.SetActive(visible);
                numbers[i].gameObject.SetActive(visible);
            }
            share.gameObject.SetActive(confirm);
            shareText.gameObject.SetActive(confirm);
            dialText.gameObject.SetActive(dial.Open);
            if (dial.Open) dialText.text=confirm?"Practice line":DialLabel;
            phonePrompt.gameObject.SetActive(confirm);
            place.gameObject.SetActive(confirm);
            change.text=dial.Open?"Return":RequestPage?"Ask a question":"Requests";
            if (more) more.SetAvailable(true);
            phoneButton.SetAvailable(!dial.Open);
        }

        void PositionMenu()
        {
            if (!VRInteractionManager.Active || !eye) return;
            if (menu==null) BuildMenu();
            var forward=Vector3.ProjectOnPlane(eye.forward,Vector3.up);
            if (forward.sqrMagnitude<.001f) forward=Vector3.Cross(eye.right,Vector3.up);
            var baseRotation=Quaternion.LookRotation(forward);
            var yaw=baseRotation*Quaternion.Euler(0,-23f,0);
            float best=float.PositiveInfinity;
            foreach(float turn in menuYaw)
            {
                Quaternion rotation=baseRotation*Quaternion.Euler(0,turn,0);
                float cost=Mathf.Abs(turn)*.01f;
                for(int y=-1;y<=1;y++)
                    for(int x=-1;x<=1;x++)
                    {
                        var aim=eye.position+rotation*new Vector3(x*.389f,y*.436f-.04f,1.49f);
                        if (Physics.Linecast(eye.position,aim,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
                            cost+=x==0 && y==0?2f:1f;
                    }
                if (cost<best) { best=cost; yaw=rotation; }
                if (cost<1f) break;
            }
            var point=eye.position+yaw*new Vector3(0,-.04f,1.49f);
            menu.root.SetPositionAndRotation(point,yaw);
            menu.root.gameObject.SetActive(true);
            UpdateChoices();
        }

        internal void Reposition()
        {
            if (ControlsOpen) PositionMenu();
        }
        internal void HideCursor(int index)
        {
            if (focusPlane) focusPlane.Hide(index);
        }
        internal SpatialButton AimMenu(int index,Transform hand,out Vector3 end)
        {
            if (ControlsOpen && focusPlane && focusPlane.isActiveAndEnabled)
                return focusPlane.Point(index,new Ray(hand.position,hand.forward),out end);
            end=hand.position;
            return null;
        }

        partial void PhoneSound(bool digit)
        {
            if (!session || !session.uiSounds) return;
            if (digit) session.uiSounds.DigitSound();
            else session.uiSounds.BackSound();
        }

        internal bool Subtitle(out string title,out string text) =>
            First180.Practice.Transcript.Read(room.scenarioId,room.elapsed,room.EmergencyActive,
                session.captions || !session.CanHearIncident,Status,
                Speaker,CaptionsVisible ? Caption : "",out title,out text);

        void RefreshTranscript()
        {
            if (!VRInteractionManager.Active || !eye)
            {
                if (menu!=null && menu.root.gameObject.activeSelf) menu.root.gameObject.SetActive(false);
                if (subtitles!=null && subtitles.root.gameObject.activeSelf) subtitles.root.gameObject.SetActive(false);
                return;
            }
            if (ControlsOpen && (menu==null || !menu.root.gameObject.activeSelf)) PositionMenu();
            if (ControlsOpen || !Subtitle(out var heading,out var message))
            {
                if (subtitles!=null) subtitles.root.gameObject.SetActive(false);
                return;
            }
            ShowTranscript(heading,message);
        }

        void ShowTranscript(string heading,string message)
        {
            if (subtitles==null)
            {
                subtitles=new PulseSurface(transform,"Conversation captions",Vector3.zero,CaptionScale,CaptionWidth,CaptionHeight);
                subtitles.Strip("Speaker divider",22,45,696,1,PulseSurface.Line);
                speaker=subtitles.Print("Speaker","",22,5,696,42,26,Mint,true);
                line=subtitles.Print("Words","",22,45,696,99,28,Paper,false,TextAnchor.UpperLeft,true);
                FocusSurface.Mount(subtitles,false);
                subtitles.root.gameObject.SetActive(false);
            }
            bool fresh=lastText!=message || lastTitle!=heading || !subtitles.root.gameObject.activeSelf;
            PositionCaption(fresh);
            if (!fresh) return;
            lastText=line.text=message;
            lastTitle=speaker.text=heading;
            subtitles.root.gameObject.SetActive(true);
        }
    }
}
