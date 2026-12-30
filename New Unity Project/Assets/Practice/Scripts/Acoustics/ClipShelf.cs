using System;
using System.Collections.Generic;
using UnityEngine;
using Object=UnityEngine.Object;

namespace First180.Practice
{
    // Scene-local library. Missing takes are remembered and we only destroy
    // buffers we made. Never mutate, unload or stamp an imported team asset.
    internal sealed class ClipShelf : IDisposable
    {
        sealed class Takes
        {
            internal AudioClip[] clips;
            internal int count, next;
            internal bool rehearsal;
        }

        readonly Dictionary<string,Takes> stock = new Dictionary<string,Takes>(StringComparer.Ordinal);
        readonly List<AudioClip> owned = new List<AudioClip>();
        internal int Rehearsals => owned.Count;

        internal AudioClip Keep(AudioClip clip)
        {
            if (clip) owned.Add(clip);
            return clip;
        }

        internal AudioClip Take(string key, out bool temporary)
        {
            temporary=false;
            if (!CueDirectory.Find(key,out var cue)) return null;
            if (!stock.TryGetValue(key,out var item))
            {
                item=new Takes { clips=new AudioClip[cue.takes] };
                for (int i=0;i<cue.takes;i++)
                {
                    var c=Resources.Load<AudioClip>(cue.Resource(i));
                    if (!c || c.samples<=0 || c.loadState==AudioDataLoadState.Failed) continue;
                    if (c.channels!=(key=="pulse" || key.StartsWith("room_",StringComparison.Ordinal) ? 2 : 1))
                        continue;
                    item.clips[item.count++]=c;
                }
                if (item.count==0 && RehearsalFoley.Supports(cue))
                {
                    var samples=RehearsalFoley.Samples(cue);
                    var clip=Keep(AudioClip.Create("Rehearsal · "+key,samples.Length,1,RehearsalFoley.Rate,false));
                    if (clip && clip.SetData(samples,0))
                    {
                        item.clips[item.count++]=clip;
                        item.rehearsal=true;
                    }
                }
                stock.Add(key,item);
            }
            temporary=item.rehearsal;
            if (item.count==0) return null;
            var result=item.clips[item.next];
            item.next=(item.next+1)%item.count;
            return result;
        }

        internal AudioClip Take(string key) => Take(key,out _);

        public void Dispose()
        {
            foreach (var clip in owned) if (clip) Object.Destroy(clip);
            owned.Clear();
            stock.Clear();
        }
    }
}
