using System;
using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeSession
    {
        internal AudioSource Cross()
        {
            TravelSound();
            return passage;
        }
        internal void EndSession() => OnDestroy();
    }
    public partial class PracticeAudio
    {
        static void NavigationChecks()
        {
            var master=AudioClip.Create("timing metadata",ScoreRegion.End,2,ScoreRegion.Rate,false);
            foreach(bool dashboard in new[] {false,true})
            {
                foreach(int fps in new[] {12,24,30,50,60,72,80,90,120,144,165})
                {
                    AudioSettings.dspTime=60.123;
                    var deck1=new GameObject("A").AddComponent<AudioSource>();
                    var deck2=new GameObject("B").AddComponent<AudioSource>();
                    var pair=new[] {deck1,deck2};
                    int first=dashboard ? ScoreRegion.Cut : 0;
                    int frames=dashboard ? ScoreRegion.End-ScoreRegion.Cut : ScoreRegion.Cut;
                    var transport=new ScorePlayer(master,first,frames,deck1,deck2,dashboard);
                    double edge=AudioSettings.dspTime+(dashboard?1.0:.22);
                    int turns=0;
                    for(int f=0;f<fps*415;f++)
                    {
                        transport.Tick(1f/fps,1,false);
                        if (deck1.starts+deck2.starts>turns)
                        {
                            var scheduled=pair[turns%2];
                            Check(Math.Abs(scheduled.scheduled-edge)<1e-7,"schedule continuity");
                            Check(scheduled.scheduled-AudioSettings.dspTime>.15 &&
                                scheduled.scheduled-AudioSettings.dspTime<=1.101,"lead time");
                            Check(scheduled.timeSamples==first &&
                                Math.Abs((scheduled.scheduledEnd-scheduled.scheduled)*ScoreRegion.Rate-frames)<1e-5,
                                "only the approved region");
                            ++turns;
                            edge=scheduled.scheduledEnd;
                        }
                        AudioSettings.dspTime+=1d/fps;
                    }
                    Check(turns==(dashboard?18:6),"no missed boundaries at "+fps);
                    transport.Tick(.01f,0f,false);
                    Check(deck1.volume==0 && deck2.volume==0,"immediate silence on mute");
                    AudioSettings.dspTime=3;
                    transport.Tick(.02f,1,false);
                    Check(deck1.scheduled>3 && deck1.scheduled<=4 && !deck2.isPlaying,"clock reset");
                    AudioSettings.dspTime+=300;
                    transport.Tick(.01f,1,false);
                    Check(deck1.scheduled>303 && !deck2.isPlaying,"late clock reset");
                    for(int i=0;i<24;i++) transport.Tick(.01f,1,false);
                    float trim=deck1.volume;
                    Check(trim>0 && transport.Audible,"master active");
                    transport.Tick(.01f,1,true);
                    Check(deck1.volume<trim && deck1.volume>0,"transition fades");
                    for(int i=0;i<10;i++) transport.Tick(.01f,1,true);
                    Check(!transport.Audible && !deck1.isPlaying && !deck2.isPlaying && deck1.volume==0 && deck2.volume==0,"no music out");
                }
            }

            for(int id=-1;id<5;id++)
            foreach(bool dashboard in new[] {false,true})
            {
                var sound=Build(id,true,dashboard);
                Resources.store.Add("PulseAudio/Music/pulse",master);
                Resources.store.Add("PulseAudio/Stingers/results",AudioClip.Create("entry",48,1,48,false));
                sound.Open();
                var buttons=sound.buttons;
                Check((sound.album!=null)==(id==-1),"no gameplay music");
                Check(buttons.shots==(id==-1 && dashboard ? 1 : 0),"review only, single stinger");
                int prior=buttons.shots;
                sound.SelectSound();sound.DigitSound();sound.SelectSound();
                sound.LateUpdate();
                Check(buttons.shots==prior+1 && buttons.last.name.EndsWith("phone_key"),"one accepted digit");
                sound.BackSound(); sound.SelectSound(); sound.LateUpdate();
                Check(buttons.shots==prior+2 && buttons.last.name.EndsWith("back"),"cancel wins");
                sound.SelectSound(); sound.LateUpdate(); sound.LateUpdate();
                Check(buttons.shots==prior+3 && buttons.last.name.EndsWith("select"),"single press");
                sound.SelectSound();
                var session=sound.session;
                var pass=session.Cross();
                sound.LateUpdate();
                Check(pass.isPlaying && pass.clip.name.EndsWith("transition") &&
                    buttons.shots==prior+3 && pass.outputAudioMixerGroup.name=="Controls","one transition");
                sound.OnDestroy();
                Check(!session.uiSounds && !pass.clip.dead,"persists beyond the room");
                session.EndSession();
                Check(pass.clip.dead && !master.dead,"own buffer only");
            }
            var broken=Build(-1);
            Resources.store.Add("PulseAudio/Music/pulse",AudioClip.Create("invalid",100000,2,48000,false));
            broken.Open();
            Check(broken.album==null,"reject incomplete master");
            broken.OnDestroy();
        }
    }
}
