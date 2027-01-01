using System;
using System.Collections.Generic;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class WorkshopTests
{
    static PracticeRoom room;
    static ScenarioLayer layer;
    static WorkshopHardware hardware;
    static ScenarioRoutine routine;
    static ScenarioProp prop;
    static BoxCollider grip;
    static PulseCastActor inspector;
    static readonly List<string> sounds = new();
    static Vector3 lastPosition;
    static int assertions;

    static void Check(bool pass, string what)
    {
        assertions++;
        if (!pass) throw new Exception(what);
    }

    static void Setup(int seed, bool cert, bool withCast = true, bool withModel = true)
    {
        sounds.Clear();
        room = new GameObject("Workshop").AddComponent<PracticeRoom>();
        room.Visit = EmergencyDirector.Rehearse(3, cert, seed);
        room.LocalCue += (id, position) => { sounds.Add(id); lastPosition = position; };
        routine = room.gameObject.AddComponent<ScenarioRoutine>();
        routine.ActiveProp = new GameObject("Spanner").transform;
        routine.ActiveProp.position = new Vector3(1f, 1f, 1f);
        inspector = null;
        if (withCast)
        {
            room.CastStage = room.gameObject.AddComponent<PulseCastStage>();
            inspector = room.gameObject.AddComponent<PulseCastActor>();
            inspector.Anchor.tool = new GameObject("Fitting tool").transform;
        }
        WorkshopHardware.example = hardware = withModel ? new WorkshopHardware() : null;
        room.Install();
        layer = room.Layer;
        Check(layer is WorkshopActivity && layer.Training != cert, "Workshop hook and mode");
        grip = hardware?.Hinge.GetComponent<BoxCollider>();
        prop = grip?.GetComponent<ScenarioProp>();
    }

    static void Trip()
    {
        room.EmergencyActive = true;
        layer.Incident();
    }

    static void Cycle(bool cert, int route, int fps)
    {
        Setup(107, cert);
        Check(grip.isTrigger && grip.enabled && prop.Prompt == "Seat bracket on pins", "Neutral start");
        Check(!prop.Available(-1) && !prop.Available(1.56f) && prop.Available(1.55f), "Reach");
        Desktop(true, false, 1, new TreatmentManager { held = true });
        Desktop(false, false, 1);
        Tracked(false, 1);
        Tracked(true, 1.7f);
        Check(grip.enabled && sounds.Count == 0, "Held tool, hover, held trigger and distance");
        room.Paused = true;
        Check(!prop.Use(.5f), "Paused");
        room.Paused = false;
        if (route == 0) Desktop(true, false, 1f);
        if (route == 1) Desktop(false, true, 1f);
        if (route == 2) Tracked(true, .65f);
        Check(!grip.enabled && !prop.Use(.6f), "Single activation across hands");
        layer.Step(.28f);
        Check(!((WorkshopActivity)layer).IntroDone, "Warm-up waits for a seated bracket");
        Check(Math.Abs(hardware.Hinge.localRotation.pitch - 38) < .01f, "Half stroke");
        PracticeSession.Get().loading = true;
        layer.Step(5);
        PracticeSession.Get().loading = false;
        room.Paused = true;
        layer.Step(5);
        room.Paused = false;
        Check(layer.Age == .28f && sounds.Count == 0, "Frozen in transit");
        for (int i = 0; i < fps; i++) layer.Step(1f/fps);
        Check(((WorkshopActivity)layer).IntroDone, "Seated bracket completes warm-up");
        Check(hardware.Hinge.localRotation.pitch == 0 && prop.Prompt == "Lift bracket", "Seated");
        Check(grip.enabled && sounds.SequenceEqual(new[] { "workshop.bracket_seat" }), "Single seat sound");
        Tracked(true, .6f);
        Tracked(true, .6f);
        layer.Step(1f);
        Check(grip.enabled && hardware.Hinge.localRotation.pitch == 76 && sounds.Count == 2 &&
              sounds[1] == "workshop.bracket_lift", "Release and settle across a frame hitch");
        room.result = new CaseResult();
        float age = layer.Age;
        layer.Step(1f);
        Check(!prop.Use(.7f) && layer.Age == age, "Result blocks input and time");
    }

    static void Interrupt(int seed, bool cert, int frame)
    {
        Setup(seed, cert, withCast: false);
        if (frame >= 0) Tracked(true, .5f);
        layer.Step(frame / 60f);
        float before = hardware.Hinge.localRotation.pitch;
        sounds.Clear();
        routine.HasCollectedProp = frame >= 0;
        Trip();
        Trip();
        Check(!hardware.Pilot.active && hardware.Contact.localRotation.roll <= -26f, "Immediate trip");
        Check(!grip.enabled && !prop.Use(0) && !prop.Available(0), "No residual target");
        room.Paused = true;
        layer.Step(2);
        room.Paused = false;
        Check(hardware.Contact.localRotation.roll == -26f, "Trip freezes");
        layer.Step(.22f);
        Check(hardware.Contact.localRotation.roll == -42f && sounds.SequenceEqual(new[] { "workshop.contact_trip" }),
              "One trip, no airborne impact");
        routine.ActiveProp.position = new Vector3(3.46f, .03f, -20.68f);
        layer.Step(.20f);
        layer.Step(2f);
        Check(before == hardware.Hinge.localRotation.pitch, "Friction hinge stays put");
        Check(frame < 0 ? sounds.Count == 1 : sounds.Count == 2 && sounds.Last() == "workshop.spanner_floor" &&
              lastPosition.z == -20.68f, "Only collected spanner at actual landing");
        layer.Care("pressure", false);
        layer.Care("pressure", true);
        Check(!prop.Use(.5f) && !hardware.Pilot.active && hardware.Contact.localRotation.roll == -42f,
              "Care cannot reopen the bench or reset the cell");
    }

    static void Main()
    {
        foreach (bool cert in new[] { false, true })
        {
            foreach (int fps in new[] { 1, 24, 72, 90, 120 })
                for (int route = 0; route < 3; route++) Cycle(cert, route, fps);
            for (int frame = -1; frame <= 40; frame++) Interrupt(430 + frame, cert, frame);
        }

        var leads = new HashSet<string>();
        var sites = new HashSet<int>();
        var beats = new HashSet<float>();
        var draws = new Random(7312);
        for (int visit = 0; visit < 128; visit++)
        {
            int seed = draws.Next();
            Setup(seed, seed % 2 == 0);
            leads.Add(room.Visit.cast[0].name);
            sites.Add(2 * room.Visit.marks[0] + room.Visit.variants[0]);
            layer.Step(1.6f);
            Check(inspector.Activity == VenueActivity.Working && inspector.attention == inspector.Anchor.tool,
                  "Inspector checks the existing fitting tool");
            float duration = inspector.seconds;
            beats.Add(duration);
            Trip();
            Check(inspector.Activity == VenueActivity.Idle && !inspector.attention, "Inspection released");
            Setup(seed, seed % 2 != 0);
            layer.Step(1.6f);
            Check(inspector.seconds == duration, "Rehearsal repeatable across modes");
        }
        Console.WriteLine($"Sampled {leads.Count} leads, marks {string.Join(",", sites.OrderBy(i => i))}, {beats.Count} durations");
        Check(leads.Count == 7 && sites.Count == 8 && beats.Count > 1, "Roster, marks and local variation");
        Setup(7, true);
        inspector.IsTalking = true;
        layer.Step(2f);
        Check(inspector.Activity == VenueActivity.Idle, "Speech has priority");
        Setup(8, true);
        inspector.Activity = VenueActivity.Talking;
        layer.Step(2f);
        Trip();
        Check(inspector.Activity == VenueActivity.Talking, "Shared gestures have priority");
        Setup(9, false, withCast: false, withModel: false);
        layer.Step(2f);
        Trip();
        layer.Step(2f);
        Check(sounds.Count == 0, "Absent optional resources");
        Console.WriteLine($"PASS {assertions} Workshop assertions, {leads.Count} leads, {sites.Count} marks, " +
                          "click / E / trigger prop branches with synthetic hits. No Unity runtime.");
    }
}
