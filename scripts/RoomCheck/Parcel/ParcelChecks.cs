using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using First180.Practice;
using UnityEngine;
using UnityEngine.XR;

static class ParcelChecks
{
    static int assertions;
    static void Check(bool passed, string message)
    {
        if (!passed) throw new Exception(message);
        assertions++;
    }

    static void Invoke(Component target, string method) =>
        target.GetType().GetMethod(method, BindingFlags.Instance | BindingFlags.NonPublic).Invoke(target, null);

    enum Input { Mouse, Keyboard, Left, Right }
    sealed class Visit
    {
        public readonly PracticeRoom room = new GameObject("Practice").AddComponent<PracticeRoom>();
        public readonly List<string> cues = new();
        public readonly Transform trolley;
        public readonly MeshRenderer[] east, bridge;
        public readonly Transform[] cards;
        public readonly BoxCollider[] pockets;
        public readonly Transform pointer;
        public readonly PracticePlayer player;
        public readonly VRInteractionManager xr;
        public int Top => cards[0].position.sqrMagnitude > cards[1].position.sqrMagnitude ? 0 : 1;
        public void Tick(float dt)
        {
            room.Layer.Step(dt);
            Invoke(room.Layer,"LateUpdate");
        }
        public void Incident() { room.EmergencyActive = true; room.Layer.Incident(); }

        public Visit(int seed, bool assessment, bool withArt = true, bool withRack = true)
        {
            PracticeRoom.Current = room;
            room.Visit = EmergencyDirector.Rehearse(2, assessment, seed);
            room.LocalCue += (cue, location) => cues.Add(cue);
            room.CastStage = room.gameObject.AddComponent<PulseCastStage>();
            room.CastStage.clerk = new GameObject("Clerk").AddComponent<PulseCastActor>();
            room.gameObject.AddComponent<TreatmentManager>();
            room.gameObject.AddComponent<SpatialPanel>();
            trolley = new GameObject("Loading lane parcel trolley",room.transform).transform;
            trolley.position = new Vector3(.88f,0,2.4f);

            var art = new GameObject("Location art");
            room.roots = withArt ? new[] { art } : Array.Empty<GameObject>();
            var finishes = new GameObject("Venue finishes",art.transform);
            var venue = new GameObject("ParcelExchange", finishes.transform);
            new GameObject("Sorting pallet and floor scale",venue.transform).AddComponent<MeshRenderer>();
            MeshRenderer Carton(string name, Vector3 center)
            {
                var mesh = new GameObject(name,venue.transform).AddComponent<MeshRenderer>();
                mesh.bounds = new Bounds { center = center };
                return mesh;
            }
            east = Enumerable.Range(0,8).Select(i => Carton("Loop East "+i,
                new Vector3(10.79f,1.54f,-22.78f+1.63f*i))).ToArray();
            bridge = Enumerable.Range(0,5).Select(i => Carton("Loop Bridge "+i,
                new Vector3(-8.31f+4.112f*i,4.71f,-10.064f))).ToArray();

            var asset = new GameObject("RiversideFile");
            foreach (string name in new[] { "North Ridge slip","Relay Hall slip","Route index","Dispatch folio","Route rail","Trolley docket" })
                new GameObject(name,asset.transform);
            Resources.model = withRack ? asset : null;
            var rig = new GameObject("Player");
            rig.AddComponent<CharacterController>();
            player = rig.AddComponent<PracticePlayer>();
            player.view = Camera.main = new GameObject("Camera").AddComponent<Camera>();
            xr = rig.AddComponent<VRInteractionManager>();
            xr.head = player.view;
            xr.leftHand = new GameObject("Left").transform;
            xr.rightHand = new GameObject("Right").transform;
            Invoke(xr, "Start");
            room.Mount();
            Check(room.Layer is ParcelActivity, "missing room hook");
            pockets = room.Layer.Contents.GetComponentsInChildren<BoxCollider>().OrderBy(p => p.name).ToArray();
            if (!withArt || !withRack)
            {
                Check(pockets.Length == 0, "invisible rack captured input");
                return;
            }
            Check(pockets.Length == 2 && pockets.All(p => p.isTrigger), "pocket triggers only");
            var model = room.Layer.Contents.Find("Dispatch artwork").Find("RiversideFile");
            cards = new[] { model.Find("North Ridge slip"), model.Find("Relay Hall slip") };
            pointer = model.Find("Route index");
        }

