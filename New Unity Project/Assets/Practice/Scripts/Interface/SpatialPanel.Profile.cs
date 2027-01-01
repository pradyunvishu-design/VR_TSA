using UnityEngine;
using UnityEngine.UI;
using static First180.Practice.PulseSurface;
using Shelf = First180.Practice.PracticeRoom.Shelf;

namespace First180.Practice
{
    public partial class SpatialPanel
    {
        int shelfVersion;
        bool showingRepeat;
        RawImage previewIcon;
        Text exercisePrompt;
        Image exerciseBar;

        void BuildShelf()
        {
            Button("Players",40,188,285,72,()=>room.OpenShelf(Shelf.People),room.shelf==Shelf.People);
            Button("Stories & stats",344,188,315,72,()=>room.OpenShelf(Shelf.Visits),room.shelf==Shelf.Visits);
            Button("ROOK",678,188,282,72,()=>room.OpenShelf(Shelf.Studio),room.shelf==Shelf.Studio);
            Fit("Player",room.ProfileLabel,40,272,920,53,31,Mint,true);
            Button("Back to training",40,755,920,78,()=>room.OpenShelf(Shelf.Cases));
            if(room.shelf==Shelf.Import)
            {
                Fit("Old record",session.PreviousScores(),40,340,920,72,44,Paper,true);
                Fit("Copy", "Copy old scores, notes, preferences and skill bests to "+session.PlayerName+
                    "? You can import once. The original stays on this device.",40,421,920,172,32,Dim);
                Button("Import record",40,612,920,90,room.RestorePrevious,true);
                return;
            }
            bool people=room.shelf==Shelf.People,studio=room.shelf==Shelf.Studio;
            Button("<",40,332,128,78,()=>{if(studio)room.SwapFinish(-1);else room.Cycle(-1);});
            Button(">",832,332,128,78,()=>{if(studio)room.SwapFinish(1);else room.Cycle(1);});
            Fit("Selection",people?session.SlotTitle(room.selection):studio?room.FinishName:ScenarioCatalog.All[room.selection].title,
                175,332,650,78,37,Paper,true,TextAnchor.MiddleCenter);
            if(people)
            {
                Button("Continue as "+session.SlotTitle(room.selection),40,436,920,82,()=>room.PickPlayer(room.selection),true);
                Button("New player",40,532,451,82,()=>room.PickPlayer(session.ProfileCount+1),false,session.ProfileCount<PracticeSession.MaxProfiles);
                Button("Play as guest",510,532,450,82,()=>room.PickPlayer(0));
                if(!session.Guest) Button("Change my alias",40,628,451,82,room.RenameNext);
                else Fit("Temporary","Guest records end on exit.",40,628,900,80,30,Dim);
                if(room.EligibleImport)Button("Review old scores",510,628,450,82,()=>room.OpenShelf(Shelf.Import));
            }
            else if(studio)
            {
                previewIcon=card.Picture("Finish preview",64,435,239,239,room.PreviewArt);
                previewIcon.color=Color.Lerp(Color.white,PracticeRoom.PaintFor(room.previewStyle),.55f);
                previewIcon.uvRect=room.PreviewUV;
                card.Strip("Trim",118,679,131,8,PracticeRoom.PaintFor(room.previewStyle));
                Fit("How to earn",(session.Player.passed?"Victory animation unlocked\n":"")+room.FinishNote,347,432,610,142,35,Paper);
                bool equipped=session.Player.finish==room.previewStyle;
                Button(equipped?"Equipped":"Equip "+room.FinishName,347,598,610,90,()=>{
                    session.Wear(room.previewStyle);room.panelRevision++;
                },true,!equipped && session.Player.Owns(room.previewStyle));
            }
            else
            {
                Button(room.examHistory?"Show training":"Show certification",40,432,385,80,()=>{room.examHistory=!room.examHistory;room.panelRevision++;});
                Fit("Record",room.History,444,420,511,107,28,Paper);
                Fit("Story",room.StoryLabel+"   /   "+room.StoryNote,40,533,920,84,28,Dim);
                Button(room.PrimaryVisit,40,638,450,86,room.PlayVisit,true);
                Button("Signal challenge",510,638,450,86,()=>session.StartVariant(room.selection,true),false,room.ReadyChallenge);
            }
        }
        void BuildRepeat()
        {
            room.DrawMotion(card,180,190);
            exercisePrompt=Fit("Rehearse",room.RehearsalPrompt,65,355,870,135,32,Paper);
            card.Strip("Progress track",65,511,870,12,Line);
            exerciseBar=card.Strip("Progress",65,511,1,12,Mint);
            Button("Back to result",65,559,420,90,room.EndRehearsal);
            Button("Restart exercise",505,559,430,90,()=>{room.BeginRehearsal();Build();});
        }
    }
}
