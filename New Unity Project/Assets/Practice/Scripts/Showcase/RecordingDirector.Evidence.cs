using System;
using System.Collections;
using UnityEngine;

namespace First180.Practice
{
    internal sealed partial class RecordingDirector
    {
        readonly RecordingReview review=new RecordingReview();
        readonly RenderTexture[] stills=new RenderTexture[RecordingReview.Capacity];
        bool captureUnavailable;
        int generation;

        partial void ObserveEvidence()
        {
            if (run.Part.kind!=RecordingKind.Coach || !room || room.encounter==null) return;
            if (!run.Recorded)
            {
                int i=review.Sample(room.encounter.events,room.elapsed);
                if (i>=0 && !captureUnavailable && !Application.isBatchMode)
                    StartCoroutine(AfterRendering(i,generation));
                return;
            }
            if (!review.Started) review.Begin(run.Coaching,timeline.Head,run.Part.end);
            review.Advance(timeline.Head);
        }

        IEnumerator AfterRendering(int index,int version)
        {
            yield return new WaitForEndOfFrame();
            if (!started || leaving || version!=generation || !lens || !Flat(lens) ||
                !Application.isFocused || run.Part.kind!=RecordingKind.Coach || run.Recorded) yield break;
            // Copy the game framebuffer only. This never reads another app,
            // records a microphone, writes an image file or ships sample frames.
            int w=Screen.width,h=Screen.height;
            if (w<320 || h<180 || w>4096 || h>4096 || w*h>9000000) yield break;
            var previous=RenderTexture.active;
            RenderTexture source=null,copy=null;
            try
            {
                source=RenderTexture.GetTemporary(w,h,0,RenderTextureFormat.ARGB32);
                ScreenCapture.CaptureScreenshotIntoRenderTexture(source);
                float scale=Mathf.Min(1f,Mathf.Min(1088f/w,704f/h));
                copy=new RenderTexture(Mathf.RoundToInt(w*scale),Mathf.RoundToInt(h*scale),0,
                    RenderTextureFormat.ARGB32) { name="Rehearsal still "+(index+1),filterMode=FilterMode.Bilinear };
                if (!copy.Create()) throw new InvalidOperationException("No texture for the rehearsal.");
                Graphics.Blit(source,copy);
                stills[index]=copy;
                copy=null;
            }
            catch(Exception)
            {
                captureUnavailable=true;
                Debug.LogWarning("PULSE could not copy this Game view. Showing the verified event notes instead.");
            }
            finally
            {
                RenderTexture.active=previous;
                if (source) RenderTexture.ReleaseTemporary(source);
                if (copy) { copy.Release(); Destroy(copy); }
            }
        }

        partial void ClearEvidence()
        {
            ++generation;
            for (int i=0;i<stills.Length;i++)
            {
                if (!stills[i]) continue;
                stills[i].Release();
                Destroy(stills[i]);
                stills[i]=null;
            }
        }
        void OnDestroy()=>ClearEvidence();
    }
}
