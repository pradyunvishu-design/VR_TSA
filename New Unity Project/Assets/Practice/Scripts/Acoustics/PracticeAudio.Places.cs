using UnityEngine;
using UnityEngine.SceneManagement;

namespace First180.Practice
{
    public partial class PracticeAudio
    {
        // At most six local textures and eight effects. Footfalls can never
        // steal a treatment sound. Patient, onset, voice and UI have their own paths.
        const int Slots=8;
        sealed class Slot
        {
            internal PointSound point;
            internal float left, trim;
            internal int rank;
        }

        sealed class Spot
        {
            internal SoundSpot mark;
            internal PointSound point;
            internal float wait, envelope;
            internal bool playing;
        }

        readonly Slot[] effects=new Slot[Slots];
        Spot[] spots;
        System.Random texture;
        Transform field;
        float footRest;
        bool looked;

        void InstallSources()
        {
            field=new GameObject("Venue sound").transform;
            field.SetParent(transform,false);
            for (int i=0;i<effects.Length;i++)
            {
                var source=WorldSource("Touch "+(i+1));
                effects[i]=new Slot { point=bus.Point(source,SoundGroup.World) };
            }
        }

        AudioSource WorldSource(string name)
        {
            var source=new GameObject(name).AddComponent<AudioSource>();
            source.transform.SetParent(field,false);
            source.playOnAwake=false;
            source.dopplerLevel=0;
            source.spatialBlend=1f;
            source.rolloffMode=AudioRolloffMode.Linear;
            source.volume=0f;
            return source;
        }

        bool HasPlace()
        {
            if (room.scenarioId<0)
                return !session.dashboard && SceneManager.GetSceneByName("FIRST180_Lobby").isLoaded;
            foreach (var root in room.gameObject.scene.GetRootGameObjects())
            {
                if (root.name!="Location art") continue;
                var finish=root.transform.Find("Venue finishes");
                return finish && finish.gameObject.activeInHierarchy;
            }
            return false;
        }

        void InstallSpots()
        {
            looked=true;
            if (!HasPlace()) return;
            texture=new System.Random(unchecked(2711+(room.Visit?.seed ?? 180)));
            var map=SoundSpots.For(room.scenarioId);
            spots=new Spot[map.Length];
            for (int i=0;i<map.Length;i++)
            {
                var mark=map[i];
                var s=WorldSource(mark.source);
                s.transform.position=mark.position;
                s.minDistance=Mathf.Min(1.2f,.35f*mark.radius);
                s.maxDistance=mark.radius;
                s.loop=mark.loop;
                var spot=new Spot { point=bus.Point(s,SoundGroup.World), mark=mark };
                if (mark.loop)
                {
                    s.clip=shelf.Take(mark.clip);
                    // Adjacent motors cannot start in phase.
                    if (s.clip && s.clip.loadState==AudioDataLoadState.Loaded)
                        s.timeSamples=texture.Next(0,s.clip.samples);
                }
                else spot.wait=Delay(mark);
                spots[i]=spot;
            }
        }

        float Delay(SoundSpot mark) =>
            Mathf.Lerp(mark.minDelay,mark.maxDelay,(float)texture.NextDouble());

        void UpdateSpots(float dt)
        {
            if (!looked && !session.loading && bus.Ready) InstallSpots();
            if (spots==null) return;
            foreach(var spot in spots)
            {
                var point=spot.point;
                var s=point.source;
                if (!s) continue;
                if (!bus.Ready) { point.Mix(dt,0f); continue; }
                var mark=spot.mark;
                bool inside=(mark.position-bus.Listener.position).sqrMagnitude<mark.radius*mark.radius &&
                    !(room.EmergencyActive && mark.stopAtIncident) && room.result==null &&
                    bus.Gain(SoundGroup.World)>0;
                spot.envelope=Mathf.MoveTowards(spot.envelope,inside ? 1f : 0f,dt*(inside ? 2.8f : 6f));
                if (!mark.loop && inside && (spot.wait-=dt)<=0)
                {
                    spot.wait=Delay(mark);
                    s.clip=shelf.Take(mark.clip);
                    if (s.clip) s.Play();
                }
                if (mark.loop && inside && !spot.playing && s.clip)
                {
                    spot.playing=true;
                    s.Play();
                }
                point.Mix(dt,spot.envelope*mark.volume*bus.Bed);
                if (!inside && spot.envelope==0 && (spot.playing || s.isPlaying))
                {
                    s.Stop();
                    spot.playing=false;
                }
            }
        }

        void AtPoint(string key,Vector3 position)
        {
            if (!bus.Ready || !room || room.Suspended || !CueDirectory.Find(key,out var spec) ||
                spec.loop || (spec.group!=SoundGroup.World && spec.group!=SoundGroup.Action &&
                             spec.group!=SoundGroup.Patient) || bus.Gain(spec.group)<=0f) return;
            bool foot=key=="footstep";
            if (foot && footRest>0f) return;
            float radius=foot ? 8f : spec.group==SoundGroup.World ? 12f : 9f;
            if ((position-bus.Listener.position).sqrMagnitude>=radius*radius) return;
            int rank=foot ? 1 : spec.group==SoundGroup.World ? 2 : spec.group==SoundGroup.Action ? 3 : 4;
            Slot picked=null;
            foreach (var slot in effects)
            {
                if (slot.left>0f && slot.rank>rank) continue;
                if (slot.left<=0f) { picked=slot; break; }
                if (picked==null || slot.rank<picked.rank ||
                    (slot.rank==picked.rank && slot.left<picked.left)) picked=slot;
            }
            if (picked==null) return;
            var clip=shelf.Take(key);
            if (!clip) return;
            if (foot) footRest=.108f;
            var p=picked.point;
            var s=p.source;
            s.Stop();
            s.transform.position=position;
            s.minDistance=foot ? 1.1f : 1.65f;
            s.maxDistance=radius;
            s.clip=clip;
            p.Bind(spec.group);
            picked.left=clip.length;
            picked.rank=rank;
            picked.trim=rank switch { 1=>.085f,2=>.26f,3=>.43f,_=>.49f };
            p.Mix(0f,picked.trim*(rank<=2 ? bus.Bed : 1f));
            s.Play();
        }

        void UpdateTouches(float dt)
        {
            if (bus.Ready) footRest-=dt;
            foreach (var slot in effects)
            {
                if (slot.left<=0f) continue;
                var p=slot.point;
                if (bus.Ready) slot.left-=dt;
                if ((room.result!=null && slot.rank<=2) || slot.left<=0f || !p.source)
                {
                    if (p.source) p.source.Stop();
                    slot.left=0f;
                    continue;
                }
                p.Mix(dt,slot.trim*(slot.rank<=2 ? bus.Bed : 1f));
            }
        }
    }
}
