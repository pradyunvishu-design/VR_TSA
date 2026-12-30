using UnityEngine;
using UnityEngine.Audio;

namespace First180.Practice
{
    // The sliders work even in a checkout without recordings or an imported mixer.
    // A sound team may also route these six stems through Resources/PulseAudio/PulseMix.
    internal sealed class RoomBus
    {
        readonly AudioMixerGroup[] sends = new AudioMixerGroup[6];
        readonly float[] levels = new float[6];
        readonly RaycastHit[] stops = new RaycastHit[9];
        internal Transform Listener { get; private set; }
        internal float Bed { get; private set; } = 1f;
        internal bool Held { get; private set; }
        internal bool Ready => Listener && !Held;
        int serial;

        internal RoomBus()
        {
            var mixer = Resources.Load<AudioMixer>("PulseAudio/PulseMix");
            if (mixer)
            {
                for (int i=0;i<sends.Length;i++)
                {
                    string name=((SoundGroup)i).ToString();
                    foreach (var match in mixer.FindMatchingGroups(name))
                        if (match.name==name) { sends[i]=match; break; }
                }
            }
        }

        internal void Read(PracticeSession session, bool held, bool urgent, bool talking, bool onset, float dt)
        {
            if (!Listener || !Listener.gameObject.activeInHierarchy)
            {
                var camera = Camera.main;
                Listener = camera ? camera.transform : null;
            }
            Held=held;
            AudioListener.volume = session.MasterGain * .8125f;
            for(int i=0;i<levels.Length;i++) levels[i]=session.options.Mix(CueDirectory.Slider((SoundGroup)i));
            float target=ClinicalSound.Underlay(urgent,talking,onset);
            Bed=Mathf.MoveTowards(Bed,target,dt*(target<Bed ? 10f : 1.7f));
        }

        internal float Gain(SoundGroup group) => levels[(int)group];

        internal void Send(AudioSource source,SoundGroup group)
        {
            source.outputAudioMixerGroup=sends[(int)group];
            source.priority=CueDirectory.Priority(group);
        }

        internal PointSound Point(AudioSource source,SoundGroup group,bool alert=false)
        {
            Send(source,group);
            if (alert) source.priority=12;
            return new PointSound(this,source,group,alert,(serial++%8)*.024f);
        }

        internal bool Wall(Transform origin)
        {
            if (!Listener || !origin) return false;
            Vector3 ray=origin.position-Listener.position;
            float distance=ray.magnitude;
            // Only room geometry between the ears and the source. Exclude end caps
            // for a headset shell, a handheld prop or the body carrying the sound.
            if (distance<=.75f) return false;
            Vector3 direction=ray/distance;
            int n=Physics.RaycastNonAlloc(Listener.position+direction*.17f,direction,stops,
                distance-.45f,Physics.DefaultRaycastLayers,QueryTriggerInteraction.Ignore);
            for (int i=0;i<n;i++)
            {
                Transform surface=stops[i].transform;
                if (!surface || origin.IsChildOf(surface) || Listener.IsChildOf(surface)) continue;
                var c=stops[i].collider;
                if (c && c.bounds.size.y>.52f) return true;
            }
            return false;
        }
    }

    // One component pair per emitter. Nothing is allocated in a listening frame.
    internal sealed class PointSound
    {
        internal readonly AudioSource source;
        readonly RoomBus bus;
        readonly AudioLowPassFilter filter;
        readonly bool alert;
        readonly float offset;
        SoundGroup group;
        float wall, target, probe;
        bool held, sampled;

        internal PointSound(RoomBus bus,AudioSource source,SoundGroup group,bool alert,float offset)
        {
            this.bus=bus;
            this.source=source;
            this.group=group;
            this.alert=alert;
            this.offset=offset;
            filter=source.gameObject.AddComponent<AudioLowPassFilter>();
            filter.lowpassResonanceQ=1f;
            filter.enabled=false;
        }

        internal void Bind(SoundGroup next)
        {
            if (group!=next) { group=next; bus.Send(source,next); }
            sampled=false;
            probe=0f;
            wall=target=0f;
            filter.enabled=false;
        }

        internal void Mix(float dt,float trim)
        {
            if (!source) return;
            if (held!=bus.Held)
            {
                held=bus.Held;
                if (held) source.Pause(); else source.UnPause();
            }
            if (held || !bus.Listener || trim<=0f || bus.Gain(group)<=0f)
            {
                source.volume=0f;
                return;
            }
            probe-=dt;
            if (probe<=0f)
            {
                target=bus.Wall(source.transform) ? 1f : 0f;
                probe=.19f+(sampled ? 0f : offset);
                if (!sampled) wall=target;
                sampled=true;
            }
            wall=Mathf.MoveTowards(wall,target,dt*8f);
            if (wall>.01f)
            {
                filter.cutoffFrequency=Mathf.Lerp(21000f,alert ? 4700f : 1750f,wall);
                filter.enabled=true;
            }
            else if (filter.enabled) filter.enabled=false;
            source.volume=trim*bus.Gain(group)*ClinicalSound.Obstruction(wall,group,alert);
        }
    }
}
