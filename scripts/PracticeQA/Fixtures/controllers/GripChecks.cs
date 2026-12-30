using System;
using System.Reflection;
using UnityEngine;
using UnityEngine.XR;
using First180.Practice;

static partial class GripChecks
{
    static int checks;
    static void Require(bool ok, string issue)
    {
        ++checks;
        if (!ok) throw new Exception(issue);
    }
    static TreatmentTool Tool(string action)
    {
        var t = new TreatmentTool {actionId = action};
        t.transform.parent = new Transform();
        t.transform.localPosition = new(.04f,.02f,.03f);
        t.transform.components.Add(new Collider());
        t.transform.components.Add(new Collider {enabled = false});
        typeof(TreatmentTool).GetMethod("Awake", BindingFlags.Instance|BindingFlags.NonPublic).Invoke(t, null);
        t.Prepare();
        return t;
    }
    static void Main()
    {
        Origins();
        Aiming();
        ResponderHand.mounted=0;
        var hands = new ControllerHands();
        var sleeves = new [] {new Transform(), new Transform()};
        var devices = new [] {new InputDevice(), new InputDevice()};
        foreach (int i in new [] {0,1})
        {
            var grip = sleeves[i];
            var d = devices[i];
            hands.Hide(i, grip);
            Require(!grip.gameObject.activeSelf, "Desktop hand visible");
            Require(!hands.Track(i,d,grip,true,false) && !hands.Track(i,d,grip,false,true),"Held during startup");
            d.position = new(i == 0 ? -.31f : .31f, 1.25f, .42f);
            Require(hands.Track(i,d,grip,false,false), "Tracked pose lost");
            Require(grip.localPosition == d.position && hands[i].left == (i == 0), "Wrong side or origin");
            foreach (string id in ScenarioIds)
            {
                var t = Tool(id);
                var home = t.transform.parent;
                var rest = t.transform.localPosition;
                var live = (Collider)t.transform.components[0];
                var spare = (Collider)t.transform.components[1];
                t.SetAccessible(false);
                t.Grab(grip);
                Require(!t.Held && !live.enabled, "Closed bag acquired");
                t.SetAccessible(true);
                t.Grab(grip);
                hands.Pose(i, d, t, true, false, true);
                Require(t.Held && t.Art.held && !live.enabled && !spare.enabled, "Collider after grip");
                Require(t.transform.parent == hands[i].ToolAnchor && t.transform.localPosition == Vector3.zero, "Grip offset");
                Require(hands[i].form == id && !hands[i].pointing && Math.Abs(hands[i].grip-.62f) < .001f, "Seat grip pose");
                Require(t.Art.gameObject.activeSelf == !t.Gesture, "Duplicate gloves");
                Require(t.Contact == (t.Gesture ? hands[i].Palm : t.Art.ContactPoint), "Tool contact");
                if (id=="epinephrine") Require(t.holdSeconds == 3f, "Trainer hold");
                t.Grab(sleeves[1-i]);
                Require(t.transform.parent == hands[i].ToolAnchor, "Stolen grip");
                t.SetAccessible(false);
                home.localPosition = new(0,.91f,2);
                t.Release();
                Require(!t.Held && !live.enabled && !t.Art.held && t.Art.gameObject.activeSelf, "Release into closed bag");
                t.SetAccessible(true);
                Require(t.transform.parent == home && t.transform.localPosition == rest && live.enabled && !spare.enabled,
                    "Release into relocated tray");
            }
            d.analog = false;
            hands.Pose(i, d, null, true, false, false, "pinch");
            Require(hands[i].grip == 1 && hands[i].trigger == 0 && hands[i].form == "pinch", "Button fallback");
            hands.Pose(i, d, null, false, false, true);
            Require(hands[i].pointing, "Pointer pose");
            for (int fault = 0; fault < 4; ++fault)
            {
                d.isValid = fault != 0; d.tracked = fault != 1; d.pos = fault != 2; d.rot = fault != 3;
                Require(!hands.Track(i,d,grip,true,true) && !hands[i] && !grip.gameObject.activeSelf, "Ghost after loss");
                d.isValid = d.tracked = d.pos = d.rot = true;
                Require(!hands.Track(i,d,grip,false,true) && !hands.Track(i,d,grip,true,false), "Sticky press");
                Require(hands.Track(i,d,grip,false,false), "Neutral recovery");
            }
            d.hasFlag = false;
            Require(hands.Track(i,d,grip,false,false), "Position-only tracking adapter");
        }
        Require(ResponderHand.mounted == 2, "Duplicated hands");
        var rng = new Random(4731);
        bool[] blocked = new bool[2], active = { true, true };
        for (int n = 0; n < 10000; n++)
        {
            int i = rng.Next(2);
            var d = devices[i];
            bool pressed = rng.Next(2) == 0, held = rng.Next(2) == 0;
            d.isValid = rng.Next(8) != 0;
            if (!d.isValid && active[i]) blocked[i] = true;
            if (d.isValid && !pressed && !held) blocked[i] = false;
            active[i] = d.isValid && !blocked[i];
            Require(hands.Track(i,d,sleeves[i],held,pressed) == active[i] &&
                    hands.HasTracking(1-i) == active[1-i], "Lost tracking leaked between controllers");
        }
        var desktop = new Transform();
        desktop.components.Add(new Camera());
        var item = Tool("call");
        item.Grab(desktop);
        Require(item.Desktop && item.transform.parent == desktop, "Desktop path unavailable");
        item.Release();
        ResponderHand.unavailable = FieldInstrument.unavailable = true;
        hands = new ControllerHands();
        var bare = new Transform();
        Require(hands.Track(0, new(), bare, false, false) && !hands[0], "Missing model disabled controller");
        var fallback = Tool("backblows");
        fallback.Grab(bare);
        Require(fallback.Held && fallback.Contact == fallback.transform, "Missing art disabled grip");
        Console.WriteLine($"PASS {checks:N0} controller, placement and release checks with device and transform doubles");
    }

    static readonly string[] ScenarioIds = { "safety","call","epinephrine","backblows","thrusts","pressure",
        "tourniquet","preserve","shelter","protect","monitor","water","rub","loosen" };
}
