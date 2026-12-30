// Extra, isolated tests in the existing care fixture. The generated FittedActor
// implements the production IDinerDisplay method without a Unity Editor process.
using System;
using First180.Practice;
using UnityEngine;

static partial class CareChecks
{
    static CareChecks()
    {
        int trials = 0;
        float maxError = 0;
        foreach (var member in CastRoster.Members)
        {
            IDinerDisplay actor = new FittedActor(member.name);
            var back = actor.FitHand(false, Vector3.up);
            var fist = actor.FitHand(true, Vector3.up);
            if (!member.Adult)
            {
                Expect(back.Up == Vector3.zero && fist.Up == Vector3.zero, "No fit on a minor");
                continue;
            }
            var axis = back.Tilt * Vector3.forward;
            Console.WriteLine(FormattableString.Invariant(
                $"FIT {member.name} {back.Inset:R} {axis.x:R} {axis.y:R} {axis.z:R} {fist.Inset:R}"));
            foreach (bool exam in new[] { false, true })
            foreach (bool abdominal in new[] { false, true })
            foreach (int hz in new[] { 15, 30, 60, 72, 90, 120, 144 })
            {
                maxError = Math.Max(maxError, AssistedSet(member.name, abdominal, exam, hz));
                trials++;
            }
        }

        IDinerDisplay unknown = new FittedActor("New model");
        Expect(unknown.FitHand(false, Vector3.up).Up == Vector3.zero, "Unknown cast default");
        float worstBefore = 0, worstAfter = 0;
        foreach (int hz in new[] { 15, 30, 60, 72, 90, 120, 144 })
        foreach (int yaw in new[] { -90, -60, -30, 30, 60, 90 })
        {
            worstBefore = Math.Max(worstBefore, ReactionRoll(false, yaw, hz));
            worstAfter = Math.Max(worstAfter, ReactionRoll(true, yaw, hz));
        }
        Expect(worstBefore > 45f && worstAfter < 1f, "Glove rotation follows the diner");
        Console.WriteLine($"PASS {trials} fitted sets. Largest static first-contact error {1000*maxError:F2} mm.");
        Console.WriteLine($"PASS 42 pulse views. Largest roll error {worstBefore:F1} to {worstAfter:F1} degrees.");
        checks = 0;
    }

    static float AssistedSet(string name, bool abdomen, bool exam, int hz)
    {
        var action = abdomen ? "thrusts" : "backblows";
        var d = new Drill(exam, false, hz, 1, action);
        if (abdomen) Expect(d.attempt.Perform("backblows", 0), "Cannot exercise abdominal set");
        var actor = new FittedActor(name) { DinerBend = abdomen ? 0 : 1 };
        d.room.CastStage.actor = actor;
        d.Grab();
        var site = abdomen ? d.belly : d.scapula;
        Vector3 point = site.transform.position;
        var axis = abdomen ? Vector3.forward : actor.DinerFront;
        var fit = ((IDinerDisplay)actor).FitHand(abdomen, Vector3.up);
        // Pose-space Contact minus Grip from the FieldKit meshes.
        d.tool.Art.ContactPoint.localPosition = abdomen
            ? new Vector3(-.015f, -.034f, .057f) : new Vector3(-.004f, .001f, .0189f);
        d.eye.transform.position = new Vector3(.62f, 1.55f, 1.96f);
        d.eye.transform.rotation = Quaternion.LookRotation(point - d.eye.transform.position, Vector3.up);
        d.Aim(site, false, true);
        d.Aim(site, false);
        Expect(d.care.SupportEngaged, "Expected support");
        int Count() => d.care.SimulatedBackBlows + d.care.SimulatedThrusts;
        float error = 0;
        int required = abdomen ? d.room.Visit.thrusts : d.room.Visit.backBlows;
        for (int reach = 0; reach < required; ++reach)
        {
            for (int frame = 0; frame < hz && Count() == reach; frame++) d.Aim(site, true);
            Expect(Count() == reach + 1 && d.attempt.Mistakes == 0, $"Gesture lifecycle {name} {action} {hz}");
            Expect(site.transform.position == point, "Glove motion moved the scoring point");
            float gap = Vector3.Distance(d.tool.Contact.position, point + fit.Inset*axis);
            Expect(gap < .0011f, $"Presentation failed to settle {name} {action} {hz} {gap}");
            error = Math.Max(error, gap);
            // Release after every contact, including the last one.
            d.Aim(site, false, false, (hz + 2)/3);
            Expect(Vector3.Distance(d.tool.transform.localPosition, new(.105f, -.170f, .50f)) < .001f,
                "Released glove did not return home");
        }
        Expect(required > 0 && d.attempt.Has(action) && d.attempt.Mistakes == 0, "Set incomplete");
        d.care.Release();
        var tracked = new Drill(exam, true, hz, 1, action, assist:true);
        tracked.Grab();
        var before = tracked.tool.transform.localPosition;
        var front = tracked.tool.transform.forward;
        tracked.tool.PresentAt(tracked.scapula, Vector3.left, tracked.dt, false, fit);
        Expect(before == tracked.tool.transform.localPosition && front == tracked.tool.transform.forward,
            "Tracked glove changed position or orientation");
        return error;
    }

    static float ReactionRoll(bool fitted, int bearing, int hz)
    {
        var d = new Drill(false, false, hz, 1, "backblows");
        d.Grab();
        var point = d.scapula.transform.position;
        var angle = bearing * Mathf.Deg2Rad;
        var eye = d.eye.transform;
        eye.position = point + new Vector3(MathF.Sin(angle), .6f, MathF.Cos(angle));
        eye.rotation = Quaternion.LookRotation(point - eye.position, Vector3.up);
        IDinerDisplay model = new FittedActor("Marcus");
        float worst = 0;
        for (int sample = -hz; sample <= hz/3; ++sample)
        {
            float impulse = Math.Clamp(sample * d.dt * 4.8f, 0f, 1f);
            float degrees = 78f + 2.2f * MathF.Sin(MathF.PI * impulse);
            var axis = Quaternion.AngleAxis(degrees, Vector3.left) * Vector3.back;
            var up = Vector3.Cross(axis, Vector3.left).normalized;
            var fit = fitted ? model.FitHand(false, up) : default;
            d.tool.PresentAt(d.scapula, axis, d.dt, false, fit);
            if (sample < 0) continue;
            var q = d.tool.transform.rotation;
            if (fitted) q *= Quaternion.Inverse(fit.Tilt);
            var palm = Vector3.ProjectOnPlane(q * Vector3.up, axis).normalized;
            worst = Math.Max(worst, MathF.Acos(Math.Clamp(Vector3.Dot(palm, up), -1f, 1f)) * Mathf.Rad2Deg);
        }
        return worst;
    }
}
