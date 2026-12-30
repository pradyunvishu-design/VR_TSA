using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.XR;

namespace UnityEngine.XR
{
    public static class XRSettings { public static bool isDeviceActive; }
    public class XRDisplaySubsystem { public bool running; }
}

namespace UnityEngine
{
    public class DefaultExecutionOrder:Attribute { public DefaultExecutionOrder(int n){} }
    public class Camera:MonoBehaviour { public static Camera main=new(); public bool stereoEnabled; }
    public enum KeyCode { Escape, Return }
    public static class SubsystemManager
    {
        internal static readonly XRDisplaySubsystem sample=new();
        public static void GetSubsystems(List<XRDisplaySubsystem> displays)=>displays.Add(sample);
    }
}

namespace First180.Practice
{
    static class PracticeInput
    {
        internal static bool escape,enter;
        internal static bool Down(KeyCode key)=>key==KeyCode.Escape?escape:enter;
    }
    public class SpatialPanel:MonoBehaviour { public bool DesktopReport=true; }
    public class TreatmentManager:MonoBehaviour {}
    sealed class RecordingView
    {
        public RecordingView(Camera lens,PracticeRoom room,TreatmentManager care) {}
        public bool Establish(RecordingPart part,double local)=>!VRInteractionManager.Active;
    }
    sealed class RecordingResponder
    {
        public PracticeRoom room;
        public RecordingResponder(PracticeRoom room,TreatmentManager care,RecordingView view)=>this.room=room;
    }
    // The separate care fixture tests the real input sequence. Here a room
    // intentionally emits an unsuccessful record to test the driver's lifecycle.
    sealed class RecordingSequence:IDisposable
    {
        readonly PracticeRoom room;
        internal static bool blocked;
        public RecordingSequence(VisitPlan plan,RecordingResponder sender)=>room=sender.room;
        public bool Done {get;private set;}
        public void Dispose()=>Done=true;
        public void Step(float dt)
        {
            if(blocked) throw new InvalidOperationException("Blocked treatment");
            room.elapsed+=dt;
            if(room.elapsed<3) return;
            room.encounter.Note("timeout",room.elapsed,"Lifecycle check",ActionKind.Milestone);
            room.result=room.encounter.Finish(room.elapsed,true);
            room.session.Record(room.result);
            Done=true;
        }
    }

