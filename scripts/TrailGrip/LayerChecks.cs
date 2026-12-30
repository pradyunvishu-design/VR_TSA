// Managed care fixture extension. The same compiled methods drive the FBX
// trajectory checks when this executable receives --poses on the command line.
using System;
using System.Globalization;
using System.Text;
using First180.Practice;
using UnityEngine;

static partial class CareChecks
{
    static readonly string[] Joints = { "UpperArm_L", "UpperArm_R", "Neck", "ClothingTarget", "Hand_L", "ColdHandTarget" };

    static CareChecks()
    {
        CultureInfo.CurrentCulture = CultureInfo.InvariantCulture;
        if (Array.IndexOf(Environment.GetCommandLineArgs(), "--poses") >= 0)
        {
            EmitPositions();
            Environment.Exit(0);
        }
        int sets = 0;
        float maxGap = 0;
        foreach (var person in CastRoster.Members)
        {
            var actor = new PulseCastActor(person.name);
            ITrailDisplay model = actor;
            Expect(model.LayerOffset(true, actor.Facing) == Vector3.zero, "Missing shoulder fallback");
            Expect(model.LayerOffset(false, actor.Facing) == Vector3.zero, "Missing wrist fallback");
            for (int i = 0; i < Joints.Length; i++) actor.sockets[Joints[i]] = new Transform();
            var j = actor.sockets;
            j["UpperArm_R"].position = new(.18f, 1.35f, .99f);
            j["UpperArm_L"].position = new(-.18f, 1.35f, .99f);
            j["Neck"].position = new(0, 1.48f, .97f);
            j["ClothingTarget"].position = new(-.06f, 1.29f, .67f);
            j["Hand_L"].position = new(.18f, 1.07f, .78f);
            j["ColdHandTarget"].position = new(.245f, 1.10f, .71f);
            if (!person.Adult)
            {
                Expect(model.LayerOffset(true, actor.Facing) == Vector3.zero, "Unsupported jacket");
                Expect(model.LayerOffset(false, actor.Facing) == Vector3.zero, "Unsupported hand");
                continue;
            }
            foreach (bool exam in new[]{false,true})
            foreach (int hz in new[]{15,30,60,72,90,120,144})
            foreach (float range in new[]{.8f, 1.48f})
            {
                var d = new Drill(exam, false, hz, 4, "shelter");
                d.room.CastStage.actor = actor;
                var body = d.Place(j["ClothingTarget"].position, 0, "shelter");
                var hand = d.Place(j["ColdHandTarget"].position, 0, "protect");
                var eye = d.eye.transform;
                eye.position = new(0, 1.2f, d.room.patients[0].transform.position.z - range);
                d.Grab();
                void Rest(TreatmentTarget t)
                {
                    eye.rotation = Quaternion.LookRotation(t.transform.position-eye.position, Vector3.up);
                    d.Aim(t, false, false, hz/2);
                    var atRest = d.tool.actionId == "shelter"
                        ? range < 1 ? new Vector3(.083f, -.110f, .28f) : new Vector3(.116f, -.221f, .60f)
                        : range < 1 ? new Vector3(.065f, -.137f, .31f) : new Vector3(.105f, -.170f, .50f);
                    Expect(Vector3.Distance(d.tool.transform.localPosition, atRest) < .001f, "Release missed rest");
                }
                void Hold(TreatmentTarget t, bool drape, string stage)
                {
                    var point = t.transform.position;
                    for (int i=0; d.care.TrailStage != stage && i<hz; i++) d.Aim(t, true);
                    Expect(d.care.TrailStage == stage && d.attempt.Mistakes == 0, "Layer step " + stage);
                    Expect(t.transform.position == point, "Visual moved the contact site");
                    float gap = Vector3.Distance(d.tool.Contact.position, point+model.LayerOffset(drape, actor.Facing));
                    Expect(gap < .003f, $"Settle error {gap} at {hz} Hz for {stage}");
                    maxGap = Math.Max(maxGap, gap);
                }
                d.tool.Art.ContactPoint.localPosition = new(0,-.025f,.083f);
                d.Aim(body, false, true, hz);
                Rest(body);
                Hold(body, true, "Insulated");
                Expect(!d.tool.Art.gameObject.activeInHierarchy, "Held wrap remained after transfer");
                d.Switch("protect");
                d.tool.Art.ContactPoint.localPosition = new(0,.04f,.021f);
                Rest(hand);
                Hold(hand, false, "Separated");
                Expect(!d.attempt.Has("protect") && d.tool.Art.gameObject.activeInHierarchy, "Missing release gate");
                Rest(hand);
                Hold(hand, false, "Covered");
                Expect(d.attempt.Has("protect") && !d.tool.Art.gameObject.activeInHierarchy, "Final loose cover");
                d.care.Release();
                sets++;
            }
            foreach (bool assist in new[]{false,true})
            {
                var d = new Drill(true, true, 90, 4, "shelter", assist:assist);
                d.room.CastStage.actor = actor;
                var body = d.Place(j["ClothingTarget"].position, 0, "shelter");
                d.Grab();
                var before = d.tool.transform.localPosition;
                var axis = d.tool.transform.forward;
                d.tool.PresentAt(body, Vector3.right, d.dt, false, displayOffset:Vector3.left);
                d.care.Use(body, true, d.dt);
                Expect(d.tool.transform.localPosition == before && d.tool.transform.forward == axis, "Tracked transform");
            }
            var error = new Drill(true, false, 90, 4, "shelter");
            error.room.CastStage.actor = actor;
            var jacket = error.Place(j["ClothingTarget"].position, 0, "shelter");
            var fingers = error.Place(j["ColdHandTarget"].position, 0, "protect");
            error.Grab();
            error.Aim(jacket, false, true, 45);
            error.Aim(jacket, false);
            error.Aim(fingers, true, false, 45);
            Expect(error.attempt.Mistakes == 1 && error.care.TrailStage == "Open", "Wrong site still counts");
            Expect(Vector3.Distance(error.tool.Contact.position, fingers.transform.position) < .001f,
                "Wrong-site presentation must stay on the selected site");
            error.Aim(jacket, false);
            error.Aim(jacket, true, false, 11);
            error.care.Interrupt();
            error.Grab();
            error.Aim(jacket, false, false, 45);
            error.Aim(jacket, true, false, 45);
            Expect(error.attempt.Has("shelter") && error.attempt.Mistakes == 1, "Interrupted placement can resume");
        }
        Console.WriteLine($"PASS {sets} paths through opening, placing, separating and covering. Max settle error {maxGap*1000:F2} mm.");
        checks = 0;
    }