        public void Select(int bay, Input input, float distance = 1.5f)
        {
            Physics.next = new RaycastHit { collider = pockets[bay], distance = distance };
            XRSettings.isDeviceActive = input == Input.Left || input == Input.Right;
            if (XRSettings.isDeviceActive)
            {
                var hand = InputDevices.GetDeviceAtXRNode(input == Input.Left ? XRNode.LeftHand : XRNode.RightHand);
                Invoke(xr, "Update"); // tracked and neutral before a fresh press
                hand.pressed = true;
                Invoke(xr, "Update");
                hand.pressed = false;
                Invoke(xr, "Update");
            }
            else
            {
                PracticeInput.pressE = input == Input.Keyboard;
                PracticeInput.click = input == Input.Mouse;
                Invoke(player, "Update");
                PracticeInput.pressE = PracticeInput.click = false;
            }
        }
    }

    static void TestVisit(int seed, bool assessment, Input input, int fps)
    {
        var v = new Visit(seed, assessment);
        int first = v.Top;
        var before = v.cards[first].position;
        // Measured from the exported pocket labels after applying the carton and stand angles.
        var left = new Vector3(.01070f,.89091f,-18.66191f);
        var right = new Vector3(.15969f,.89091f,-18.47121f);
        Check((v.pockets[0].transform.position-left).sqrMagnitude < 1e-8f &&
              (v.pockets[1].transform.position-right).sqrMagnitude < 1e-8f, "surface trigger centres");
        Check(v.pockets[first].GetComponent<ScenarioProp>().Available(2.1f) &&
              !v.pockets[first].GetComponent<ScenarioProp>().Available(2.11f), "reach boundary");
        v.Select(first,input,2.11f);
        PracticeSession.Get().dashboard = true;
        v.Select(first,input);
        PracticeSession.Get().dashboard = false;
        v.room.TogglePause();
        v.Select(first,input);
        v.Tick(2);
        v.room.TogglePause();
        PracticeSession.Get().loading = true;
        v.Select(first,input);
        PracticeSession.Get().loading = false;
        if (input==Input.Mouse || input==Input.Keyboard)
        {
            v.Select(first,input);
            Check(v.cues.Count==0,"Input held across the load cannot select");
            Invoke(v.player,"Update"); // neutral
            var talk=v.room.Talk=v.room.gameObject.AddComponent<RoomTalk>();
            talk.ControlsOpen=true;
            v.Select(first,input);
            talk.ControlsOpen=false;
            v.Select(first,input);
            Check(v.cues.Count==0,"No click-through while talking or on close");
            Invoke(v.player,"Update"); // neutral
        }
        Check(v.cues.Count == 0 && v.room.Layer.Age == 0, "inactive or beyond reach");

        v.Select(1-first,input);
        v.Tick(.2f);
        Check((v.cards[first].position-before).sqrMagnitude > .001f,"mismatch should move");
        v.Tick(.21f);
        var intro = (ParcelActivity)v.room.Layer;
        Check(intro.IntroMismatch && !intro.IntroDone, "A mismatched slip cannot complete the warm-up");
        Check((v.cards[first].position-before).sqrMagnitude < 1e-10f, "wrong pocket consumed a slip");
        v.Select(first,input);
        v.Select(1-first,Input.Right);
        Check(v.cues.SequenceEqual(new[] {"parcel.paper_lift","parcel.paper_lift"}),"duplicate input");
        v.Tick(.17f);
        var mid = v.cards[first].position;
        v.room.TogglePause();
        v.Tick(30);
        v.room.TogglePause();
        PracticeSession.Get().loading = true;
        v.Tick(30);
        PracticeSession.Get().loading = false;
        Check((v.cards[first].position-mid).sqrMagnitude == 0, "paper drifted while suspended");
        for (int i=0; i<fps; i++) v.Tick(1f/fps);
        Check(!intro.IntroMismatch && intro.IntroDone, "Matched slip acknowledged after seating");
        Check(v.cues.Last() == "parcel.paper_seat", "first slip");
        v.Select(1-first,input);
        v.Tick(2f);
        v.Select(first,input);
        Check(v.cues.Count == 5 && v.cues.Last()=="parcel.paper_seat", "both slips and completion lock");
        for (int i=0; i<2; ++i)
        {
            var expected = Quaternion.Euler(36,-52,0) * new Vector3(i==0 ? -.121f : .121f,-.153f,-.009f);
            Check((v.cards[i].position-expected).sqrMagnitude < 1e-9f,"filed pose");
        }
        Check(!v.room.EmergencyActive, "dispatch initiated an incident");
        v.room.result = new object();
        float age = v.room.Layer.Age;
        v.Tick(5f);
        Check(v.room.Layer.Age == age, "clock advanced under results");
        v.room.result = null;
        v.Incident();
        v.room.Layer.Care("safety", true);
        Check(v.cues.Count == 5 && v.pockets.All(p => !p.gameObject.activeInHierarchy),"care independence");
    }

