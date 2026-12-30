using First180.Practice;
using System;

static partial class PulseTests
{
    static void Snapshots()
    {
        var evidence=new[]{"swelling","cough","forearm","missing","waxy"};
        foreach(var def in ScenarioCatalog.All)
        for(int seed=0;seed<40;seed++)
        {
            var visit=EmergencyDirector.Rehearse(def.id,true,seed);
            var caseData=visit.CreateDefinition(180);
            var encounter=new Encounter(def.id,true,caseData);
            var course=new PatientCourse(visit);
            var observations=new PatientFindings();
            string Read()=>PatientFindings.Describe(caseData,course,encounter);
            course.Begin();
            Check(Read()==caseData.symptoms,"Initial signs were hidden");
            var missed=new Encounter(def.id,true).Finish(80,false,true);
            Check(missed.ending=="Patient became unresponsive" && missed.nextPractice.Contains("No call connected") &&
                missed.callSeconds<0 && Array.IndexOf(missed.missingSteps,"call")>=0,
                "Escalation fabricated an emergency service handoff");
            Check(!observations.Matches(0,0) && !observations.Matches(-1,-1) && !observations.Matches(3,3),
                "No priority credit without a first observation");
            var first=observations.Save(0,Read());
            Check(observations.Matches(0,0) && !observations.Matches(1,0) && !observations.Matches(1,1),
                "Only the selected, inspected person's own record may be used");
            observations.Save(1,"Small scrape");
            observations.Save(2,"Calm");
            course.Harm();
            Check(course.Stage==PatientStage.Declining && Read().Contains(evidence[def.id]),
                "Missing delayed symptoms "+Read());
            Check(observations.Recall(0)=="Last check · "+first &&
                observations.Recall(1)=="Last check · Small scrape" &&
                observations.Recall(2)=="Last check · Calm","Records changed at a distance");
            int n=0;
            while (course.Stability>32 && ++n<30) course.Harm();
            Check(course.Stage==PatientStage.Critical && Read().Contains(evidence[def.id]) &&
                Read().Contains("weaker"),"Critical observation lost the original presentation");
            Check(observations.Save(0,Read())==Read() && observations.Recall(0).Contains("weaker"),
                "Cannot refresh record on recheck");
            course=new PatientCourse(visit);
            course.Begin();
            encounter.ChoosePatient(0,0);
            foreach(var action in caseData.actions)
            {
                if(action=="monitor") break;
                encounter.Perform(action,1);
                course.Apply(action);
                if(action=="shelter") Check(Read().Contains("Out of the wind"),"Wind protection not reflected");
            }
            course.Advance(4f);
            Check(course.Stable && Read()!=caseData.symptoms && !Read().Contains("weaker"),"Outdated presentation");
            if (def.id==1) Check(Read().Contains("speak again") && !Read().Contains("cannot"),"Diner status");
        }
        Console.WriteLine("PASS delayed evidence, record isolation and post-care cues through 200 courses");
    }
}
