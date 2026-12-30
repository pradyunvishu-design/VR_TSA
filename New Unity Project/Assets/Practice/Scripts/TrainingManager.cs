using UnityEngine;
namespace First180.Practice
{
    public class TrainingManager : MonoBehaviour
    {
        public string currentInstruction;
        public int attemptErrors,masteryScore;
        PracticeRoom room;TreatmentTarget[] targets;TreatmentTool[] tools;
        void Start(){room=GetComponent<PracticeRoom>();targets=FindObjectsByType<TreatmentTarget>();tools=FindObjectsByType<TreatmentTool>();}
        void Update()
        {
            bool hints=room && !room.Assessment && room.encounter!=null && !room.Suspended &&
                !room.SelectingPatient && !room.SelectingCondition && !room.encounter.CareComplete;
            string action=hints?room.encounter.NextAction:"";
            currentInstruction=hints?room.encounter.NextInstruction:"";
            attemptErrors=room.encounter?.Mistakes??0;masteryScore=room.result?.score??0;
            foreach(var target in targets)if(target){var r=target.GetComponent<Renderer>();if(r)r.enabled=hints && target.patientId==0 && target.Accepts(action);}
            foreach(var tool in tools)if(tool){var light=tool.GetComponent<Light>();if(light)light.enabled=hints && tool.actionId==action;}
        }
    }
}