    static void Interrupt(float progress, bool correct)
    {
        var v = new Visit(128,true);
        if (progress > 0) v.Select(correct ? v.Top : 1-v.Top,Input.Left);
        v.Tick(progress);
        v.Incident();
        int count = v.cues.Count;
        v.room.Layer.Care("pressure",false);
        v.room.Layer.Care("pressure",true);
        v.Tick(1f);
        foreach (var mode in Enum.GetValues<Input>()) v.Select(0,mode);
        Check(v.cues.Count==count && v.pockets.All(p=>!p.GetComponent<ScenarioProp>().Available(1)),
            "interaction or sound leaked into care");
    }

    static void Traffic(int fps)
    {
        var v = new Visit(321,false);
        int readers=0, rollers=0;
        float prior = 0;
        for (int frame=1; frame<=fps*100; ++frame)
        {
            float time = (float)frame/fps;
            for (int i=0; i<v.east.Length; ++i)
            {
                float offset = i * 1.63f;
                float z = (offset + .47f*time) % 13.04f - offset;
                v.east[i].transform.position = new Vector3(0,0,z);
            }
            for (int i=0; i<v.bridge.Length; ++i)
            {
                float offset = 1.97f + i * 4.112f;
                float x = (offset + .88f*time) % 20.56f - offset;
                v.bridge[i].transform.position = new Vector3(x,0,0);
            }
            int count = v.cues.Count;
            v.Tick(time-prior);
            prior = time;
            for (int j=count; j<v.cues.Count; ++j)
            {
                if (v.cues[j]=="parcel.reader") readers++;
                if (v.cues[j]=="parcel.bridge") rollers++;
            }
            if (frame==4*fps) Check(Math.Abs(v.pointer.position.y + .2361f) < .001f,"Relay Hall row");
            if (frame==8*fps) Check(Math.Abs(v.pointer.position.y) < .001f,"North Ridge row");
            if (frame==11*fps) Check(Math.Abs(v.pointer.position.y + .4722f) < .001f,"Switchback row");
        }
        // At time zero the closest upstream cartons are 1.478 m and 3.196 m away.
        int eastCount = 1 + (int)Math.Floor((.47 * 100 - 1.478) / 1.63);
        int bridgeCount = 1 + (int)Math.Floor((.88 * 100 - 3.196) / 4.112);
        Check(readers==eastCount && rollers==bridgeCount, $"transfer cadence at {fps} FPS: {readers}, {rollers}");
        Check(v.room.CastStage.clerk.glances>20, "desk activity");
        v.room.CastStage.clerk.IsTalking = true;
        int glances = v.room.CastStage.clerk.glances;
        foreach (float x in new[] { 2.4f,2.31f,2.33f,2.3f,2.21f })
        {
            v.trolley.position = new Vector3(x,0,2.4f);
            v.Tick(1f);
        }
        Check(v.cues.Count(c=>c=="parcel.casters")==2,"caster dead band");
        var pivot = v.room.Layer.Contents.Find("Manifest pivot");
        Check(pivot.Find("Trolley docket") && Math.Abs(pivot.position.x - 2.21f)<.001f,
            "trolley attachment did not follow the handcart");
        v.Tick(.1f);
        var angle = pivot.rotation * Vector3.down;
        Check(angle.z > .04f,"clip failed to swing");
        v.room.TogglePause();
        v.Tick(2f);
        Check((angle - pivot.rotation*Vector3.down).sqrMagnitude<1e-10f,"clip drifted while paused");
        v.room.TogglePause();
        Check(v.room.CastStage.clerk.glances==glances,"interrupted conversation");
        v.room.CastStage = null;
        v.Tick(4f);
        v.trolley.position = new Vector3(1.85f,0,2.4f);
        v.Tick(.2f);
        int before = v.cues.Count;
        v.Incident();
        v.Tick(.1f);
        Check((pivot.rotation*Vector3.down).z>.04f, "moving cart should settle at onset");
        v.trolley.position = new Vector3(3,0,2.4f);
        v.Tick(8f);
        Check((pivot.rotation*Vector3.down - Vector3.down).sqrMagnitude<1e-10f, "clip did not settle");
        Check(before==v.cues.Count,"post-incident traffic");
    }

