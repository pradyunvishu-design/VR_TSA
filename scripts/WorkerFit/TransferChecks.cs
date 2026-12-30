// Linked into the isolated managed care fixture by check.py.
using System;
using System.Linq;
using UnityEngine;
using First180.Practice;

static partial class CareChecks
{
    static CareChecks()
    {
        foreach (int room in new[] { 2, 3 })
        foreach (bool exam in new[] { false, true })
        {
            var interrupted = new Drill(exam, false, 90, room, "pressure");
            interrupted.Grab();
            interrupted.Aim(interrupted.wound, true, false, 90);
            interrupted.Aim(interrupted.wound, true, true, 5);
            interrupted.care.EndContact();
            Expect(interrupted.tool.Art.gameObject.activeInHierarchy && interrupted.tool.Held &&
                !interrupted.care.PressureTransferred && !interrupted.attempt.Has("pressure"),
                "Breaking contact before a successful transfer must leave the pad visible");
            interrupted.care.Release();
        }

        int transferred = 0, duplicates = 0, early = 0;
        foreach (int room in new[] { 2, 3 })
        foreach (bool exam in new[] { false, true })
        foreach (int route in new[] { 0, 1, 2 })
        foreach (int hz in new[] { 15, 30, 72, 90, 144 })
        for (int seed = 0; seed < 8; seed++)
        {
            bool tracked = route != 0, assist = route == 1;
            var d = new Drill(exam, tracked, hz, room, "pressure", assist:assist, seed:seed);
            d.Grab();
            var pad = d.tool;
            bool Visible() => pad.Art.gameObject.activeInHierarchy;
            if (assist) d.grip.position = d.wound.transform.position - Vector3.forward * .55f;
            if (route == 2)
            {
                d.Touch(d.wound.transform.position, 0);
                d.other.position = d.wound.transform.position + Vector3.right * .10f - Vector3.forward * .08f;
            }
            void Hold(bool press, bool support, int frames)
            {
                if (tracked) d.Xr(press, support, frames, 0, !assist);
                else d.Aim(d.wound, press, support, frames);
            }
            Hold(true, false, hz);
            Expect(Visible() && d.care.DirectPressure && !d.care.PressureTransferred, "Pad lost during pressure");
            Hold(true, true, 1);
            Expect(Visible() && !d.care.PressureTransferred, "Pad hidden during the handoff");
            for (int i=0; i<hz && !d.care.PressureTransferred; ++i) Hold(true, true, 1);
            Expect(d.care.PressureTransferred && d.attempt.Has("pressure") && d.attempt.Mistakes == 0,
                $"Handoff failed {room} {exam} {route} {hz} {seed}");
            transferred++;
            if (d.room.Visit.earlyResolution) early++;
            bool duplicate = Visible();
            Hold(false, false, hz/2);
            if (duplicate || Visible()) duplicates++;
            Expect(d.care.held == pad && pad.Held && d.room.Primary.Course.PressureMaintained,
                "Transfer must preserve the player's grip and the patient state");
            if ((seed & 1) == 0) d.care.Release();
            else d.care.Interrupt();
            Expect(!d.care.held && Visible() && !pad.Held, "Release must restore the tray representation");
            d.Grab();
            var rest = pad.transform.localPosition;
            Hold(true, true, hz/2);
            Expect(Visible() && pad.transform.localPosition == rest, "A fresh pickup must stay at its grip");
            Expect(d.attempt.events.Count(e => e.action == "intervention-start") == 1 &&
                d.attempt.Mistakes == 0 && d.room.Primary.Course.PressureMaintained, "Repeat pickup changed care");
            d.care.Release();
        }
        Console.WriteLine($"Worker transfers {transferred}, early secured pads {early}, held duplicates {duplicates}");
        Expect(early > 0 && duplicates == 0, "A successful handoff must remove the held pad graphic");
        checks = 0;
    }
}
