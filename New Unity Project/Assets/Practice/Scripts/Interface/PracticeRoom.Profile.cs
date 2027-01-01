using System;
using UnityEngine;
using UnityEngine.UI;

namespace First180.Practice
{
    public partial class PracticeRoom
    {
        internal enum Shelf { Cases, People, Visits, Studio, Import }
        internal Shelf shelf;
        internal int selection;
        internal bool examHistory;
        internal int panelRevision;
        string aliasDraft="";
        bool EditingName=>shelf==Shelf.People && DesktopRecordOpen && GUIUtility.keyboardControl!=0;
        Texture2D preview;
        internal int previewStyle=-1;
        float previewTime;
        static readonly Color[] Tint={
            new Color32(255,187,135,255),new Color32(134,173,255,255),new Color32(255,234,115,255),
            new Color32(223,169,255,255),new Color32(141,236,255,255)
        };
        internal static Color PaintFor(int id)=>(uint)id<5?Tint[id]:Color.white;
        internal string ShelfTitle=>shelf switch {
            Shelf.People=>"Player profiles", Shelf.Visits=>"Field record", Shelf.Studio=>"ROOK studio",
            Shelf.Import=>"Previous device progress", _=>"Your training record"
        };
        internal void OpenShelf(Shelf next)
        {
            shelf=next;panelRevision++;
            selection=next==Shelf.People?session.Slot:0;
            aliasDraft=session.PlayerName;
            previewStyle=session.Player.finish;
            previewTime=Time.unscaledTime;
            examHistory=false;
        }
        internal void Cycle(int direction)
        {
            int count=shelf==Shelf.People?session.ProfileCount:5;
            int first=shelf==Shelf.People?1:0;
            selection=(selection-first+direction+count)%count+first;
            panelRevision++;
        }
        internal void PickPlayer(int slot)
        {
            session.SwitchProfile(slot);
            if(Stations) Stations.Refresh();
            OpenShelf(Shelf.Cases);
        }
        internal string ProfileLabel=>session.PlayerName+"    /    "+session.RankLine;
        internal string History=>session.Player.Recent(selection,examHistory);
        internal string StoryLabel=>PracticeSession.StoryNames[selection];
        internal bool StoryReady=>session.Player.Unlocked(selection);
        internal bool ReadyChallenge=>StoryReady && ResponderProgress.Count(session.Player.mastered)>=3;
        internal string StoryNote=>!StoryReady?"Complete this rescue to unlock its second shift.":
            !ReadyChallenge?"Master three rooms to unlock signal challenges.":
            (session.Player.observed & (1<<selection))!=0?"Signal spotted and rescue completed.":"Spot the changing sign before the emergency.";
        internal string FinishName=>previewStyle<0?"Original":PracticeSession.Finishes[previewStyle];
        internal string FinishNote=>session.Player.Owns(previewStyle)?"Available to equip":"Master "+ScenarioCatalog.All[previewStyle].title+" to unlock.";
        internal void SwapFinish(int direction)
        {
            previewStyle=(previewStyle+1+direction+6)%6-1;
            previewTime=Time.unscaledTime;panelRevision++;
        }
        internal string PrimaryVisit=>StoryReady?"Play "+StoryLabel:"Start training";
        internal void PlayVisit()
        {
            if(StoryReady) session.StartVariant(selection,false);
            else session.StartTraining(selection);
        }
        internal void RenameNext()
        {
            int index=Array.IndexOf(PracticeSession.Aliases,session.PlayerName);
            session.RenamePlayer(PracticeSession.Aliases[(index+1)%PracticeSession.MaxProfiles]);
            aliasDraft=session.PlayerName;panelRevision++;
        }
        internal bool EligibleImport=>!session.Guest && session.Player.XP==0 && session.Player.history.Count==0 && session.LegacyAvailable;
        internal void RestorePrevious()
        {
            if(session.ImportPrevious())OpenShelf(Shelf.Cases);
        }

        // Keep the heart artwork and alpha. A narrow collar below the portrait
        // carries the finish, so dark finishes cannot hide the face.
        internal void FitRook()
        {
            if (!instructor || session.Player.finish<0 || session.Presenting || session.testMode || Assessment)return;
            var display=transform.Find("ROOK instructor display/Heart robot") ??
                transform.Find("ROOK instructor display/Guidance/Heart robot");
            var portrait=display?display.GetComponent<RawImage>():null;
            if(!portrait || portrait.name!="Heart robot")return;
            var tint=PaintFor(session.Player.finish);
            portrait.color=Color.Lerp(Color.white,tint,.55f);
            var trim=new GameObject("Earned finish",typeof(RectTransform),typeof(Image)).GetComponent<Image>();
            trim.rectTransform.SetParent(portrait.rectTransform,false);
            trim.rectTransform.anchorMin=new Vector2(.22f,.04f);
            trim.rectTransform.anchorMax=new Vector2(.78f,.085f);
            trim.rectTransform.offsetMin=trim.rectTransform.offsetMax=Vector2.zero;
            trim.color=tint;trim.raycastTarget=false;
        }
        internal Texture2D PreviewArt=>preview?preview:preview=Resources.Load<Texture2D>("RookAnimation");
        internal Rect PreviewUV
        {
            get
            {
                float age=Time.unscaledTime-previewTime;
                int column=session.reducedMotion || age>=1?0:Mathf.Clamp((int)(age*8),0,7);
                int row=column==0?0:session.Player.passed?2:1;
                return new Rect(column*.125f+.0005f,(3-row)*.25f+.001f,.124f,.248f);
            }
        }
        internal void ShowCelebration()
        {
            if (!session.CelebrateReturn || session.dashboard || session.loading || scenarioId>=0 || !Stations)return;
            session.CelebrateReturn=false;
            galleryMenu=true;
            OpenShelf(Shelf.Studio);
            if(!desktopPlayer)desktopPlayer=FindAnyObjectByType<PracticePlayer>();
            if(desktopPlayer)desktopPlayer.ReleaseView();
        }