    static void PersonalControls(int index)
    {
        var v=new Visit(251,true);
        XRSettings.isDeviceActive=true;
        var owner=InputDevices.GetDeviceAtXRNode(index==0?XRNode.LeftHand:XRNode.RightHand);
        var free=InputDevices.GetDeviceAtXRNode(index==0?XRNode.RightHand:XRNode.LeftHand);
        var care=v.room.GetComponent<TreatmentManager>();
        var tool=new GameObject("Held pad").AddComponent<TreatmentTool>();
        var stock=tool.gameObject.AddComponent<BoxCollider>();
        void Frame()=>Invoke(v.xr,"Update");
        Physics.next=new RaycastHit{collider=stock,distance=.6f};
        Frame();
        owner.gripped=true;
        Frame();
        Check(care.held==tool,"Grip test setup");
        // A long route from the rack may require several moves. The real
        // dispatch logic owns the gesture. Only the spatial query is stubbed.
        Physics.next=default;
        LandingCursor.previews=LandingCursor.releases=LandingCursor.occluded=0;
        for(int hop=0;hop<3;++hop)
        {
            var traveller=hop==1 ? free : owner;
            traveller.stick=true;
            for (int frame=0;frame<40;frame++) Frame();
            Check(PracticeSession.Get().landingPreview && care.held==tool && !care.holding,"In-transit gear");
            traveller.stick=false;
            Frame();
            Check(!PracticeSession.Get().landingPreview && care.held==tool && !care.holding && !v.room.Paused &&
                LandingCursor.releases==hop+1 && LandingCursor.occluded==0 && LandingCursor.previews>0,"Carry and rearm");
            Frame();
        }
        owner.pressed=true;
        Frame();
        care.hasSupport=true;
        Check(care.holding,"Timed pressure setup");
        var talk=v.room.Talk=v.room.gameObject.AddComponent<RoomTalk>();
        talk.ControlsOpen=true;
        var button=talk.face=new GameObject("Personal keypad").AddComponent<SpatialButton>();
        int pressed=0;
        button.onSelect=()=>{pressed++;talk.ControlsOpen=false;};
        // The first physical hit is in front of the panel, and both hands were in use.
        Physics.next=new RaycastHit{collider=v.pockets[1],distance=.2f};
        int before=care.gestures;
        free.pressed=true;
        Frame();
        Check(pressed==1 && care.held==tool && care.holding && care.gestures==before+1 &&
            !care.supportPressed,"A helper request leaked into treatment or broke primary pressure");
        Frame();
        Check(pressed==1 && care.holding && !care.supportPressed,"Held menu press leaked after close");
        free.pressed=false;Frame();
        free.pressed=true;Frame();
        Check(care.holding && care.supportPressed,"Free trigger did not rearm after release");
        free.pressed=owner.pressed=false;Frame();
        care.hasSupport=false;
        talk.ControlsOpen=true;
        owner.pressed=true;
        Frame();
        Frame();
        Check(pressed==2 && care.held==tool && !care.holding,"Held hand activated treatment while choosing a button");
        owner.pressed=false;Frame();
        owner.gripped=false;Frame();
        Check(!care.held,"Grip release was lost");
        Physics.next=default;
        XRSettings.isDeviceActive=false;
    }

