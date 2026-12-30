using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    [DisallowMultipleComponent]
    public sealed class GalleryStations : MonoBehaviour
    {
        readonly GalleryRecord marks=new GalleryRecord();
        readonly Image[] fills=new Image[5];
        readonly Text[] percentages=new Text[5];
        readonly Image[] rails=new Image[5];
        readonly SpatialButton[] modules=new SpatialButton[5];
        PracticeSession session;
        PracticeRoom hub;
        TreatmentManager care;
        Text count, hint, begin, index, itemName, description, controls;
        SpatialButton certification;
        PulseSurface progress, tools;
        ResponseKit kit;
        int previous=-100;
        float refresh;
        public bool ProgressReady => progress!=null;
        public bool CounterReady => tools!=null && kit;
        public ResponseKit DemoKit => kit;
        public SpatialButton Certification => certification;
        public SpatialButton Module(int id) => (uint)id<5 ? modules[id] : null;
        public int Mastered => marks.Count;

        internal static GalleryStations Install(PracticeRoom host,Scene scene)
        {
            if (!host || host.scenarioId>=0 || !scene.isLoaded) return null;
            if (host.TryGetComponent<GalleryStations>(out var present)) return present;
            var stations=host.gameObject.AddComponent<GalleryStations>();
            stations.hub=host;
            stations.session=PracticeSession.Get();
            stations.care=host.GetComponent<TreatmentManager>();
            stations.BuildRecord(scene);
            if (stations.care) stations.BuildCounter(scene);
            stations.Refresh();
            Physics.SyncTransforms();
            return stations;
        }

        static Transform Place(Scene scene,string name,float x,float angle)
        {
            var root=new GameObject(name);
            SceneManager.MoveGameObjectToScene(root,scene);
            var t=root.transform;
            t.SetPositionAndRotation(new Vector3(x,0,-1.462f),Quaternion.Euler(0,angle,0));
            return t;
        }

        static void Solid(Transform t,Vector3 centre,Vector3 size)
        {
            var b=t.gameObject.AddComponent<BoxCollider>();
            b.center=centre;
            b.size=size;
        }

        bool Selectable => hub && session && !hub.Suspended && !session.dashboard && !session.certification;

        void BuildRecord(Scene scene)
        {
            var stand=Place(scene,"Gallery | training record",-5.325f,-44f);
            if (!ExhibitDesign.InstallProgress(stand)) { Destroy(stand.gameObject); return; }
            Solid(stand,new Vector3(0,.395f,0),new Vector3(2.370f,.790f,.880f));
            Solid(stand,new Vector3(0,1.480f,-.086f),new Vector3(2.3f,1.38f,.44f));
            var s=progress=new PulseSurface(stand,"Live training record",new Vector3(0,1.470f,-.328f),
                .002f,1024,576);
            s.Picture("PULSE",22,19,172,48,Resources.Load<Texture2D>("PulseWordmark"));
            s.Strip("Divider",216,22,2,44,Hairline);
            s.Print("Title","Training record",242,12,400,60,37,Paper,true);
            count=s.Print("Progress","",650,12,340,60,27,Mint,true,TextAnchor.MiddleRight);
            for(int i=0;i<5;i++)
            {
                int id=i;
                float y=84+74*i;
                var data=ScenarioCatalog.All[i];
                modules[i]=s.Press("Start "+data.location,22,y,980,68,i%2==0?Deep:Sea,
                    ()=>{ if(Selectable) session.StartTraining(id); });
                rails[i]=s.Strip("Completion rail",22,y,5,68,Hairline);
                s.Print("Room number","0"+(i+1),44,y,55,68,25,Dim,true);
                s.Print("Scenario",data.title,102,y,388,68,28,Paper,true);
                s.Print("Location",data.location,493,y,277,68,21,Dim);
                s.Strip("Maximum",775,y+31,107,6,Hairline);
                fills[i]=s.Strip("Best result",775,y+31,0,6,Mint);
                percentages[i]=s.Print("Percentage","",887,y,94,68,25,Paper,true,TextAnchor.MiddleRight);
            }
            s.Strip("Footer rule",22,466,980,2,Hairline);
            hint=s.Print("Requirement","",32,476,596,85,23,Dim,false,TextAnchor.MiddleLeft,true);
            certification=s.Press("Certification access",650,483,352,70, new Color32(14,94,84,255),
                ()=>{ if(Selectable && session.CanCertify) session.StartCertification(); });
            begin=s.Print("Certification","",658,483,336,70,25,Paper,true,TextAnchor.MiddleCenter);
        }

        void BuildCounter(Scene scene)
        {
            var counter=Place(scene,"Gallery | working equipment counter",5.325f,44f);
            if (!ExhibitDesign.InstallEquipment(counter)) { Destroy(counter.gameObject); return; }
            Solid(counter,new Vector3(0,.440f,0),new Vector3(2.440f,.880f,.900f));
            Solid(counter,new Vector3(.780f,1.171f,.316f),new Vector3(.800f,.582f,.120f));
            kit=care.InstallDemonstrator(hub,counter);
            var s=tools=new PulseSurface(counter,"Kit monitor",new Vector3(.780f,1.229f,.242f),
                .001f,704,352);
            s.Print("Lab","EQUIPMENT   /   PRACTICE",25,14,510,40,25,Mint,true);
            index=s.Print("Inventory","",530,14,146,40,24,Dim,true,TextAnchor.MiddleRight);
            s.Strip("Rule",25,67,654,2,Hairline);
            itemName=s.Print("Item","",25,76,654,76,46,Paper,true);
            description=s.Print("Purpose","",25,150,654,105,31,Dim,false,TextAnchor.UpperLeft,true);
            s.Strip("Control rail",0,260,704,92,Sea);
            controls=s.Print("Action","",25,263,654,84,27,Mint,true,TextAnchor.MiddleLeft,true);
        }

        void Update()
        {
            if (Time.unscaledTime<refresh) return;
            refresh=Time.unscaledTime+.15f;
            Refresh();
        }

        internal void Refresh()
        {
            if (progress!=null && marks.Read(session.best))
            {
                count.text=marks.Count+" / 5 mastered";
                for(int i=0;i<5;i++)
                {
                    int best=marks.At(i);
                    rails[i].color=best==100?Mint:best>0?Brass:Hairline;
                    fills[i].color=best==100?Mint:Brass;
                    ResizeBar(fills[i],1.07f*best);
                    percentages[i].text=best+"%";
                    percentages[i].color=best==100?Mint:Paper;
                }
                certification.SetAvailable(marks.Available);
                begin.color=marks.Available?Paper:Dim;
                begin.text=marks.Available?"Start certification":"Certification locked";
                hint.text=marks.Hint;
            }
            if (tools==null) return;
            bool vr=VRInteractionManager.Active;
            int slot=!kit ? -4 : !kit.Open ? kit.Opening<=.001f ? -3 : -2 : -1;
            if(kit && care.held)
                for (int i=0;i<6;++i)
                    if (kit.Item(i)==care.held) { slot=i; break; }
            int state=slot+(vr ? 20 : 0);
            if (previous==state) return;
            previous=state;
            index.text=slot<0 ? "6 ITEMS" : (slot+1)+" / 6";
            itemName.text=slot switch
            {
                -4=>"Counter offline", -3=>"Response kit", -2=>"Case latch", -1=>"Choose a tool",
                _=>GalleryRecord.Equipment(slot)
            };
            description.text=slot switch
            {
                -4=>"Use a training exhibit to practice with equipment.",
                -3=>"Explore the equipment here before you enter a room.",
                -2=>"The lid moves with your hand. Release to settle it.",
                -1=>"Pick up any item to see its purpose. This station is unscored.",
                _=>GalleryRecord.Explain(slot)
            };
            controls.text=slot switch
            {
                -4=>"Five exhibits are available in the gallery.",
                -3=>vr?"Lift the handle with grip or point and press the trigger.":"Click the handle or aim at it and press E.",
                -2=>"Wait for the lid to settle.",
                -1=>vr?"Grip an item to pick it up.":"Aim at an item and press E.",
                _=>vr?"Turn your wrist to inspect. Release grip to return.":"Hold F to inspect. Press Q to return."
            };
        }
    }
}