        void DrawShelf(float y)
        {
            Sheet(315,y,970,584);
            Round(new Rect(327,y+12,304,560),night,5);
            Label(351,y+36,256,48,session.PlayerName,titleStyle);
            Label(351,y+86,260,36,session.RankLine,panelCaption);
            for(int i=0;i<10;i++)Round(new Rect(351+25*i,y+135,20,6),session.Player.XP>(i*100)?accent:PulseSurface.Line,3);
            for(int i=1;i<=3;i++)
            {
                string tab=i==1?"Players":i==2?"Stories & records":"ROOK studio";
                if(Button(349,y+175+(i-1)*66,258,55,tab,true,(int)shelf==i?Face.Action:Face.Centre))
                {OpenShelf((Shelf)i);return;}
            }
            Label(351,y+399,245,70,session.Guest?"Guest progress ends when you leave.":"Saved on this device",smallStyle);
            if(Button(349,y+493,258,55,"Back to training")){OpenShelf(Shelf.Cases);return;}
            Label(661,y+37,580,54,ShelfTitle,titleStyle);
            Fill(new Rect(661,y+100,580,1),PulseSurface.Line);
            if(shelf==Shelf.Import)
            {
                Label(661,y+126,580,48,session.PreviousScores(),valueStyle);
                Label(661,y+200,560,160,"Copy the old scores, notes, preferences and skill records to "+session.PlayerName+"? This can be done once. The original data will be kept.",textStyle);
                if(Button(661,y+400,280,55,"Cancel")) OpenShelf(Shelf.People);
                if(Button(962,y+400,280,55,"Import record",true,Face.Action)) RestorePrevious();
                return;
            }
            bool people=shelf==Shelf.People,studio=shelf==Shelf.Studio;
            string name=people?session.SlotTitle(selection):studio?FinishName:ScenarioCatalog.All[selection].title;
            if(Button(661,y+130,80,52,"<",true,Face.Centre)){if(studio)SwapFinish(-1);else Cycle(-1);}
            Label(750,y+128,402,54,name,hintStyle);
            if(Button(1162,y+130,80,52,">",true,Face.Centre)){if(studio)SwapFinish(1);else Cycle(1);}
            if(people)
            {
                if(Button(661,y+208,581,55,"Continue as "+session.SlotTitle(selection),true,Face.Action)){PickPlayer(selection);return;}
                if(Button(661,y+276,280,55,"New player",session.ProfileCount<PracticeSession.MaxProfiles)){PickPlayer(session.ProfileCount+1);return;}
                if(Button(962,y+276,280,55,"Play as guest")){PickPlayer(0);return;}
                if(!session.Guest)
                {
                    Label(661,y+356,540,35,"Rename active player   /   "+session.PlayerName,smallStyle);
                    aliasDraft=GUI.TextField(new Rect(661,y+397,358,49),aliasDraft,14,buttonStyle);
                    if(Button(1030,y+397,212,49,"Save name")){session.RenamePlayer(aliasDraft);aliasDraft=session.PlayerName;}
                }
                if(EligibleImport && Button(661,y+488,581,54,"Review previous device progress"))OpenShelf(Shelf.Import);
            }
            else if(studio)
            {
                var prior=GUI.color;
                GUI.color=Color.Lerp(Color.white,PaintFor(previewStyle),.55f);
                GUI.DrawTextureWithTexCoords(new Rect(842,y+189,216,216),PreviewArt,PreviewUV);
                GUI.color=prior;
                Round(new Rect(893,y+408,114,6),PaintFor(previewStyle),3);
                Label(661,y+423,581,42,session.Player.passed?"Victory animation unlocked    /    "+FinishNote:FinishNote,hintStyle);
                if(Button(661,y+482,581,55,session.Player.finish==previewStyle?"Equipped":"Equip "+FinishName,
                    session.Player.Owns(previewStyle)&&session.Player.finish!=previewStyle,Face.Action))session.Wear(previewStyle);
            }
            else
            {
                Label(661,y+208,340,44,examHistory?"Certification   /   latest first":"Training   /   latest first",panelCaption);
                if(Button(1011,y+208,231,43,examHistory?"View training":"View certification"))examHistory=!examHistory;
                Label(661,y+255,580,68,History,textStyle);
                Label(661,y+332,580,45,StoryLabel,titleStyle);
                Label(661,y+379,580,62,StoryNote,smallStyle);
                if(Button(661,y+474,280,60,PrimaryVisit,true,Face.Action))PlayVisit();
                if(Button(962,y+474,280,60,"Signal challenge",ReadyChallenge))session.StartVariant(selection,true);
            }
        }
    }
}
