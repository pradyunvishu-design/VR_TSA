using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public sealed partial class RoomTalk
    {
        PulseSurface menu,subtitles;
        readonly Text[] lines=new Text[7],numbers=new Text[12];
        readonly SpatialButton[] actions=new SpatialButton[7],keys=new SpatialButton[12];
        Text title, change, dialText, line, speaker, phonePrompt, place;
        SpatialButton more,phoneButton;
        string lastText,lastTitle;
        static readonly int[] pad={1,2,3,4,5,6,7,8,9,10,0,11};
        internal static int KeyAt(int slot)=>pad[slot];
        internal static string PadText(int index)=>index switch {10=>"Undo",11=>"Dial",_=>index.ToString()};

        void BuildMenu()
        {
            menu=new PulseSurface(transform,"Conversation controls",Vector3.zero,.00131f,624,714);
            title=menu.Print("Recipient","",24,14,473,62,32,Paper,true);
            Button("Close",512,13,94,64,"Close",()=>CloseControls(),out _);
            menu.Strip("Rule",22,87,580,2,Hairline);
            for(int i=0;i<7;i++)
            {
                int j=i;
                actions[i]=Button("Message "+i,18,102+72*i,588,66,"",()=>Pick(j),out lines[i]);
            }
            dialText=menu.Print("Display","",14,98,596,64,36,Brass,true,TextAnchor.MiddleCenter);
            phonePrompt=menu.Print("Prompt","Where is the emergency?",30,180,564,100,34,Paper,true,
                TextAnchor.MiddleCenter,true);
            place=menu.Print("Location",room.Definition.location,24,277,576,112,38,Mint,true,TextAnchor.MiddleCenter,true);
            for(int i=0;i<12;i++)
            {
                int key=KeyAt(i);
                keys[i]=Button("Key "+key,20+196*(i%3),172+108*(i/3),189,100,
                    PadText(key),()=>Keypad(key),out numbers[i]);
            }
            more=Button("Change channel",18,622,286,70,"",SwitchPage,out change);
            phoneButton=Button("Phone",310,622,296,70,"Training phone",OpenPhone,out _);
            SpatialButton Button(string label,float x,float y,float w,float h,string value,System.Action click,out Text face)
            {
                var b=menu.Press(label,x,y,w,h,Sea,click);
                face=menu.Print("Label "+label,value,x+8,y,w-16,h,27,Mint,true,TextAnchor.MiddleCenter,true);
                return b;
            }
        }
        void UpdateChoices()
        {
            if (!ControlsOpen || !VRInteractionManager.Active || menu==null) return;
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
                bool visible=keypad || (confirm && i==11);
                keys[i].gameObject.SetActive(visible);
                numbers[i].gameObject.SetActive(visible);
                if (visible && i==11) numbers[i].text=confirm?"Share location":"Dial";
            }
            dialText.gameObject.SetActive(dial.Open);
            if (dial.Open) dialText.text=confirm?"Training line":DialLabel;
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
            var yaw=Quaternion.AngleAxis(-13.5f,Vector3.up)*Quaternion.LookRotation(forward);
            var point=eye.position+yaw*new Vector3(0,-.04f,1.49f);
            menu.root.SetPositionAndRotation(point,yaw);
            menu.root.gameObject.SetActive(true);
            UpdateChoices();
        }

        void RefreshTranscript()
        {
            if (!VRInteractionManager.Active || !eye)
            {
                if (menu!=null && menu.root.gameObject.activeSelf) menu.root.gameObject.SetActive(false);
                if (subtitles!=null && subtitles.root.gameObject.activeSelf) subtitles.root.gameObject.SetActive(false);
                return;
            }
            if (ControlsOpen && (menu==null || !menu.root.gameObject.activeSelf)) PositionMenu();
            string status=Status;
            bool show=!ControlsOpen && (status.Length>0 || CaptionsVisible);
            if (!show)
            {
                if (subtitles!=null) subtitles.root.gameObject.SetActive(false);
                return;
            }
            string heading=status.Length>0 ? "PULSE" : Speaker;
            string message=status.Length>0 ? status : Caption;
            if (subtitles==null)
            {
                subtitles=new PulseSurface(transform,"Conversation captions",Vector3.zero,.00134f,744,152);
                speaker=subtitles.Print("Speaker","",22,5,696,42,26,Mint,true);
                line=subtitles.Print("Words","",22,45,696,99,28,Paper,false,TextAnchor.UpperLeft,true);
                subtitles.root.gameObject.SetActive(false);
            }
            if (lastText==message && lastTitle==heading && subtitles.root.gameObject.activeSelf) return;
            lastText=line.text=message;
            lastTitle=speaker.text=heading;
            var gaze=eye.rotation;
            subtitles.root.SetPositionAndRotation(eye.position+gaze*new Vector3(0,-.474f,1.51f),gaze);
            subtitles.root.gameObject.SetActive(true);
        }
    }
}
