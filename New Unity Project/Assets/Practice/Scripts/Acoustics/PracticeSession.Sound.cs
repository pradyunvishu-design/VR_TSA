using UnityEngine;

namespace First180.Practice
{
    public partial class PracticeSession
    {
        internal PracticeAudio uiSounds;
        ClipShelf crossings;
        AudioSource passage;

        // A single session source lets the short scene change finish when
        // the previous room is unloaded. It is silent during steady play.
        void TravelSound()
        {
            if (!uiSounds) return;
            crossings??=new ClipShelf();
            if (!passage)
            {
                passage=gameObject.AddComponent<AudioSource>();
                passage.playOnAwake=false;
                passage.spatialBlend=0;
                passage.loop=false;
            }
            uiSounds.SendTravel(passage);
            var clip=crossings.Take("transition");
            if (!clip) return;
            passage.Stop();
            passage.clip=clip;
            passage.volume=.29f*options.Mix(Choice.Action);
            passage.Play();
        }

        void OnDestroy()
        {
            crossings?.Dispose();
        }
    }
}
