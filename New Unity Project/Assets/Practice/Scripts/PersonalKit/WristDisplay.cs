using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    // Keep the screen on the actual glass. The phone is still available on
    // the full-size panel. Neither looking at the timer nor touching the
    // physical housing makes a call or changes the player's score.
    internal sealed class WristDisplay
    {
        readonly WristMount watch=new WristMount();
        readonly Text[] time=new Text[2],button=new Text[2],heading=new Text[2];
        readonly int[] last={-2,-2};
        readonly string[] state=new string[2],hint=new string[2];

        internal void Release()=>watch.Release();

        void Install(int side)
        {
            var dial=new PulseSurface(watch.Frame,"Elapsed time",Vector3.zero,WristMount.Scale,240,240);
            dial.Strip("Accent",12,8,216,5,Mint);
            heading[side]=dial.Print("Brand","PULSE",4,15,232,43,35,Mint,true,TextAnchor.MiddleCenter,true);
            time[side]=dial.Print("Clock","",0,57,240,88,69,Paper,true,TextAnchor.MiddleCenter);
            dial.Strip("Key",5,154,230,78,Sea);
            button[side]=dial.Print("Command","",6,154,228,78,43,Mint,true,TextAnchor.MiddleCenter);
            last[side]=-2;
            state[side]=null;
            hint[side]="";
        }

        // Training only. The full lesson is a sentence and is already on the care
        // board, so the 24 mm glass carries just the step title. Selection stages,
        // a wrong patient and an unfinished injector check show no step.
        static string TrainingHint(PracticeRoom room)
        {
            var visit=room.encounter;
            if (visit==null || room.Assessment || !CareFocus.Isolate(room.EmergencyActive,room.CaseOpen,
                room.Suspended,room.SelectingPatient,room.SelectingCondition,visit.SelectedPatient) ||
                room.GuardOutstanding(out _)) return "";
            string kind=CareFocus.Kind(visit.NextAction);
            return kind.Length==0?"":CareFocus.Title(kind);
        }

        // Two title lines borrow height from the clock. Without a hint, both
        // fields return to the original certification layout.
        void ShowHint(int side,string value)
        {
            if (hint[side]==value) return;
            hint[side]=value;
            bool on=value.Length>0;
            heading[side].text=on?value:"PULSE";
            Fit(heading[side],15,on?82:43,on?33:35);
            Fit(time[side],on?98:57,on?54:88,on?45:69);
        }

        static void Fit(Text field,float y,float height,int pixels)
        {
            var area=field.rectTransform;
            area.anchoredPosition=new Vector2(area.anchoredPosition.x,-y);
            area.sizeDelta=new Vector2(area.sizeDelta.x,height);
            field.fontSize=pixels;
        }

        internal int Sample(ControllerHands hands,ControllerLayout layout,Transform head,PracticeRoom room,
            bool available,float dt)
        {
            int index=layout.Usable(0)?0:1;
            if (!room || !room.Talk || !layout.Usable(index)) { Release(); return 0; }
            if (!watch.Bind(hands[index],index==0)) return 0;
            HandInput current=layout[index];
            available &= !current.grip && !current.trigger && !current.upper && !current.stick &&
                !room.Talk.OwnsInput && !room.Talk.MicrophoneActive;
            if (!watch.Sample(head,available,dt)) return 0;
            var delta=watch.Frame.position-head.position;
            if (Physics.Raycast(head.position,delta,out _,delta.magnitude-.03f,
                Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore))
            {
                watch.Sample(head,false,dt);
                return 0;
            }
            if (!time[index] || time[index].transform.parent!=watch.Frame) Install(index);
            int seconds=room.CaseOpen?Mathf.Clamp(Mathf.FloorToInt(room.elapsed),0,5999):-1;
            if (seconds!=last[index])
            {
                last[index]=seconds;
                time[index].text=seconds<0?"--:--":$"{seconds/60:00}:{seconds%60:00}";
            }
            string status=room.Talk.WaitingForCall ? "WAIT" :
                room.encounter!=null && room.encounter.Has("call") ? "ON LINE" : index==0?"X PHONE":"A PHONE";
            if (status!=state[index]) state[index]=button[index].text=status;
            ShowHint(index, TrainingHint(room));
            bool active=status=="X PHONE" || status=="A PHONE";
            watch.Unit.SetControl(active && current.lower?1f:0f);
            return active?1<<index:0;
        }
    }
}
