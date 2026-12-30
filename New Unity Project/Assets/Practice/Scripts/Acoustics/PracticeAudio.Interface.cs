using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeAudio
    {
        // Select, cancel and keypad input can arrive through the keyboard,
        // a direct UI hit or either controller. Coalesce them once per gesture.
        string tap;
        int tapRank;
        bool galleryStarted;
        ScorePlayer album;

        internal void SelectSound() => QueueTouch("select",1);
        internal void BackSound() => QueueTouch("back",2);
        internal void DigitSound() => QueueTouch("phone_key",3);

        void QueueTouch(string key,int rank)
        {
            if (rank<tapRank) return;
            tap=key;
            tapRank=rank;
        }

        internal bool ScoreFading => album!=null && album.Audible;
        internal void SendTravel(AudioSource source)
        {
            tap=null;
            tapRank=0;
            bus.Send(source,SoundGroup.Controls);
        }

        void LateUpdate()
        {
            if (!session || !room) return;
            UpdateVoice(Mathf.Clamp(Time.unscaledDeltaTime,0f,.2f));
            if (tap!=null)
            {
                if (!session.loading) ButtonSound(tap,.24f);
                tap=null;
                tapRank=0;
            }
        }

        void UpdateScore(float dt)
        {
            // Session.dashboard flips while the final room is unloading. A
            // gameplay scene must never open or play any region of the score.
            if (room.scenarioId!=-1) return;
            if (!galleryStarted)
            {
                if (session.loading || !bus.Ready) return;
                galleryStarted=true;
                bool presentation=session.dashboard;
                if (presentation) ButtonSound("results",.31f);
                var record=shelf.Take("pulse");
                if (record && ScoreRegion.TryGet(room.scenarioId,presentation,record.channels,record.frequency,
                    record.samples,out int first,out int count))
                {
                    album=new ScorePlayer(record,first,count,FlatSource(SoundGroup.Music),
                        FlatSource(SoundGroup.Music),presentation);
                }
            }
            album?.Tick(dt,bus.Ready ? bus.Gain(SoundGroup.Music) : 0f,session.loading);
        }

        void LeaveAudio()
        {
            album?.Stop();
            if (session && session.uiSounds==this) session.uiSounds=null;
        }
    }

    // A scheduled double buffer plays either the gallery or the review region
    // without allocating copies of the two stereo excerpts. Import as PCM.
    internal sealed class ScorePlayer
    {
        readonly AudioSource[] decks;
        readonly int first;
        readonly double duration;
        readonly bool results;
        double next, previous;
        float envelope;
        int turn;
        bool armed;
        internal bool Audible=>armed && envelope>0f;

        internal ScorePlayer(AudioClip clip,int first,int frames,AudioSource a,AudioSource b,bool results)
        {
            decks=new[]{a,b};
            this.first=first;
            duration=frames/(double)ScoreRegion.Rate;
            this.results=results;
            a.clip=b.clip=clip;
        }

        internal void Tick(float dt,float trim,bool leaving)
        {
            if (leaving)
            {
                envelope=Mathf.MoveTowards(envelope,0f,dt*1.8f);
                foreach(var d in decks) d.volume=Mathf.Min(d.volume,envelope);
                if (envelope<=0) Stop();
                return;
            }
            double now=AudioSettings.dspTime;
            if (now<previous || (armed && now>next-.04)) Stop();
            previous=now;
            var clip=decks[0].clip;
            if (!clip || clip.loadState!=AudioDataLoadState.Loaded) return;
            if (!armed)
            {
                armed=true;
                next=now+(results ? 1.0 : .22);
            }
            envelope=Mathf.MoveTowards(envelope,trim*(results?.124f:.17f),dt*.47f);
            foreach (var d in decks) d.volume=trim>0 ? envelope : 0f;
            if (next-now>1.1) return;
            var deck=decks[turn];
            deck.timeSamples=first;
            deck.PlayScheduled(next);
            next+=duration;
            deck.SetScheduledEndTime(next);
            turn=1-turn;
        }

        internal void Stop()
        {
            if (!armed) return;
            foreach(var d in decks)
            {
                if (!d) continue;
                d.Stop();
                d.volume=0f;
            }
            envelope=0;
            armed=false;
            turn=0;
        }
    }
}
