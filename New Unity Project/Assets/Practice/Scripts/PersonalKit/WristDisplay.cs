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
        readonly Text[] time=new Text[2],button=new Text[2];
        readonly int[] last={-2,-2};
        readonly string[] state=new string[2];

        internal void Release()=>watch.Release();

        void Install(int side)
        {
            var dial=new PulseSurface(watch.Frame,"Elapsed time",Vector3.zero,WristMount.Scale,240,240);
            dial.Frame(thickness:3f);
            dial.Print("Brand","PULSE",4,13,232,43,35,Mint,true,TextAnchor.MiddleCenter);
            time[side]=dial.Print("Clock","",0,57,240,88,69,Paper,true,TextAnchor.MiddleCenter);
            dial.Strip("Key",8,154,224,78,Sea);
            button[side]=dial.Print("Command","",8,154,224,78,43,Paper,true,TextAnchor.MiddleCenter);
            last[side]=-2;
            state[side]=null;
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
            // The label lives on the canvas beneath the glance frame. Comparing
            // its direct parent with Frame would build a new dial every visible frame.
            if (!time[index] || !time[index].transform.IsChildOf(watch.Frame)) Install(index);
            int seconds=room.CaseOpen?Mathf.Clamp(Mathf.FloorToInt(room.elapsed),0,5999):-1;
            if (seconds!=last[index])
            {
                last[index]=seconds;
                time[index].text=seconds<0?"--:--":$"{seconds/60:00}:{seconds%60:00}";
            }
            bool pending=room.Talk.WaitingForCall;
            bool connected=room.encounter!=null && room.encounter.Has("call");
            bool active=!pending && !connected;
            string status=pending ? "Wait" : connected ? "On line" : index==0 ? "X  Phone" : "A  Phone";
            if (status!=state[index])
            {
                state[index]=button[index].text=status;
                button[index].color=active ? Mint : Paper;
            }
            watch.Unit.SetControl(active && current.lower?1f:0f);
            return active?1<<index:0;
        }
    }
}
