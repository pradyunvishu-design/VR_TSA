using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        // Dispatch and workshop have a simulated stop at onset. A short settle is
        // used only to keep the scene report in step with the animation.
        internal bool SurroundingsVisible => EmergencyActive && !Suspended && (scenarioId switch
        {
            2 => elapsed >= .55f,
            3 => elapsed >= .16f,
            _ => true
        });

        internal string Surroundings => scenarioId switch
        {
            0 => "Café · A cup on the floor. People moving near the serving counter.",
            1 => "Dining hall · Occupied chairs and trays in the aisle.",
            2 => "Dispatch lane · The trolley has stopped. Parcels on the floor.",
            3 => "Workshop · Staff report the equipment is isolated. The guard stays closed.",
            _ => encounter!=null && encounter.Has("shelter") ?
                "North Ridge · Wind on the return route." : "North Ridge · Exposed snow, wind and a nearby shelter."
        };

        internal string RecordedFinding => lastFindings.Recall(encounter?.SelectedPatient??-1);

        internal void ShowObservation(string value)
        {
            if (Talk && !Talk.ShowingCaption) Talk.Notify(value);
        }

        internal void ConsentGranted(int id)
        {
            // Talk covers ROOK and pauses the caption timer. Replace the permission prompt
            // before it can reappear, only for the current first-contact check.
            if (Assessment || RevisingPriority || RevisingDiagnosis || encounter==null ||
                encounter.SelectedPatient!=id || encounter.NextAction!="safety") return;
            if (TryGetComponent<TreatmentManager>(out var care) && care.HasSurvey)
                CoachTechnique(ContactInstruction);
        }

        internal string ContactInstruction
        {
            get
            {
                if (Assessment || encounter==null) return "";
                bool vr=VRInteractionManager.Active;
                TryGetComponent<TreatmentManager>(out var care);
                bool holding=care && care.held && (care.held.actionId is "safety" or "monitor");
                // A hand pose still owns the grip even though the palm looks empty.
                // The other controller can support a procedure, but cannot start a scan.
                if (care && care.held && !holding)
                {
                    bool pose=care.held.actionId is "backblows" or "thrusts" or "rub" or "loosen";
                    string release=vr ? "Release the grip button" : "Press Q";
                    return release+(pose ? " to end the hand pose before checking." : " to free your hands before checking.");
                }
                string hold=vr ? holding?"Hold the trigger":"Hold a free trigger" : holding?"Hold F":"Hold F with empty hands";
                bool monitor=encounter.Has("safety");
                if (care && !care.HasSurvey)
                    return hold+" and sweep left to right to check your surroundings. Your gloves are already on.";
                if (!monitor && Talk && !Talk.HasConsent(encounter.SelectedPatient))
                    return vr ? "Face them, tap the talk button and ask for permission. Watch for a nod if they cannot speak." :
                        "Face them, press C and ask for permission. Watch for a nod if they cannot speak.";
                if (care && care.AreasChecked!=CheckArea.None)
                {
                    string zone=(care.AreasChecked&CheckArea.Face)==0 ? "face for responsiveness" :
                        (care.AreasChecked&CheckArea.Chest)==0 ? "chest for breathing" : "dressing for fresh bleeding";
                    return hold+" and check the "+zone+".";
                }
                if (monitor)
                    return encounter.Has("pressure") ?
                        hold+" and check the face, chest and dressing again. Watch for fresh bleeding." :
                        hold+" and check the face and chest again. Stay with the person.";
                return hold+" and aim briefly at the face and chest. Check for trouble breathing or severe bleeding.";
            }
        }
    }
}
