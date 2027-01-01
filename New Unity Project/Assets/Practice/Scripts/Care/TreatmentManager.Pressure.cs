using UnityEngine;
using SignalPad = First180.Practice.PressurePractice.Signal;

namespace First180.Practice
{
    public partial class TreatmentManager
    {
        readonly PressurePractice pressure = new PressurePractice();
        public bool DirectPressure => pressure.Maintained;
        public bool PressureTransferred => pressure.Phase == PressurePractice.State.Supported;
        bool transferRequest;
        float pressureInvalid;

        void UsePressure(in ToolFrame frame, bool altDown)
        {
            ShowAim(frame, "Pad contact", Centering(frame), pressure.Progress, .5f);
            skill.SamplePad(frame.pressed,frame.dt);
            if (PressureTransferred) return;
            var site = frame.target;
            var selected = room.encounter.SelectedPatient;
            bool person = site && site.patientId == selected;
            bool wound = person && site.Accepts("pressure");
            if (frame.assisted && held.Desktop)
                held.PresentAt(frame.pressed && person ? site : null,person ? -Outward(site) : Vector3.forward,frame.dt,false);
            if (room.encounter.Evaluate("pressure") != CareDecision.Recorded)
            {
                if (!frame.pressed || !person) { latched = false; pressureInvalid = 0; }
                else if (!latched && (pressureInvalid+=frame.dt) >= .3f)
                {
                    latched = true;
                    Commit("pressure");
                }
                return;
            }
            if (!frame.assisted && !frame.secondaryVisible)
            {
                EndPressure(true);
                status = "Lost the second controller. Reconnect or use one-hand controls.";
                return;
            }
            bool against = wound && (frame.assisted || Vector3.Dot(frame.axis,-Outward(site)) > .25f);
            if (altDown && frame.assisted && pressure.Maintained) transferRequest = true;
            bool support = frame.assisted ? transferRequest : against && frame.secondaryVisible &&
                frame.secondary && Vector3.Distance(frame.support,site.transform.position) < .22f;
            var signal = pressure.Sample(frame.pressed,person,against,support,frame.dt);
            progress = pressure.Progress;
            skill.Advance(progress);
            if (signal == SignalPad.Started || pressure.Maintained)
            {
                // Ignore the mechanism's brief contact-loss grace interval.
                if (against && frame.pressed) skill.Hold("pressure", frame.dt, skill.InZone);
                if (signal == SignalPad.Relieved) skill.FinishHold("pressure", true);
            }
            PressureResponse(signal,frame.assisted);
        }

        void EndPressure(bool technical)
        {
            transferRequest = false;
            pressureInvalid = 0;
            PressureResponse(pressure.Cancel(technical),Assisted);
        }

        void PressureResponse(SignalPad signal, bool assisted)
        {
            if (signal == SignalPad.None) return;
            switch (signal)
            {
                case SignalPad.Started:
                    room.Primary?.Course?.DirectContact(true);
                    room.encounter.Note("intervention-start",room.elapsed,"Steady pressure over covered wound",
                        ActionKind.Milestone);
                    Pulse(.23f);
                    Emit("care.pad");
                    break;
                case SignalPad.Ready:
                    room.Primary?.Course?.DirectContact(true, ready: true);
                    bool first = room.Visit.earlyResolution;
                    string instruction = first ? "No new bleeding. Keep the pad in place and secure it." :
                        "Bleeding continues. Have the responsive worker help hold the pad as you prepare the next device.";
                    Report(instruction + (assisted ? held.Desktop ? " Keep holding F and press R." :
                        " Keep the trigger held and press the upper face button." :
                        " Cover the pad with your second palm and trigger."));
                    break;
                case SignalPad.Relieved:
                    var pad = held;
                    if (Commit("pressure"))
                    {
                        // The worker's palm or secured dressing now occupies the site.
                        // Retain the grip until release restores the tray representation.
                        if (pad && pad.Held && pad.Art) pad.Art.gameObject.SetActive(false);
                        if (room.Visit.earlyResolution)
                            Note("pad_secured","Dressing secured over the original pad");
                        else Note("pad_handover","Worker assists with maintained pressure");
                        Pulse(.32f,.065f,true);
                        Emit("care.fabric");
                    }
                    break;
                case SignalPad.Wrong:
                    Miss("Place the flat side of the dressing directly over the source of bleeding.");
                    break;
                case SignalPad.Interrupted:
                case SignalPad.Lost:
                    if (signal == SignalPad.Lost) skill.FinishHold("pressure", false);
                    else skill.CancelHold();
                    transferRequest = false;
                    room.Primary?.Course?.DirectContact(false);
                    if (signal == SignalPad.Lost)
                        Miss("Pressure was interrupted before support was in place. Resume pressure over the original dressing.");
                    else Note("input_loss","Dressing contact interrupted by a device or menu");
                    break;
            }
        }
    }
}
