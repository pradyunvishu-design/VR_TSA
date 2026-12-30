// Extra tests compiled with the existing managed care fixture outside Assets.
using System;
using System.Globalization;
using System.Linq;
using First180.Practice;
using UnityEngine;

static partial class CareChecks
{
    static CareChecks()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (Environment.GetCommandLineArgs().Contains("--poses"))
        {
            string row;
            while ((row = Console.ReadLine()) != null) Trace(row.Split(' '));
            Environment.Exit(0);
        }
        int runs = 0;
        foreach (bool exam in new[] { false, true })
        foreach (int hz in new[] { 10, 12, 15, 24, 30, 48, 60, 72, 80, 90, 120, 144 })
        {
            var d = new Drill(exam, false, hz);
            d.Grab();
            d.Uncap();
            var rest = d.tool.transform.localPosition;
            if (hz >= 15)
            {
                d.Aim(d.thigh, true);
                Expect(d.care.DeviceState == "Ready" && d.care.ActivationSeconds == 0f, "Travel counted as dose");
                d.Aim(d.thigh, false);
                Expect(d.attempt.Mistakes == 0 && !d.room.sounds.Contains("trainer.activate"), "Pre-click release");
                d.Aim(d.thigh, true);
                d.care.SuspendTouch();
                d.Aim(d.thigh, true, false, hz);
                Expect(d.care.DeviceState == "Ready" && d.attempt.Mistakes == 0, "Resumed on a held input");
                d.Aim(d.thigh, false);
            }
            var point = d.thigh.transform.position;
            var actor = d.room.CastStage.actor;
            for (int sample = 0; sample < hz; ++sample)
            {
                float wave = MathF.Sin(sample * d.dt * 5f);
                d.thigh.transform.position = point + new Vector3(.008f, .003f, .006f) * wave;
                actor.sockets["Thigh_R"].position = actor.sockets["Thigh_L"].position +
                    Quaternion.AngleAxis(8f * wave, Vector3.up) * Vector3.right * .32f;
                d.Aim(d.thigh, true);
                if (d.care.DeviceState == "Activated") Seated(d);
            }
            Expect(d.care.DeviceState == "Activated", "Failed to click on a moving target");
            d.upper.transform.position += Vector3.right * .65f;
            d.Aim(d.upper, true);
            Expect(d.care.DeviceState == "Spent" && d.attempt.Mistakes == 1 && !d.attempt.Has("epinephrine"),
                "Switching sites after a click must interrupt the hold");
            Expect(Vector3.Distance(d.tool.Contact.position, d.upper.transform.position) > .2f,
                "Trainer teleported to an unrelated moving target");
            d.Aim(d.upper, false, false, hz);
            Expect(Vector3.Distance(d.tool.transform.localPosition, rest) < .001f, "Spent trainer stranded");
            Expect(d.room.sounds.Count(x => x == "trainer.activate") == 1, "Duplicate or missing click");
            ++runs;
        }
        Console.WriteLine($"PASS {runs} moving desktop holds, cancellations and early releases.");
        checks = 0;
    }

    static void Seated(Drill d)
    {
        Expect(Vector3.Distance(d.tool.Contact.position, d.thigh.transform.position) < .0001f,
            "Tip detached from target");
        Expect(Vector3.Dot(d.tool.transform.forward, -d.care.Outward(d.thigh)) > .9999f, "Trainer axis");
    }

    // FBX socket and tip coordinates come from reimport.py. Send the actual
    // desktop transforms back to Blender, with the patient root at zero.
    static void Trace(string[] data)
    {
        int i = 0;
        string name = data[i++], mode = data[i++];
        int hz = int.Parse(data[i++]);
        float Read() => float.Parse(data[i++]);
        Vector3 Point() => new(Read(), Read(), Read());
        var d = new Drill(false, false, hz);
        var target = d.thigh;
        var root = d.room.patients[0].transform.position;
        target.transform.position = root + Point();
        d.room.CastStage.actor.sockets["Thigh_R"].position = root + Point();
        d.room.CastStage.actor.sockets["Thigh_L"].position = root + Point();
        var eye = d.eye.transform;
        // As in RecordingSequence, Take binds the manager before AtSite
        // asks it for the outward normal used by the procedure camera.
        d.Grab();
        bool guide = mode == "guide";
        if (guide)
        {
            var camera = new RecordingView(d.eye, d.room, d.care);
            var cue = new TakeCue(TakeAction.AtSite, .75f, item:"epinephrine");
            Expect(camera.Frame(cue, target, true, d.dt), "Guided framing");
            Expect(Vector3.Dot(eye.position-target.transform.position, d.care.Outward(target)) > .95f,
                "Procedure camera missed the outside of the leg");
        }
        else
        {
            eye.position = root + Point();
            eye.rotation = Quaternion.LookRotation(target.transform.position - eye.position, Vector3.up);
        }
        d.tool.Art.ContactPoint.localPosition = Point();
        var t = d.tool.transform;
        string V(Vector3 v) => $"{v.x:R} {v.y:R} {v.z:R}";
        void Emit(string tag) =>
            Console.WriteLine($"{name} {mode} {hz} {tag} {V(d.tool.Contact.position - root)} " +
                $"{V(t.right)} {V(t.up)} {V(t.forward)} {V(eye.position - root)} {V(eye.forward)}");

        bool clicked = false;
        float start = -1, duration = -1;
        void Move(RecordingStroke stroke, bool valid)
        {
            float elapsed = 0;
            while (elapsed + .00001f < stroke.seconds)
            {
                d.room.elapsed += d.dt;
                if (valid && elapsed == 0)
                {
                    // Former behavior called PresentAt just once on the click frame.
                    var position = t.localPosition;
                    var turn = t.localRotation;
                    d.tool.PresentAt(target, -d.care.Outward(target), d.dt, false);
                    Emit("before");
                    t.SetLocalPositionAndRotation(position, turn);
                }
                if (guide) Expect(stroke.Sample(d.care, target, eye.position, d.dt), "Recording stroke");
                else d.care.PointControls(new Ray(eye.position, eye.forward), null, stroke.use, d.dt, stroke.operate);
                if (valid)
                {
                    bool audible = d.room.sounds.Contains("trainer.activate");
                    if (!clicked && audible)
                    {
                        Expect(d.care.DeviceState == "Activated" && d.care.ActivationSeconds == 0, "Premature clock");
                        start = d.room.elapsed;
                        clicked = true;
                        Emit("click");
                    }
                    else if (!clicked)
                    {
                        Expect(d.care.DeviceState == "Ready" && d.care.ActivationSeconds == 0f, "Click missing");
                        Emit("travel");
                    }
                    if (clicked) Seated(d);
                    if (duration < 0 && d.care.DeviceState == "Lift") duration = d.room.elapsed - start;
                }
                elapsed += d.dt;
            }
        }
        if (guide)
            foreach (var step in RecordingStroke.TrainerMistake()) Move(step, false);
        foreach (var step in RecordingStroke.For("epinephrine")) Move(step, step.use);
        Expect(clicked && duration >= 2.9999f && duration < 3.0001f + d.dt, "Hold length from contact");
        Expect(d.care.DeviceState == "Spent" && d.attempt.Has("epinephrine"), "Guard inspection");
        Expect(d.room.sounds.Count(s => s == "trainer.activate") == 1 && d.attempt.Mistakes == (guide ? 1 : 0),
            "Unexpected sound or changed mistake count");
    }
}
