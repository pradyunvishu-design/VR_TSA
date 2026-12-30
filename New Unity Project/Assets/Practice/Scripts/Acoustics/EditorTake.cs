#if UNITY_EDITOR
using System;
using System.IO;

namespace First180.Practice
{
    // Optional rehearsal WAVs stay outside Assets. No network, microphone,
    // credentials, sound generation or file access from a built Player.
    internal sealed class EditorTake
    {
        const int MaxBytes=1200000;
        internal float[] samples,levels;
        internal int rate;

        internal static EditorTake Read(string directory,string actor,string cue)
        {
            if (!VoiceEnvelope.Label(actor) || !VoiceEnvelope.Label(cue)) return null;
            try
            {
                string path=Path.Combine(directory,actor,cue+".wav");
                using var file=new FileStream(path,FileMode.Open,FileAccess.Read,FileShare.Read);
                if (file.Length<44 || file.Length>MaxBytes) return null;
                using var input=new BinaryReader(file);
                return Parse(input.ReadBytes((int)file.Length));
            }
            catch (IOException) { return null; }
            catch (UnauthorizedAccessException) { return null; }
            catch (ArgumentException) { return null; }
        }

        static int Short(byte[] bytes,int i) => bytes[i] | bytes[i+1]<<8;
        static int Word(byte[] bytes,int i) => Short(bytes,i) | Short(bytes,i+2)<<16;

        internal static EditorTake Parse(byte[] bytes)
        {
            if (bytes==null || bytes.Length<44 || bytes.Length>MaxBytes ||
                Word(bytes,0)!=0x46464952 || Word(bytes,8)!=0x45564157 ||
                Word(bytes,4)!=bytes.Length-8) return null;
            int rate=0, offset=0, count=0;
            for(int at=12;at<bytes.Length;)
            {
                if (bytes.Length-at<8) return null;
                // A broken data length must not turn trailing PCM silence into
                // an arbitrary sequence of empty metadata chunks.
                for(int i=0;i<4;i++)
                    if (bytes[at+i]<32 || bytes[at+i]>126) return null;
                int tag=Word(bytes,at), size=Word(bytes,at+4);
                at+=8;
                if (size<0 || size>bytes.Length-at-(size&1)) return null;
                if (tag==0x20746d66)
                {
                    if (rate!=0 || size<16 || Short(bytes,at)!=1 || Short(bytes,at+2)!=1 ||
                        Short(bytes,at+12)!=2 || Short(bytes,at+14)!=16) return null;
                    rate=Word(bytes,at+4);
                    if (rate<16000 || rate>48000 || Word(bytes,at+8)!=2*rate) return null;
                }
                else if (tag==0x61746164)
                {
                    if (offset!=0 || (size&1)!=0) return null;
                    offset=at;
                    count=size/2;
                }
                at+=size+(size&1);
            }
            if (offset==0 || !VoiceEnvelope.Length(count,rate)) return null;
            var samples=new float[count];
            for(int i=0;i<count;i++) samples[i]=unchecked((short)Short(bytes,offset+2*i))/32768f;
            var levels=VoiceEnvelope.Measure(samples,rate);
            if (levels==null) return null;
            return new EditorTake { samples=samples,levels=levels,rate=rate };
        }
    }
}
#endif
