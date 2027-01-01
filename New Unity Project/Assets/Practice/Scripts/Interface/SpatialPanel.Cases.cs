using UnityEngine;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        void BuildHub()
        {
            Fit("Entry",session.GalleryUnavailable ? "Gallery unavailable. Select a case or retry the gallery." : "Walk to an exhibit or choose a session. Earn 100% on each case to unlock the assessment.",
                40,184,599,97,27,Dim);
            Button("CPR practice",659,193,301,78,()=>RhythmDrill.Open(room));
            for(int i=0;i<5;++i)
            {
                int id=i;
                float y=296+81*i;
                string title=ScenarioCatalog.All[i].title;
                var grade=session.best[i];
                card.Strip("Best score",756,y,204,68,Deep);
                Select(title+"   "+grade+"%",title,40,y,704,68,()=>session.StartTraining(id),out var name);
                name.alignment=TextAnchor.MiddleLeft;
                Fit("Best",grade+"%",768,y,174,68,32,grade==100?Mint:Paper,true,TextAnchor.MiddleRight);
                if (grade>0) card.Strip("Progress",40,y+65,704*grade/100f,3,Mint);
            }
            bool open=session.CanCertify;
            Button(open?"Start certification":"Certification locked",40,726,553,95,
                ()=>session.StartCertification(),open,open);
            if (session.GalleryUnavailable) Button("Retry gallery",605,726,355,95,session.BackToHub);
            else Button("Back to gallery",605,726,355,95,room.ToggleGallery);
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

        void ToggleCareSize()
        {
            if (stage!=PanelMode.Care || room.Suspended) return;
            flow.ToggleDetails();
            // Replace the visible surface and its hit plane together. Keep the
            // same world anchor so the player can look back to the same spot.
            Build();
        }

        void BuildCompactCare()
        {
            card=new PulseSurface(content,"Patient care",Vector3.zero,.00114f,900,478);
            card.RailStrip("Header",0,0,900,78);
            card.Frame();
            patientIdentity=Fit("Patient","",28,12,382,54,30,Mint,true);
            taskTitle=Fit("Status","",418,12,454,54,26,Paper,false,TextAnchor.MiddleRight);
            body=Fit("Details","",28,86,844,134,30,Paper);
            BuildEquipment(28,228);
            Select("Care details","Details",28,366,142,86,ToggleCareSize,out _,true);
            Select("Review condition","Condition",180,366,172,86,room.ReviewDiagnosis,out _);
            Select("Talk or use phone","Talk / phone",362,366,152,86,()=>room.Talk?.ToggleControls(),out _);
            if (room.Assessment)
                Select("Finish case and hand over",room.HandoffLabel,524,366,216,86,room.RequestHandoff,out handoffLabel);
            else Button("Ask ROOK",524,366,216,86,room.AskRook);
            Select("Hide panel","Hide\nB / Y",750,366,122,86,()=>flow.Fold(),out _);
        }

        void BuildCare()
        {
            patientIdentity=Fit("Patient","",40,186,450,51,28,Mint,true);
            taskTitle=Fit("Status","",498,186,462,51,26,Dim,true,TextAnchor.MiddleRight);
            body=Fit("Details","",40,249,920,167,31,Paper,false,TextAnchor.UpperLeft);
            BuildEquipment(40,429);
            Select("View patient record","",40,573,453,77,()=>flow.ToggleFindings(),out recordToggle);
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
            body.text=flow.Findings ? room.RecordedFinding : room.Assessment ?
                string.IsNullOrEmpty(room.feedback)?"Your actions are being recorded.":room.feedback :
                room.CurrentTrainingInstruction;
            if (recordToggle) recordToggle.text=flow.Findings?"Back to task":"View patient record";
            if (handoffLabel) handoffLabel.text=room.HandoffLabel;
            string item=treatment && treatment.held ? treatment.held.name : "";
            string area=treatment?treatment.AimedArea:"";
            bool checking=treatment && treatment.Checking;
            RefreshHandRow(item.Length!=0 || checking);
            if (checking && item.Length==0) equipment.text="Checking patient";
            else if (item.Length==0)
                equipment.text=room.CoachHands ? "Choose Hand poses and grip a pose." :
                    "Grip to pick up. Trigger to use.";
            else
            {
                string status=treatment.status??"";
                if (!string.IsNullOrEmpty(area)) item+="  ·  "+area;
                if (status==body.text || status.Length==0) equipment.text=item;
                else if (status.StartsWith(item,System.StringComparison.Ordinal)) equipment.text=status;
                else equipment.text=item+"\n"+status;
            }
            ResizeBar(fill,treatment?trayWidth*Mathf.Clamp01(treatment.progress):0);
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
            string note=attempt.precision>=0 ?
                (attempt.completed ? "Precision   " : "Partial precision   ")+attempt.precision+"%     /     "+
                (attempt.completed?attempt.skillStars+" of 3 stars     /     ":"")+"Best streak   "+attempt.cleanStreak+
                (attempt.skillBest>=0?"     /     Best   "+attempt.skillBest+"%":"") :
                mastered ? "Your best result is saved in the training hub." : attempt.nextPractice;
            Fit("Practice",string.IsNullOrEmpty(note)?"Complete each step without an error.":note,
                40,333,920,105,30,Paper);
            Button("Retry training",40,463,453,94,()=>session.StartTraining(room.scenarioId),!mastered);
            Button("Return to hub",507,463,453,94,session.BackToHub,mastered);
        }
    }
}
