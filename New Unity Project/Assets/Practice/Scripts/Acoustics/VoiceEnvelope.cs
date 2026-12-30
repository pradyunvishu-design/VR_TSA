using System;

namespace First180.Practice
{
    internal static class VoiceEnvelope
    {
        internal static bool Label(string value)
        {
            if (string.IsNullOrEmpty(value) || value.Length>64) return false;
            foreach (char c in value)
                if (!(c>='A' && c<='Z' || c>='a' && c<='z' || c>='0' && c<='9' || c=='_')) return false;
            return true;
        }

        internal static bool Length(int samples,int rate) =>
            rate>=16000 && rate<=48000 && samples>=rate/8 && samples<=rate*12;

        // 60 jaw targets per second from the actual audio. A 25 ms RMS window
        // smooths rapid peaks. Normalize per line, retaining real quiet pauses.
        internal static float[] Measure(float[] samples,int rate)
        {
            if (samples==null || !Length(samples.Length,rate)) return null;
            int n=1+(samples.Length*60+rate-1)/rate;
            int window=rate/80;
            var levels=new float[n];
            double loudest=0;
            for(int i=0;i<n;i++)
            {
                int middle=(int)((long)i*(samples.Length-1)/(n-1));
                int lo=Math.Max(0,middle-window), hi=Math.Min(samples.Length,middle+window);
                double sum=0;
                for(int j=lo;j<hi;j++)
                {
                    float v=samples[j];
                    if (!float.IsFinite(v)) return null;
                    sum+=(double)v*v;
                }
                double rms=Math.Sqrt(sum/(hi-lo));
                levels[i]=(float)rms;
                loudest=Math.Max(loudest,rms);
            }
            if (loudest<.003) return null;
            float floor=(float)Math.Max(.0015,loudest*.039);
            double scale=1d/(loudest*.78-floor);
            for(int i=0;i<n;i++)
                levels[i]=(float)Math.Sqrt(Math.Clamp((levels[i]-floor)*scale,0d,1d));
            return levels;
        }
    }
}
