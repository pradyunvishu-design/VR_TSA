using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        void BuildHub()
        {
            if(room.shelf!=PracticeRoom.Shelf.Cases){BuildShelf();return;}
            int mastered=0;
            foreach (int grade in session.best) if (grade==100) mastered++;
            Fit("Entry",session.GalleryUnavailable ? "Gallery unavailable. Select a case or retry the gallery." : $"{mastered} of 5 mastered\n"+(mastered==5?"Certification is available.":"Earn 100% in each scenario to qualify."),
                40,180,375,107,26,Dim);
            Button("Player / ROOK",430,193,259,78,()=>room.OpenShelf(PracticeRoom.Shelf.People));
            Button("CPR practice",701,193,259,78,()=>RhythmDrill.Open(room));
            for(int i=0;i<5;++i)
            {
                int id=i;
                float y=296+81*i;
                string title=ScenarioCatalog.All[i].title;
                var grade=session.best[i];
                card.Strip("Row divider",40,y+72,920,1,Line);
                var entry=Select(title+"   "+grade+"%",title,40,y,920,68,()=>session.StartTraining(id),out var name);
                CareFace(entry,Color.clear);
                name.rectTransform.sizeDelta=new Vector2(670,58);
                name.alignment=TextAnchor.MiddleLeft;
                Fit("Best",grade+"%",768,y,174,68,32,grade==100?Mint:Paper,true,TextAnchor.MiddleRight);
                card.Strip("Track",768,y+62,174,3,Hairline);
                if (grade>0) card.Strip("Progress",768,y+62,174*grade/100f,3,Mint);
            }
            bool open=session.CanCertify;
            Button(open?"Start certification":"Certification locked",40,726,553,95,
                ()=>session.StartCertification(),open,open);
            if (session.GalleryUnavailable) Button("Retry gallery",605,726,355,95,session.BackToHub);
            else Button("Back to gallery",605,726,355,95,room.ToggleGallery);
        }

        void PatientStrip()
        {
            patientIdentity=Fit("Patient","",40,190,920,52,28,Paper,true);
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
                selected[id]=card.Strip("Selection",x+107,509,84,4,Mint);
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
            Select("Hide panel","Hide   ·   B / Y",506,754,454,82,()=>flow.Fold(),out _);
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
            card=new PulseSurface(content,"Patient care",Vector3.down*.10f,.00109f,900,424);
            card.root.GetChild(0).GetComponent<Image>().color=CareInk;
            patientIdentity=Fit("Patient","",30,12,388,55,32,Paper,true);
            taskTitle=Fit("Status","",426,12,444,55,26,Dim,false,TextAnchor.MiddleRight);
            card.Strip("Divider",30,77,840,2,CareRule);
            body=Fit("Details","",30,88,840,112,32,Paper);
            BuildEquipment(24,206);
            card.Strip("Actions",24,332,852,2,CareRule);

            void ActionKey(string name,string label,float x,float width,System.Action action)
            {
                var key=Select(name,label,x,339,width,76,action,out var caption);
                CareFace(key,Color.clear);
                caption.fontStyle=FontStyle.Normal;
                caption.resizeTextMaxSize=28;
                caption.horizontalOverflow=HorizontalWrapMode.Overflow;
                if(x>14) card.Strip("Separator",x,359,2,36,CareRule);
            }

            ActionKey("Care details","Details",14,152,ToggleCareSize);
            ActionKey("Review condition","Condition",166,170,room.ReviewDiagnosis);
            ActionKey("Talk or use phone","Talk or call",336,182,()=>room.Talk?.ToggleControls());
            if (room.Assessment)
                Select("Finish case and hand over",room.HandoffLabel,518,339,226,76,room.RequestHandoff,out handoffLabel);
            else ActionKey("Ask ROOK","Ask ROOK",518,184,room.AskRook);
            ActionKey("Hide panel","Hide B/Y",room.Assessment?744:702,room.Assessment?142:184,()=>flow.Fold());
        }

        void BuildCare()
        {
            patientIdentity=Fit("Patient","",40,186,450,51,28,Paper,true);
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
            taskTitle.text=room.Assessment ? $"{room.elapsed:0} s    /    {room.Definition.timeLimit:0} s" :
                flow.CareDetails ? room.TrainingStepLabel :
                $"Training    {room.encounter.Step} of {room.encounter.RequiredSteps} complete";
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
                equipment.text=room.CoachHands ? "Grip a hand pose to begin." :
                    room.focusCare && room.focusCare.Browsing ? "Hands free" :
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
            Fit("Stats",$"{attempt.stepsCompleted} / {attempt.stepsRequired} actions     {attempt.mistakes} {(attempt.mistakes==1?"error":"errors")}     {attempt.seconds:0.0} s",
                313,274,644,54,30,Dim);
            string note=attempt.nextPractice;
            if (attempt.precision>=0)
            {
                string stars=attempt.completed ? $"   ·   {attempt.skillStars}/3 stars" : "";
                string best=attempt.skillBest>=0 ? $"   ·   Best {attempt.skillBest}%" : "";
                // Keep the suggested correction on screen even with a skill score.
                string correction=!mastered && !string.IsNullOrEmpty(note) ? "\n"+note : "";
                note=(attempt.completed?"Precision ":"Partial precision ")+attempt.precision+"%"+stars+
                    "   ·   Best streak "+attempt.cleanStreak+best+correction;
            }
            int next=room.NextPractice;
            if (mastered)
            {
                string route=next>=0 ? "Up next   /   "+ScenarioCatalog.All[next].title :
                    "All five scenarios mastered. Certification is ready in the hub.";
                note=attempt.precision>=0 ? note+"\n"+route : route;
            }
            Fit("Practice",string.IsNullOrEmpty(note)?"Complete each step without an error.":note,
                40,333,920,105,30,Paper);
            Fit("Milestones",session.Earned,40,441,920,68,30,Mint,true);
            if(room.CanRehearse && next<0)
            {
                Button("Practice this action",40,539,360,94,room.BeginRehearsal,true);
                Button("New full case",416,539,260,94,()=>session.StartTraining(room.scenarioId));
                Button("Return to hub",692,539,268,94,session.BackToHub);
                return;
            }
            Button("Retry training",40,539,next>=0?288:453,94,()=>session.StartTraining(room.scenarioId),!mastered);
            Button("Return to hub",next>=0?342:507,539,next>=0?288:453,94,session.BackToHub,mastered && next<0);
            if (next>=0) Button("Next scenario",644,539,316,94,room.ContinuePractice,true);
        }
    }
}