    static void SideCards()
    {
        var v=new Visit(91,false);
        XRSettings.isDeviceActive=true;
        var left=InputDevices.GetDeviceAtXRNode(XRNode.LeftHand);
        var right=InputDevices.GetDeviceAtXRNode(XRNode.RightHand);
        var care=v.room.GetComponent<TreatmentManager>();
        var tool=new GameObject("Cabinet tool").AddComponent<TreatmentTool>();
        var other=tool.gameObject.AddComponent<BoxCollider>();
        void Frame()=>Invoke(v.xr,"Update");
        Physics.next=new RaycastHit{collider=other,distance=.42f};
        int count=0;
        var card=new GameObject("Control on the far side of a table").AddComponent<SpatialButton>();
        card.onSelect=()=>count++;
        EquipmentDouble.sideFace=card;
        Frame();
        left.pressed=right.pressed=true;
        Frame();
        Check(count==1,"Simultaneous triggers advanced two cards");
        Frame();
        Check(count==1,"Held trigger repeated");
        left.pressed=right.pressed=false;
        Frame();
        right.gripped=true;
        Frame();
        EquipmentDouble.sideFace=null;
        Frame();
        Check(!care.held,"UI grip leaked onto tool");
        right.gripped=false;Frame();
        right.gripped=true;Frame();
        Check(care.held==tool,"Deliberate regrip failed");
        right.pressed=true;Frame();
        EquipmentDouble.sideFace=card;
        Frame();
        Check(care.held && care.holding && count==1,"Card interrupted an in-progress hold");
        right.pressed=false;Frame();
        right.pressed=true;Frame();
        Check(count==2 && care.held==tool,"Holding hand could not select a side card");
        right.gripped=right.pressed=false;Frame();
        Check(!care.held,"Tool stuck after UI release");
        var pose=new GameObject("Empty hand").AddComponent<TreatmentTool>();
        EquipmentDouble.gripFace=card;
        Transform holder=null;
        int taken=0;
        EquipmentDouble.takeGrip=hand=>{ holder=hand; care.Grab(pose,hand); ++taken; };
        for(int n=0;n<2;++n)
        {
            var hand=n==0 ? left:right;
            EquipmentDouble.sideFace=card;
            hand.pressed=true;hand.gripped=true;Frame();
            Check(!care.held && taken==n,"A combined trigger and grip selected a pose");
            hand.pressed=false;hand.gripped=false;Frame();
            int samples=care.gestures;
            hand.gripped=true;Frame();
            Check(care.held==pose && taken==n+1 && holder==(n==0?v.xr.leftHand:v.xr.rightHand),
                "Pose attached to a different controller");
            Check(care.gestures==samples,"Pose choice delivered a treatment frame");
            EquipmentDouble.sideFace=null;
            Frame();
            hand.pressed=true;Frame();
            Check(care.holding && care.held==pose && taken==n+1,"UI kept the grip while performing motion");
            hand.gripped=hand.pressed=false;Frame();
            Check(!care.held && taken==n+1,"Action failed to release or took a tool behind panel");
        }
        EquipmentDouble.gripFace=null;
        EquipmentDouble.takeGrip=null;
        EquipmentDouble.sideFace=null;
        XRSettings.isDeviceActive=false;
        Physics.next=default;
    }

    static void Main()
    {
        SideCards();
        PersonalControls(0);
        PersonalControls(1);
        foreach (bool art in new[] { true,false })
        {
            var absent = new Visit(1,false,art,false);
            absent.Tick(3);
            absent.Incident();
        }
        foreach (var input in Enum.GetValues<Input>())
        foreach (bool exam in new[] { true,false })
        foreach (int fps in new[] { 15,72,120 })
        foreach (int seed in new[] { 1,2,77,9218 })
            TestVisit(seed,exam,input,fps);
        Check(Enumerable.Range(0,12).Select(i=>new Visit(i,false).Top).Distinct().Count()==2,"slip variety");
        foreach (float age in new[] { 0f,.03f,.22f,.39f,.5f,.65f })
        foreach (bool correct in new[] { true,false }) Interrupt(age,correct);
        foreach (int fps in new[] { 15,72,120 }) Traffic(fps);
        Console.WriteLine($"PASS {assertions} checks across 96 desktop/XR input runs, 12 interruptions, " +
            "three 100 s transfer loops and fallback cases. Simulated devices, rays and scene.");
    }
}
