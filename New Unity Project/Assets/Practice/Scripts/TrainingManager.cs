using UnityEngine;

namespace First180.Practice
{
    public class TrainingManager : MonoBehaviour
    {
        public string currentInstruction;
        public int attemptErrors,masteryScore;
        PracticeRoom room;
        TreatmentTarget[] targets;
        Renderer[] markers;
        TreatmentTool[] tools;
        Light[] guides;
        string previous;
        float refresh;

        void Start()
        {
            room=GetComponent<PracticeRoom>();
            targets=FindObjectsByType<TreatmentTarget>();
            tools=FindObjectsByType<TreatmentTool>();
            markers=new Renderer[targets.Length];
            guides=new Light[tools.Length];
            for(int i=0;i<targets.Length;++i) markers[i]=targets[i].GetComponent<Renderer>();
            for(int i=0;i<tools.Length;++i) guides[i]=tools[i].GetComponent<Light>();
            Update();
        }

        void Update()
        {
            if(!room) return;
            var visit=room.encounter;
            bool hints=!room.Assessment && visit!=null && visit.SelectedPatient==0 && !room.Suspended &&
                room.EmergencyActive && !room.SelectingPatient && !room.SelectingCondition && !visit.CareComplete;
            attemptErrors=visit?.Mistakes??0;
            masteryScore=room.result?.score??0;
            string action=hints?visit.NextAction:"";
            if(previous!=action || Time.unscaledTime>=refresh)
            {
                currentInstruction=hints?room.CurrentTrainingInstruction:"";
                refresh=Time.unscaledTime+.2f;
            }
            if(previous==action) return;
            previous=action;
            // Personal equipment and an unassisted visual check never need a trip to
            // a highlighted cart or a bright point on the patient's face.
            bool physical=hints && action is not ("safety" or "monitor" or "call");
            for(int i=0;i<targets.Length;++i)
                if(markers[i] && targets[i])
                    markers[i].enabled=physical && targets[i].patientId==0 && targets[i].Accepts(action);
            for(int i=0;i<tools.Length;++i)
                if(guides[i] && tools[i])
                    guides[i].enabled=physical && !tools[i].Gesture && tools[i].actionId==action;
        }
    }
}