    internal sealed partial class RecordingDirector
    {
        internal static void Scenarios(Action<bool,string> check)
        {
            int attempts=0;
            foreach(string mode in new[]{"finish","cancel","stereo","active","subsystem","switch","defocus",
                "pause","blocked","slow","missing","replaced","noReturn","noOwner","badLobby","speed"})
            {
                bool clean=mode is "finish" or "slow";
                int passes=mode=="cancel"?11:1;
                for(int cut=0;cut<passes;cut++)
                {
                    Time.realtimeSinceStartupAsDouble=200;
                    Time.timeScale=1;
                    Application.isFocused=true;
                    Debug.latest="";
                    Debug.errors=0;
                    Camera.main=new();
                    SceneManager.returnNull=false;
                    PracticeInput.escape=PracticeInput.enter=RecordingSequence.blocked=false;
                    SubsystemManager.sample.running=VRInteractionManager.Active=XRSettings.isDeviceActive=false;
                    var owner=new PracticeSession();
                    owner.Activate();
                    var hub=new PracticeRoom { scenarioId=-1,session=owner,Paused=true };
                    active=hub;
                    display=new SpatialPanel();
                    Application.streamed=false;
                    check(!TryBegin(hub) && hub.Paused,"Missing build scene");
                    Application.streamed=true;
                    SubsystemManager.sample.running=true;
                    check(!TryBegin(hub) && hub.Paused && !owner.Presenting,"Active display started desktop playback");
                    SubsystemManager.sample.running=false;
                    check(TryBegin(hub) && !TryBegin(hub) && !hub.Paused,"Start only once");
                    var driver=(RecordingDirector)GameObject.added;
                    int requests=0,elapsed=0,errors=0,pendingFrames=0;
                    bool changed=false;
                    while(owner.Presenting && elapsed++<8000)
                    {
                        Time.realtimeSinceStartupAsDouble+=.05;
                        var run=driver.run;
                        if (owner.Pending)
                        {
                            if (++pendingFrames==4)
                            {
                                pendingFrames=0;
                                ++requests;
                                var part=run.Part;
                                if (mode=="slow") Time.realtimeSinceStartupAsDouble+=2;
                                if (mode=="missing" || mode=="noReturn" && owner.OutOfTake && errors<3)
                                {
                                    if (mode=="missing" && errors>0)
                                    {
                                        owner.EndLoad();
                                        owner.loadingHub=new LobbyConnections{Ready=true};
                                    }
                                    else
                                    {
                                        ++errors;
                                        SceneManager.returnNull=true;
                                        owner.EndMissing();
                                        SceneManager.returnNull=false;
                                    }
                                }
                                else
                                {
                                    owner.EndLoad();
                                    Camera.main=new();
                                    int id=owner.OutOfTake?-1:part.place;
                                    var loaded=new PracticeRoom {scenarioId=id,session=owner};
                                    active=loaded;
                                    if (id==-1)
                                    {
                                        owner.loadingHub=new LobbyConnections{Ready=true};
                                        if (owner.OutOfTake && !changed && mode is "noOwner" or "badLobby")
                                        {
                                            changed=true;
                                            if (mode=="noOwner") owner.loadingHub=null;
                                            else owner.loadingHub.Ready=false;
                                        }
                                    }
                                    else
                                    {
                                        owner.loadingHub=null;
                                        loaded.Visit=owner.DrawVisit(id,IncidentBounds.Standard);
                                        loaded.encounter=new Encounter(id,part.Assessment,loaded.Visit.CreateDefinition(180));
                                        owner.RegisterVisit(loaded.Visit,loaded.encounter);
                                    }
                                }
                            }
                        }
                        else if (active is PracticeRoom pending && driver.view!=null && driver.timeline.Local>1)
                            pending.EmergencyActive=run.Part.ExpectsRecord;
                        if (mode=="cancel" && run.Index==cut && owner.Pending) PracticeInput.escape=true;
                        if (driver.view!=null && driver.timeline.Local>.3 && !driver.leaving)
                        {
                            switch(mode)
                            {
                                case "stereo": Camera.main.stereoEnabled=true;break;
                                case "subsystem": SubsystemManager.sample.running=true;break;
                                case "active": XRSettings.isDeviceActive=true;break;
                                case "switch": VRInteractionManager.Active=true;break;
                                case "defocus": driver.OnApplicationFocus(false);break;
                                case "pause": driver.OnApplicationPause(true);break;
                                case "blocked": RecordingSequence.blocked=true;break;
                                case "speed": Time.timeScale=.6f;break;
                                case "replaced": Camera.main=new();break;
                                case "noReturn": case "noOwner": case "badLobby": PracticeInput.escape=true;break;
                            }
                        }
                        PracticeInput.enter=driver.returnFault;
                        driver.LateUpdate();
                        PracticeInput.escape=false;
                    }
                    check(!owner.Presenting && !driver.started && !owner.loading && requests>=2 &&
                        owner.best[0]==0 && PlayerPrefs.Writes==0 && owner.results.Count==0 &&
                        !string.IsNullOrWhiteSpace(Debug.latest),"Recovery "+mode+" "+cut);
                    check(clean==driver.completed,"Misreported completion "+mode+" "+cut);
                    if(clean)
                    {
                        check(requests==12 && driver.run.Complete && driver.run.Coaching!=null &&
                            driver.timeline.Head>=150 && driver.timeline.Head<150.06,"Incomplete "+mode);
                        check((mode=="slow")== (driver.timeline.Drift>0),"Unreported overrun");
                    }
                    check(Debug.errors==(mode is "blocked" or "missing"?1:0),"Unexpected exception "+mode);
                    ++attempts;
                }
            }
            Time.timeScale=1;
            VRInteractionManager.Active=XRSettings.isDeviceActive=SubsystemManager.sample.running=false;
            Console.WriteLine($"PASS {attempts} driver runs including cancellation at every load and recovery without credit");
        }
    }
}
