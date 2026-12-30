using System;
using System.Linq;
using UnityEngine;
using UnityEngine.XR;
using First180.Practice;
using Scene = UnityEngine.Object;

static partial class CareChecks
{
    static int checks;
    static void Expect(bool yes, string detail)
    {
        ++checks;
        if (!yes) throw new Exception(detail);
    }

    sealed class Drill
    {
        internal readonly TreatmentManager care = new();
        internal TreatmentTool tool;
        internal readonly PracticeRoom room = new();
        internal readonly Transform grip = new(), other = new();
        internal readonly Camera eye = new();
        internal readonly TreatmentTarget thigh, upper, stranger, scapula, belly, wound, strap;
        internal Encounter attempt => room.encounter;
        internal readonly float dt;
        internal readonly int rate;

        internal TreatmentTarget Place(Vector3 point, int id, params string[] actions)
        {
            var site = new TreatmentTarget { actions = actions, patientId = id };
            site.transform.position = point;
            Scene.scene.Add(site);
            return site;
        }
        internal Drill(bool cert = false, bool tracked = false, int hz = 90, int scenario = 0,
            string action = "epinephrine", int chosen = 0, bool safe = true, bool assist = false, int seed = 180)
        {
            rate = hz;
            dt = 1f/hz;
            Physics.barrier = null;
            Scene.scene.Clear();
            VRInteractionManager.Active = tracked;
            PracticeSession.Get().oneHand = assist;
            PracticeSession.Get().vibration = true;
            PracticeInput.auxiliary = false;
            foreach (var device in InputDevices.pair) device.pulses = 0;
            Camera.main = eye;
            eye.transform.position = new Vector3(0,1.42f,0);
            eye.transform.parts.Add(eye);
            room.Visit = EmergencyDirector.Rehearse(scenario,cert,seed);
            room.encounter = new Encounter(scenario,cert,room.Visit.CreateDefinition(180));
            room.Primary.Course = new PatientCourse(room.Visit);
            room.Primary.Course.Begin();
            room.patients[0].transform.position = new Vector3(0,0,1.05f);
            if (chosen >= 0) attempt.ChoosePatient(chosen,0);
            if (safe) attempt.Perform("safety",0);
            var actor = room.CastStage.actor;
            actor.sockets["Thigh_R"] = new Transform { position = new(.15f,.70f,1) };
            actor.sockets["Thigh_L"] = new Transform { position = new(-.15f,.70f,1) };
            thigh = Place(new(.23f,.7f,1.05f),0,"epinephrine");
            upper = Place(new(0,1.36f,1.05f),0,"monitor","safety");
            stranger = Place(new(.32f,1.25f,1.15f),1,"epinephrine");
            scapula = Place(new(0,1.37f,1.22f),0,"backblows");
            belly = Place(new(0,1.03f,.88f),0,"thrusts");
            wound = Place(new(-.32f,1.01f,.77f),0,"pressure");
            strap = Place(new(-.34f,1.28f,.92f),0,"tourniquet");
            care.transform.parts.Add(room);
            room.transform.parts.Add(care);
            tool = new TreatmentTool { name = "Trainer", actionId = action };
            tool.InitForTest();
        }
        internal void Switch(string action)
        {
            care.Release();
            tool = new TreatmentTool { name=action, actionId=action };
            tool.InitForTest();
            Grab();
        }

        internal void Grab()
        {
            care.Grab(tool, VRInteractionManager.Active ? grip : eye.transform);
            Expect(care.held == tool && tool.Held && (tool.StationGrip ? !tool.Art : tool.Art.held), "Grip did not attach");
        }
        internal void Aim(TreatmentTarget site, bool press, bool auxiliary = false, int count = 1)
        {
            var ray = new Ray(eye.transform.position,(site.transform.position-eye.transform.position).normalized);
            for (int i = 0; i < count; ++i)
            {
                room.elapsed += dt;
                PracticeInput.auxiliary = auxiliary;
                care.Point(ray, null, press, dt);
                if (room.Assessment) Expect(room.coaching == 0, "Unexpected instruction");
            }
            PracticeInput.auxiliary = false;
        }
        internal void Uncap()
        {
            Aim(upper,false,true);
            Aim(upper,false,false,rate/2);
            Expect(care.DeviceState == "Ready" && tool.Art.detached, "No desktop cap action");
        }
        internal void Xr(bool trigger, bool support, int count = 1, int side = 0, bool hasOther = true)
        {
            for (int i=0; i<count; ++i)
            {
                room.elapsed += dt;
                care.Tracked(side,grip,hasOther ? other : null,trigger,support,dt);
            }
        }
        internal void Pinch(int side)
        {
            grip.rotation = Quaternion.Euler(11,47,23);
            grip.position = new(.15f,1.23f,.32f);
            Expect(care.UsingSupport(), "Need support");
            Xr(false,true,1,side,false);
            Expect(care.DeviceState == "Covered", "Can pinch without hand");
            Xr(false,false,1,side);
            other.position = tool.Art.CapGrip.position - other.forward*.08f;
            Xr(false,true,1,side);
            Expect(care.DeviceState == "Pulling", "Pinch did not connect");
            // A common translation of both hands must not count as a pull.
            other.position += .24f * Vector3.left;
            grip.position += .24f * Vector3.left;
            Xr(false,true,1,side);
            Expect(care.DeviceState == "Pulling" && tool.Art.stroke < .0001f, "World space pull");
            other.position -= grip.forward * .06f;
            Xr(false,true,1,side);
            Xr(false,false,1,side);
            Expect(care.DeviceState == "Ready" && !care.UsingSupport() && tool.Art.detached, "Pull failed");
        }
        internal void Touch(Vector3 spot, float angle = -90)
        {
            grip.rotation = Quaternion.Euler(0,angle,0);
            grip.position += spot - tool.Contact.position;
        }
        internal void DesktopHold(bool direct = false)
        {
            void Press()
            {
                if (direct) care.Use(thigh, true, dt);
                else Aim(thigh, true);
            }
            Expect(tool.Desktop && care.DeviceState == "Ready", "Desktop trainer ready");
            for (int i = 0; i < Mathf.CeilToInt(rate * .10f) && care.DeviceState == "Ready"; ++i)
                Press();
            Expect(care.DeviceState == "Activated" && care.ActivationSeconds == 0f, "Click begins the hold");
            Expect(Vector3.Distance(tool.Contact.position, thigh.transform.position) < .0001f,
                "Click before desktop contact");
            for (int i = 1; i < rate * 3; ++i) Press();
            Expect(care.DeviceState == "Activated" && !attempt.Has("epinephrine"), "Hold shortened by travel");
            Press();
            Expect(care.ActivationSeconds == 3f && care.DeviceState == "Lift", "Full three seconds after click");
        }
        internal void FinishHold()
        {
            DesktopHold();
            Expect(care.DeviceState=="Lift" && attempt.Has("epinephrine"), "No response after completed hold");
            Aim(thigh,false);
            Expect(care.DeviceState=="Guard" && tool.Art.guard, "Guard did not extend");
            Aim(thigh,false,true);
            Expect(attempt.Has("epinephrine") && care.DeviceState=="Spent", "No inspection");
        }
    }

    static void Main()
    {
        InjectorChecks();
        AirwayChecks();
        HandActions();
        AimChecks();
        PressureChecks();
        BandChecks();
        TrailChecks();
        RecoveryChecks();
        PocketChecks();
        VisualChecks();
        RecordingGestures();
        SequenceChecks();
        Console.WriteLine("PASS " + checks + " procedure routing checks using managed scene doubles");
    }
}