    static void EmitPositions()
    {
        string line;
        while ((line = Console.ReadLine()) != null)
        {
            var parts = line.Split(' ');
            int index = 0;
            float Read() => float.Parse(parts[index++]);
            Vector3 Point() => new(Read(), Read(), Read());
            var actor = new PulseCastActor(parts[index++]);
            foreach (string joint in Joints) actor.sockets[joint] = new Transform { position = Point() };
            var output = new StringBuilder();
            void Put(Vector3 p) => output.Append($"{p.x:R} {p.y:R} {p.z:R} ");
            if (index == parts.Length)
            {
                Put(((ITrailDisplay)actor).LayerOffset(true, actor.Facing));
                Put(((ITrailDisplay)actor).LayerOffset(false, actor.Facing));
            }
            else if (parts[index] == "follow")
            {
                index++;
                string key = parts[index++];
                bool drape = key == "shelter";
                var d = new Drill(false, false, 30, 4, key);
                d.room.CastStage.actor = actor;
                var site = d.Place(actor.Bone(drape ? "ClothingTarget" : "ColdHandTarget").position, 0, key);
                d.Grab();
                var tip = d.tool.Art.ContactPoint.localPosition = Point();
                d.tool.transform.SetPositionAndRotation(Point() - tip, Quaternion.identity);
                d.care.FollowForStudy(site, drape, d.dt);
                Put(d.tool.Contact.position);
            }
            else
            {
                // The normal assisted route with the camera aimed directly at
                // the socket. Release the opened wrap slightly before commit
                // to exercise its withdrawal while still visible.
                bool drape = parts[index++] == "shelter";
                int hz = (int)Read();
                var d = new Drill(false, false, hz, 4, "shelter");
                d.room.CastStage.actor = actor;
                d.room.patients[0].transform.position = Vector3.zero;
                var coat = d.Place(actor.Bone("ClothingTarget").position, 0, "shelter");
                var hand = d.Place(actor.Bone("ColdHandTarget").position, 0, "protect");
                var t = drape ? coat : hand;
                var eye = d.eye.transform;
                eye.position = Point();
                eye.rotation = Quaternion.LookRotation(t.transform.position-eye.position, Vector3.up);
                d.Grab();
                void Use(TreatmentTarget site, bool press, bool second=false) => d.care.Use(site, press, d.dt, second);
                for (int i=0; i<hz; i++) Use(coat, false, true);
                Use(coat, false);
                if (!drape)
                {
                    for (int i=0; i<hz; i++) Use(coat, true);
                    d.Switch("protect");
                }
                d.tool.Art.ContactPoint.localPosition = Point();
                for (int i=0; i<hz/2; i++) Use(t, false);
                void Record()
                {
                    var x = d.tool.transform;
                    Put(d.tool.Contact.position); Put(x.right); Put(x.up); Put(x.forward);
                }
                Record();
                for (int i=0; i<hz && d.care.TrailStage != "Separated"; i++)
                {
                    if (drape && (i+1)*d.dt >= .35f) break;
                    Use(t, true);
                    Record();
                }
                Expect(d.care.TrailStage == (drape ? "Open" : "Separated"), "Unexpected sample state");
                for (int i=0; i<hz*.4f; i++) { Use(t, false); Record(); }
            }
            Console.WriteLine(output.ToString());
        }
    }
}

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        // Exercise the visual interpolation alone for a full moving clip,
        // beyond the moment at which a completed action would hide the pack.
        internal void FollowForStudy(TreatmentTarget site, bool drape, float dt) =>
            ShowLayer(site, site, drape, Outward(site), dt);
    }
}
