using System;
using System.Globalization;
using UnityEngine;

namespace First180.Practice
{
    internal sealed partial class RecordingDirector
    {
        void Play()
        {
            var part=run.Part;
            if (part.kind==RecordingKind.Results) return; // Review studio owns this lens and the read-only board.
            if (part.kind==RecordingKind.Gallery || part.OnlyView)
            {
                double at=timeline.CountIn ? 0 : Math.Min(timeline.Local,part.end-part.start-.0001);
                if (!view.Establish(part,at)) throw new InvalidOperationException("Missing camera survey.");
                return;
            }
            if (run.Recorded)
            {
                if (room.result==null) throw new InvalidOperationException("The case receipt lost its source.");
                return;
            }
            if (room.result!=null) throw new InvalidOperationException("A case did not deliver its own report.");
            if (!room.EmergencyActive)
            {
                if (timeline.Local>75) throw new InvalidOperationException("No observable incident at this mark.");
                if (!view.Establish(part,timeline.Local)) throw new InvalidOperationException("Lead out of view.");
                return;
            }
            if (!inputs.Done) inputs.Step(Time.deltaTime);
            if (inputs.Done && !run.Recorded && room.elapsed>65)
                throw new InvalidOperationException("Awaiting an unconfirmed handover.");
        }

        void Report()
        {
            if (completed)
                Debug.Log(string.Format(CultureInfo.InvariantCulture,
                    "PULSE automated desktop rehearsal finished in {0:0.000} s (+{1:0.000} s). " +
                    "Five assessment records. Preparation excluded. No learner credit or video file.",
                    timeline.Elapsed,timeline.Drift));
            else Debug.Log("PULSE rehearsal ended. "+reason+" Learner profile unchanged.");
        }
    }
}
