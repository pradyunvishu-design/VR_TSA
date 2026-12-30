// Link just the production witness handset partial. The movement envelope is
// checked separately against the actual two-level skinned FBXs in Blender.
using System;
using UnityEngine;

namespace UnityEngine
{
    public readonly struct Vector2
    {
        public readonly float x,y;
        public Vector2(float x,float y) { this.x=x; this.y=y; }
    }

    public sealed class SkinnedMeshRenderer : MonoBehaviour
    {
        public bool isVisible=true, enabled=true, forceRenderingOff=false;
    }
}

namespace First180.Practice
{
    enum VenueActivity { Phone, Working }
    enum WitnessDuty { Call, Answer }

    sealed class RoomTalk : MonoBehaviour { public bool CanCommunicate=true; }
    sealed class Encounter
    {
        public bool Connected=false;
        public bool Has(string action) => action=="call" ? Connected : throw new Exception("Unexpected query");
    }
    sealed class PracticeRoom : MonoBehaviour
    {
        public RoomTalk Talk=new();
        public Encounter encounter=new();
        public bool EmergencyActive=true;
    }

    sealed class CastMember { public bool Adult=true; }
    sealed class WitnessResponse { public WitnessDuty Duty=WitnessDuty.Call; }
    sealed class CrowdBystander : MonoBehaviour
    {
        public PulseCastActor Cast;
        public WitnessResponse Response=new();
    }
    sealed class FieldInstrument : MonoBehaviour
    {
        public static int Created;
        public static bool Missing;
        public bool Connected;
        public static FieldInstrument Create(string id,Transform parent)
        {
            if (id!="call" || !parent) throw new Exception("Unexpected model or parent");
            Created++;
            if (Missing) return null;
            var visual=new FieldInstrument();
            visual.transform.SetParent(parent,false);
            return visual;
        }
        public void SetCallActive(bool value)
        {
            if (value==Connected) throw new Exception("Repeated screen change");
            Connected=value;
        }
    }

    public sealed partial class PulseCastActor : MonoBehaviour
    {
        class Pose { public bool Valid=true, Carry=false; public Vector3? Reach=null; }
        class Arm
        {
            public Transform marker=new();
            public Vector3 Palm => wrist.position+wrist.forward*span;
            public float span=.071f;
            public Quaternion align=Quaternion.identity;
            public Transform wrist;
        }

        readonly PracticeRoom room=new();
        readonly Transform Anchor=new();
        readonly CastMember Member=new();
        readonly SkinnedMeshRenderer nearView=new(),distanceView=new() { isVisible=false };
        readonly Transform head=new() { position=new(.3f,1.57f,-.22f) };
        readonly Transform chest=new() { position=new(.3f,1.16f,-.22f) };
        readonly Transform rightHand=new(),rightUpperArm=new(),rightForearm=new();
        readonly Arm venueRight=new();
        readonly Pose armPose=new();
        readonly Vector3 acrossBody=Vector3.right, Facing=Vector3.forward;
        readonly Quaternion headAlignment=Quaternion.identity;
        Transform patient, heldItem;
        string character="Amara";
        VenueActivity activity=VenueActivity.Phone;
        float localSeconds, activityEnd=11.9f;
        bool seated=false;
        static int checks;

        static float Ease(float t)
        {
            t=Mathf.Clamp01(t);
            return t*t*(3-2*t);
        }
        static void Reach(Transform upper,Transform elbow,Transform hand,Vector3 goal,Vector3 hint,float blend)
        {
            hand.position=Vector3.Lerp(hand.position,goal,blend);
        }

        PulseCastActor()
        {
            venueRight.wrist=rightHand;
            Anchor.parts.Add(new CrowdBystander { Cast=this });
        }

        bool Visible => witnessPhone && witnessPhone.gameObject.activeSelf;
        static void Require(bool ok, string message)
        {
            checks++;
            if (!ok) throw new Exception(message);
        }

        void Frame(float t)
        {
            localSeconds=t;
            CheckWitnessPhone();
            head.rotation=rightHand.rotation=Quaternion.identity;
            rightHand.position=new Vector3(.56f,.76f,-.22f);
            if (activity==VenueActivity.Phone) AnimateWitnessPhone(t);
            AlignWitnessPhone();
        }

