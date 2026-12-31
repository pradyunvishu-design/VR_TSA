using UnityEngine;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        void BuildHub()
        {
            Fit("Entry","Walk to a glowing window, or start a case here. Earn 100% on each training case to unlock the independent run.",
                40,184,920,97,30,Dim);
            for(int i=0;i<5;++i)
            {
                int id=i;
                float y=296+81*i;
                string title=ScenarioCatalog.All[i].title;
                var grade=session.best[i];
                card.Strip("Row",40,y,704,68,Deep);
                Select(title+"   "+grade+"%",title,40,y,704,68,()=>session.StartTraining(id),out _);
                Fit("Best",grade+"%",765,y,180,68,35,grade==100?Mint:Paper,true,TextAnchor.MiddleRight);
                if (grade>0) card.Strip("Progress",40,y+65,704*grade/100f,3,Mint);
            }
            bool open=session.CanCertify;
            Button(open?"Start certification":"Certification locked",40,726,553,95,
                ()=>session.StartCertification(),open,open);
            Button("Back to gallery",605,726,355,95,room.ToggleGallery);
        }

        void PatientStrip()
        {
            patientIdentity=Fit("Patient","",40,190,920,52,28,Mint,true);
            body=Fit("Findings","",40,246,920,151,31,Paper,false,TextAnchor.UpperLeft);
        }

        void BuildPatients()
        {
            PatientStrip();
            for(int slot=0;slot<3;++slot)
            {
                int id=room.PatientInSlot(slot);
                float x=40+311*slot;
                string label="Inspect patient "+room.patientLabels[id];
                inspectButtons[id]=Select(label,label,x,422,298,91,()=>room.Inspect(id),out recordNames[id]);
                selected[id]=card.Strip("Selection",x,509,298,4,Mint);
            }
            prioritize=Select("Prioritize inspected patient","",40,537,920,90,
                ()=>room.ChoosePatient(room.inspected),out priorityLabel,true);
            if (room.RevisingPriority) Button("Keep current selection",40,649,920,76,room.ReturnToCare);
            else Fit("Record",room.Assessment ? "Point at someone nearby and tap the trigger to add their record." :
                "Stand near a person to inspect. Earlier findings remain available for review.",
                40,643,920,92,28,Dim);
            ContactRow(757);
        }

        void RefreshPatients()
        {
            bool ready=room.CanPrioritize(room.inspected);
            prioritize.SetAvailable(ready);
            priorityLabel.color=ready?Ink:Dim;
            priorityLabel.text=ready ? "Prioritize patient "+room.patientLabels[room.inspected] : "Choose a patient first";
            body.text=room.SearchFindings;
            for (int id=0; id<inspectButtons.Length; id++)
            {
                bool known=room.Identified(id);
                bool present=known && room.CanObserve(room.patients[id].transform);
                bool saved=!present && room.CanReview(id);
                bool available=present || saved;
                inspectButtons[id].SetAvailable(available);
                selected[id].enabled=room.inspected==id;
                recordNames[id].color=available?Paper:Dim;
                recordNames[id].text=known?(saved?"Review patient ":"Inspect patient ")+room.patientLabels[id]:"No record";
            }
        }

        void BuildDecision()
        {
            PatientStrip();
            for(int slot=0;slot<5;++slot)
            {
                int id=slot;
                Button(ScenarioCatalog.All[id].title,40+466*(slot%2),411+102*(slot/2),454,88,
                    ()=>room.Diagnose(id));
            }
            Button("Continue care",506,615,454,88,room.ReturnToCare);
            Button("Change patient",40,754,454,82,room.ReviewPatient);
            Select("Hide panel","Hide   ·   B / Y to recall",506,754,454,82,()=>flow.Fold(),out _);
        }

        void BuildCare()
        {
            patientIdentity=Fit("Patient","",40,186,450,51,28,Mint,true);
            taskTitle=Fit("Status","",498,186,462,51,26,Dim,true,TextAnchor.MiddleRight);
            body=Fit("Details","",40,249,920,167,31,Paper,false,TextAnchor.UpperLeft);
            card.Strip("Equipment tray",40,429,920,116,Deep);
            equipment=Fit("Equipment","",60,432,880,105,28,Paper);
            BuildHandRow();
            fill=card.Strip("Contact time",40,539,1,6,Mint);
            Select("View patient record","",40,573,453,77,()=>showingObservation=!showingObservation,out recordToggle);
            Button("Change patient",507,573,453,77,room.ReviewPatient);
            Button("Review condition",40,663,453,77,room.ReviewDiagnosis);
            if (room.Assessment)
                Select("Finish case and hand over",room.HandoffLabel,507,663,453,77,room.RequestHandoff,out handoffLabel);
            else Button("Return to hub",507,663,453,77,room.OfferReturn);
            ContactRow(757);
        }

        void RefreshCare()
        {
            taskTitle.text=room.Assessment ? $"{room.elapsed:0} s    /    {room.Definition.timeLimit:0} s" : room.TrainingStepLabel;
            body.text=showingObservation ? room.RecordedFinding : room.Assessment ?
                string.IsNullOrEmpty(room.feedback)?"Your actions are being recorded.":room.feedback :
                room.CurrentTrainingInstruction + (room.encounter!=null && CareFocus.Kind(room.encounter.NextAction).Length>0
                    ? "  "+CareFocus.Lesson(CareFocus.Kind(room.encounter.NextAction), room.encounter.NextAction) : "");
            recordToggle.text=showingObservation?"Back to task":"View patient record";
            if (handoffLabel) handoffLabel.text=room.HandoffLabel;
            string item=treatment && treatment.held ? treatment.held.name : "";
            string area=treatment?treatment.AimedArea:"";
            if (!string.IsNullOrEmpty(area)) item+="    /    "+area;
            RefreshHandRow(!string.IsNullOrEmpty(item) || treatment && treatment.Checking);
            equipment.text=string.IsNullOrEmpty(item) ?
                room.CoachHands ? "Choose Hand poses and grip the motion you want to practice." :
                "Grip equipment or choose a hand pose. Trigger to use." :
                item+"\n"+treatment.status;
            ResizeBar(fill,treatment?920*Mathf.Clamp01(treatment.progress):0);
        }

        void BuildRecord()
        {
            var attempt=room.result;
            if (room.Assessment)
            {
                Fit("Status",ReviewTotals.Receipt(attempt),40,212,920,74,43,
                    attempt.escalated || attempt.timedOut ? Brass : Mint,true);
                Fit("Next",ReviewTotals.NextStep(session.round),40,300,920,117,32,Paper);
                Button(session.round==4?"View final results":"Continue to next case",40,459,920,99,
                    session.Next,true);
                return;
            }
            bool mastered=attempt.score==100;
            Fit("Score",attempt.score+"%",40,189,244,133,82,mastered?Mint:Brass,true);
            Fit("Result",mastered?"Scenario mastered":"Try again for 100%",313,205,644,65,42,Paper,true);
            Fit("Stats",$"{attempt.stepsCompleted} / {attempt.stepsRequired} actions     {attempt.mistakes} errors     {attempt.seconds:0.0} s",
                313,274,644,54,30,Dim);
            string note=mastered ? "Your best result is saved in the training hub." : attempt.nextPractice;
            Fit("Practice",CareFocus.Takeaway(room.scenarioId)+"  "+
                (string.IsNullOrEmpty(note)?"Complete each step without an error.":note),
                40,333,920,105,30,Paper);
            Button("Retry training",40,463,453,94,()=>session.StartTraining(room.scenarioId),!mastered);
            Button("Return to hub",507,463,453,94,session.BackToHub,mastered);
        }
    }
}
