using System;
using System.Collections.Generic;
using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeSession
    {
        const string DirectoryKey="PULSE.Responders.1.";
        const string LedgerKey="Ledger";
        internal const int MaxProfiles=12;
        internal static readonly string[] StoryNames={"Morning Rush","Lunch Rush","Shift Change","Handover","Whiteout"};
        internal static readonly string[] Finishes={"Copper","Cobalt","Citrus","Orchid","Glacier"};
        internal static readonly string[] Aliases={"Rowan","Kai","Sage","Alex","Brook","Ash","River","Sky","Morgan","Jules","Sam","Wren"};
        internal int Slot {get;private set;}
        internal int ProfileCount {get;private set;}
        internal bool Guest => Slot==0;
        internal ResponderProgress Player {get;private set;}=new ResponderProgress();
        internal string PlayerName => Guest?"Guest":Player.nickname;
        internal string RankLine => Player.Rank+"   /   "+Player.XP+" XP";
        readonly string[] slotTitles=new string[MaxProfiles+1];
        bool? legacy;
        internal bool LegacyAvailable => (legacy ??= !PlayerPrefs.HasKey(DirectoryKey+"Imported") && HasLegacyRecord()) &&
            PlayerPrefs.GetInt(DirectoryKey+"Importing",Slot)==Slot;
        internal string Earned {get;private set;}="";
        internal bool CelebrateReturn;
        int story=-1;
        bool challenge;
        string runId;
        internal bool StoryActive(int id)=>!testMode && !Presenting && !certification && id>=0 && story==id;
        internal bool ChallengeActive(int id)=>StoryActive(id) && challenge;
        internal bool Learned(int id)=>!testMode && (uint)id<5 && (Player.learned & (1<<id))!=0;
        internal void Learn(int id)
        {
            if (testMode || Presenting || certification || (uint)id>=5 || Learned(id)) return;
            Player.learned|=1<<id;
            SaveLedger();
        }
        static string Prefix(int slot)=>DirectoryKey+slot+".";
        string Key(string name)=>Prefix(Slot)+name;
        internal int ReadStat(string name,int fallback)=>Guest||testMode?fallback:PlayerPrefs.GetInt(Key(name),fallback);
        internal void WriteStat(string name,int value)
        {
            if (Guest || testMode || Presenting) return;
            PlayerPrefs.SetInt(Key(name),value);
            PlayerPrefs.Save();
        }
        void SaveLedger()
        {
            if (Guest || testMode || Presenting) return;
            PlayerPrefs.SetString(Key(LedgerKey),JsonUtility.ToJson(Player));
            PlayerPrefs.Save();
        }
        static ResponderProgress ReadPlayer(int id)
        {
            if (id==0) return new ResponderProgress{nickname="Guest"};
            string json=PlayerPrefs.GetString(Prefix(id)+LedgerKey,"");
            var state=string.IsNullOrEmpty(json)?new ResponderProgress():JsonUtility.FromJson<ResponderProgress>(json);
            if(string.IsNullOrWhiteSpace(state.nickname)) state.nickname=Aliases[id-1];
            state.history??=new List<ResponderProgress.Attempt>();
            if(!state.Owns(state.finish)) state.finish=-1;
            return state;
        }
        internal void RenamePlayer(string name)
        {
            if (Guest || !CanSwitch || string.IsNullOrWhiteSpace(name)) return;
            name=name.Trim();
            foreach(char c in name) if(!char.IsLetterOrDigit(c) && c!=' ' && c!='-')return;
            slotTitles[Slot]=null;
            Player.nickname=name.Substring(0,Math.Min(14,name.Length));
            SaveLedger();
        }
        internal void Wear(int finish)
        {
            if (!CanSwitch || !Player.Owns(finish)) return;
            Player.finish=finish;
            SaveLedger();
        }
#if UNITY_EDITOR
        // Exercise the production ledger and its Unity serialization without
        // touching the active learner or any PlayerPrefs keys.
        public static void VerifyLedger(Action<bool,string> check)
        {
            var ledger=new ResponderProgress {nickname="Verification"};
            var result=new CaseResult {scenario=0,completed=true,patientStabilized=true,score=94,mistakes=1};
            check(ledger.Accept(result,"first",false,false,"Desktop") && ledger.XP==100,"Corrected rescue unlocks story");
            check(!ledger.Accept(result,"first",false,false,"Desktop"),"Reopening a result cannot award XP");
            result.score=100;
            result.mistakes=0;
            ledger.Accept(result,"exam",true,false,"VR");
            check(!ledger.Owns(0),"Assessment cannot grant training mastery");
            ledger.Accept(result,"retry",false,true,"VR");
            var restored=UnityEngine.JsonUtility.FromJson<ResponderProgress>(UnityEngine.JsonUtility.ToJson(ledger));
            check(restored.XP==200 && restored.Owns(0) && restored.history.Count==3,"Progress survives serialization");
            check(new ResponderProgress().XP==0,"Independent learner");
        }
#endif
        void LoadProfiles()
        {
            ProfileCount=Mathf.Clamp(PlayerPrefs.GetInt(DirectoryKey+"Count",1),1,MaxProfiles);
            int pending=PlayerPrefs.GetInt(DirectoryKey+"Importing",0);
            if(pending>0 && pending<=ProfileCount && !PlayerPrefs.HasKey(DirectoryKey+"Imported"))
                CopyPrevious(pending);
            LoadSlot(Mathf.Clamp(PlayerPrefs.GetInt(DirectoryKey+"Active",1),1,ProfileCount));
        }
        void LoadSlot(int id)
        {
            Slot=id;
            Player=ReadPlayer(id);
            LoadSettings();
            int mask=0;
            for(int i=0;i<5;i++)
            {
                best[i]=Mathf.Clamp(ReadStat(PrefPrefix+i,0),0,100);
                if(ReadStat(WingPrefPrefix+i,0)==1)mask|=1<<i;
            }
            wing.Restore(mask);
        }
        internal string SlotTitle(int id)=>id==0?"Guest":(slotTitles[id]??=id.ToString("00")+"   "+ReadPlayer(id).nickname);
        bool CanSwitch=>!testMode && !Presenting && !loading && !certification && !dashboard && pendingId<0;
        internal void SwitchProfile(int id)
        {
            if (!CanSwitch || id<0 || id>ProfileCount+1 || id>MaxProfiles)return;
            if(id>ProfileCount)ProfileCount=id;
            results.Clear();order=null;round=0;director=new EmergencyDirector();
            latestWingNote=-1;wingNoticeUntil=0;hasHubReturn=hubReturnLatched=false;
            hubReturnScenario=-1;exportStatus=Earned="";story=-1;challenge=CelebrateReturn=false;runId=null;
            LoadSlot(id);
            if(!Guest)
            {
                PlayerPrefs.SetInt(DirectoryKey+"Count",ProfileCount);
                PlayerPrefs.SetInt(DirectoryKey+"Active",id);
                SaveLedger();
            }
        }

        // Scope the old keys to a single new slot. The source is never deleted.
        static IEnumerable<string> LegacyKeys()
        {
            for(int i=0;i<5;i++)
            {
                yield return PrefPrefix+i;
                yield return WingPrefPrefix+i;
                foreach(string input in new[]{"Desktop","VR","VR assisted","Mixed"})
                foreach(string mode in new[]{".training",".exam"})
                    yield return "Pulse.Technique.v1."+i+"."+input+mode;
            }
            foreach(string source in new[]{"Keyboard","Mouse","Trigger","Motion"}) yield return "Pulse.Local.Rhythm.1."+source;
            for(int i=0;i<PracticeOptions.Count;i++)yield return SettingPrefix+(Choice)i;
            yield return SettingPrefix+"Mute";
        }
        static bool HasLegacyRecord()
        {
            foreach(string k in LegacyKeys()) if(PlayerPrefs.HasKey(k))return true;
            return false;
        }
        internal string PreviousScores()
        {
            string line="";
            for(int i=0;i<5;i++)line+=(i==0?"":"   /   ")+Mathf.Clamp(PlayerPrefs.GetInt(PrefPrefix+i),0,100)+"%";
            return line;
        }
        internal bool ImportPrevious()
        {
            if(!CanSwitch || Guest || !LegacyAvailable || Player.history.Count!=0 || Player.XP!=0)return false;
            // Pin the destination before the first write. Interrupted transfers
            // replay into the same slot on startup, never into the next player.
            PlayerPrefs.SetInt(DirectoryKey+"Importing",Slot);
            PlayerPrefs.Save();
            if(!CopyPrevious(Slot))return false;
            legacy=false;
            LoadSlot(Slot);
            return true;
        }
        static bool CopyPrevious(int destination)
        {
            string prefix=Prefix(destination);
            var imported=ReadPlayer(destination);
            foreach(string k in LegacyKeys())
            {
                if(!PlayerPrefs.HasKey(k))continue;
                int value=PlayerPrefs.GetInt(k);
                PlayerPrefs.SetInt(prefix+k,value);
                if(PlayerPrefs.GetInt(prefix+k)!=value)return false;
            }
            for(int i=0;i<5;i++) if(PlayerPrefs.GetInt(PrefPrefix+i)==100)
            {
                imported.rescued|=1<<i;imported.mastered|=1<<i;
            }
            PlayerPrefs.SetString(prefix+LedgerKey,JsonUtility.ToJson(imported));
            PlayerPrefs.SetInt(DirectoryKey+"Imported",destination);
            PlayerPrefs.DeleteKey(DirectoryKey+"Importing");
            PlayerPrefs.Save();
            return true;
        }
        internal void StartVariant(int id,bool harder)
        {
            if (!CanSwitch || !Player.Unlocked(id) || harder && ResponderProgress.Count(Player.mastered)<3)return;
            BeginTraining(id,harder?2:1);
        }
        internal void SettleProgress(CaseResult r,bool found)
        {
            if(testMode || Presenting)return;
            int before=Player.XP;
            bool first=!Player.Unlocked(r.scenario);
            string input=string.IsNullOrEmpty(r.controlMethod)?(VRInteractionManager.Active?"VR":"Desktop"):r.controlMethod;
            if (!Player.Accept(r,runId,certification,found,input))return;
            int gain=Player.XP-before;
            if (!certification)
            {
                string reward=first?StoryNames[r.scenario]:Finishes[r.scenario]+" finish";
                if(gain==200) reward+=" + "+Finishes[r.scenario];
                Earned=gain>0?"+"+gain+" XP   /   "+reward:RankLine;
                if(ChallengeActive(r.scenario))Earned+=found?"   ·   Signal spotted":"   ·   Signal missed";
            }
            else if(results.Count==5 && ReviewTotals.Read(results,true).practicePass)
            {
                CelebrateReturn=true;
                Player.passed=true;
            }
            SaveLedger();
        }
    }
}