        void Run(int hz)
        {
            int count=FieldInstrument.Created;
            for (int i=0;i<=12*hz;i++)
            {
                float t=(float)i/hz;
                room.encounter.Connected=t>=4.5f;
                Frame(t);
                bool visible=t>=.12f && activityEnd-t>=.12f;
                Require(Visible==visible,"Handset outside the active motion window");
                Require(phoneConnected==(visible && room.encounter.Connected),"Simulated connection indicator");
                if (!visible) continue;
                Require(witnessPhone.transform.parent==transform,"Detached prop");
                Require(Vector3.Distance(witnessPhone.transform.position,venueRight.Palm)<.066f,"Detached grip");
                if (t>=1.25f && activityEnd-t>=1.25f)
                {
                    Vector3 expected=head.position+Vector3.right*PhoneFit.x+Vector3.forward*.091f-Vector3.up*.016f;
                    Require(Vector3.Distance(venueRight.Palm,expected)<.0001f,"Receiver at cheek");
                }
            }
            Require(FieldInstrument.Created==count+1,"Repeated creation on a call");
        }

        static void DriverChecks()
        {
            var actor=new PulseCastActor();
            int start=FieldInstrument.Created;
            actor.Frame(1.5f);
            Require(actor.Visible && !actor.witnessPhone.Connected,"Connecting");
            actor.room.encounter.Connected=true;
            actor.Frame(2f);
            Require(actor.witnessPhone.Connected,"Connected");
            var phone=actor.witnessPhone;

            void Cycle(Action<bool> flip,string reason,bool early=true)
            {
                flip(true);
                actor.CheckWitnessPhone();
                if (early) Require(!actor.Visible,reason+" before pose throttle");
                actor.Frame(2f);
                Require(!actor.Visible && !actor.phoneConnected && !phone.Connected,reason);
                flip(false);
                actor.Frame(2f);
                Require(actor.Visible && actor.witnessPhone==phone && actor.phoneConnected,"Resume after "+reason);
            }

            var role=actor.phoneCaller;
            var response=role.Response;
            Cycle(v=>actor.room.Talk.CanCommunicate=!v,"suspension or talk cutoff");
            Cycle(v=>actor.room.Talk.gameObject.SetActive(!v),"disabled communication");
            Cycle(v=>actor.room.EmergencyActive=!v,"outside emergency");
            Cycle(v=>role.gameObject.SetActive(!v),"disabled caller");
            Cycle(v=>role.Response=v?null:response,"unassigned witness");
            Cycle(v=>response.Duty=v?WitnessDuty.Answer:WitnessDuty.Call,"changed duty");
            Cycle(v=>role.Cast=v?null:actor,"another actor");
            Cycle(v=>actor.Member.Adult=!v,"age eligibility");
            Cycle(v=>actor.seated=v,"seated");
            Cycle(v=>actor.patient=v?new Transform():null,"patient");
            Cycle(v=>actor.activity=v?VenueActivity.Working:VenueActivity.Phone,"other activity");
            Cycle(v=>actor.nearView.enabled=!v,"renderer disabled");
            Cycle(v=>actor.nearView.gameObject.SetActive(!v),"body hidden");
            Cycle(v=>actor.nearView.forceRenderingOff=v,"renderer forced off");
            Cycle(v=>actor.nearView.isVisible=!v,"culled");
            Cycle(v=>actor.heldItem=v?new Transform():null,"busy hands",false);
            Cycle(v=>actor.armPose.Carry=v,"carrying",false);
            Cycle(v=>actor.armPose.Reach=v?Vector3.zero:null,"picking up",false);
            Cycle(v=>actor.armPose.Valid=!v,"missing pose",false);

            actor.nearView.isVisible=false;
            actor.distanceView.isVisible=true;
            actor.Frame(3f);
            Require(actor.Visible,"Distant mesh selected");
            actor.OnDisable();
            Require(!actor.Visible && !phone.Connected,"Disabled model left live handset");
            actor.Frame(3f);
            actor.StowWitnessPhone();
            Require(!actor.Visible && !phone.Connected,"Activity interrupted");
            Require(FieldInstrument.Created==start+1,"Recreated handset after interruption");

            FieldInstrument.Missing=true;
            actor=new PulseCastActor();
            for (int i=0;i<200;i++) actor.Frame(2f);
            Require(!actor.Visible && FieldInstrument.Created==start+2,"Missing asset retry loop");
            FieldInstrument.Missing=false;
            actor=new PulseCastActor();
            actor.venueRight.marker=null;
            actor.Frame(2f);
            Require(!actor.AnimateWitnessPhone(2f) && !actor.Visible,"Legacy pose fallback");
        }

        public static void Main()
        {
            foreach (string who in new[]{"Amara","Evelyn","Sofia","Ethan","Daniel","Marcus","Olivia"})
                foreach (int hz in new[]{30,60,72,90})
                    new PulseCastActor { character=who }.Run(hz);
            DriverChecks();
            Console.WriteLine($"PASS {checks} managed handset lifecycle checks");
        }
    }
}
