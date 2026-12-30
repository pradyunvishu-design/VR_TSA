using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeSession
    {
        const string SettingPrefix="Pulse.Local.Access.1.";
        internal readonly PracticeOptions options=new PracticeOptions();
        internal bool soloController, landingPreview;
        internal int readyHands, talkHands, wristHand;
        public bool oneHand => soloController || options.Enabled(Choice.Hands);
        public bool reducedMotion => options.Enabled(Choice.ReducedMotion);
        public bool vibration => options.Enabled(Choice.Vibration);
        public bool voiceInput => options.Enabled(Choice.Voice);
        public bool captions => options.Enabled(Choice.Captions);
        public bool muted { get; set; }
        internal float MasterGain => muted ? 0 : options.Mix(Choice.Master);
        internal bool CanHearIncident => MasterGain>0 && options.Mix(Choice.World)>0 && options.Mix(Choice.Patient)>0;
        internal bool CanHearDialogue => MasterGain>0 && options.Mix(Choice.Speech)>0;

        void LoadSettings()
        {
            for (int i=0;i<PracticeOptions.Count;++i)
            {
                Choice k=(Choice)i;
                options.Restore(k,PlayerPrefs.GetInt(SettingPrefix+k,-1));
            }
            muted=PlayerPrefs.GetInt(SettingPrefix+"Mute",0)==1;
        }

        void SaveSetting(string key,int value)
        {
            if (testMode) return;
            PlayerPrefs.SetInt(SettingPrefix+key,value);
            PlayerPrefs.Save();
        }

        internal void Adjust(Choice key,int direction)
        {
            if (Presenting) return;
            int before=options.Read(key);
            int value=options.Cycle(key,direction);
            if (value==before) return;
            SaveSetting(key.ToString(),value);
            if (key==Choice.Master && value>0 && muted) ToggleMute();
        }
        internal void ToggleMute()
        {
            if (Presenting) return;
            muted=!muted;
            SaveSetting("Mute",muted?1:0);
        }
    }
}
