using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;
#if UNITY_EDITOR
using System.IO;
using System.Threading.Tasks;
#endif

namespace First180.Practice
{
    internal sealed class DialogueShelf : IDisposable
    {
        internal sealed class Recording
        {
            internal AudioClip clip;
            internal float[] levels;
            internal bool owned;
        }

        const int Limit=12;
        readonly Queue<string> queue=new Queue<string>();
        readonly Dictionary<string,Recording> stock=new Dictionary<string,Recording>(StringComparer.Ordinal);
        readonly HashSet<string> absent=new HashSet<string>(StringComparer.Ordinal);
        string sought;
#if UNITY_EDITOR
        readonly string root=Path.GetFullPath(Path.Combine(Application.dataPath,"..","..","tmp","PulsePreviewSpeech"));
        Task<EditorTake> loading;
#endif

        internal bool Waiting=>sought!=null;
        internal int Count=>stock.Count;

        internal Recording Find(string actor,string cue)
        {
            Cancel();
            if (!VoiceEnvelope.Label(actor) || !VoiceEnvelope.Label(cue)) return null;
            string id=actor+"/"+cue;
            if (absent.Contains(id)) return null;
            if (stock.TryGetValue(id,out var known)) return known;
            var art=Resources.Load<AudioClip>("PulseAudio/Dialogue/"+id);
            if (art)
            {
                // An unusable team take falls back to text. Do not disguise a
                // delivery problem by playing an older local rehearsal instead.
                if (art.channels==1 && VoiceEnvelope.Length(art.samples,art.frequency) &&
                    art.loadType==AudioClipLoadType.DecompressOnLoad && art.loadState==AudioDataLoadState.Loaded)
                {
                    var raw=new float[art.samples];
                    var levels=art.GetData(raw,0) ? VoiceEnvelope.Measure(raw,art.frequency) : null;
                    if (levels!=null) return Save(id,art,levels,false);
                }
                absent.Add(id);
                return null;
            }
#if UNITY_EDITOR
            string path=root;
            sought=id;
            loading=Task.Run(()=>EditorTake.Read(path,actor,cue));
#else
            absent.Add(id);
#endif
            return null;
        }

        internal Recording Poll()
        {
#if UNITY_EDITOR
            if (loading==null || !loading.IsCompleted) return null;
            var data=loading.Status==TaskStatus.RanToCompletion ? loading.Result : null;
            if (loading.IsFaulted) _=loading.Exception;
            string id=sought;
            Cancel();
            if (data!=null)
            {
                var clip=AudioClip.Create("Rehearsal · "+id,data.samples.Length,1,data.rate,false);
                if (clip && clip.SetData(data.samples,0)) return Save(id,clip,data.levels,true);
                if (clip) Object.Destroy(clip);
            }
            absent.Add(id);
#endif
            return null;
        }

        Recording Save(string id,AudioClip clip,float[] levels,bool owned)
        {
            if (queue.Count>=Limit)
            {
                string first=queue.Dequeue();
                var take=stock[first];
                if (take.owned && take.clip) Object.Destroy(take.clip);
                stock.Remove(first);
            }
            queue.Enqueue(id);
            var item=new Recording {clip=clip,levels=levels,owned=owned};
            stock.Add(id,item);
            return item;
        }

        internal void Cancel()
        {
            sought=null;
#if UNITY_EDITOR
            loading=null;
#endif
        }

        public void Dispose()
        {
            Cancel();
            foreach(var item in stock.Values)
                if (item.owned && item.clip) Object.Destroy(item.clip);
            stock.Clear();
            queue.Clear();
            absent.Clear();
        }
    }
}
