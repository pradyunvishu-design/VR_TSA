// Practice-only stills. The Training owner decides when to show each frame.
using UnityEngine;

namespace First180.Practice
{
    public static class RookLessons
    {
        const int Size = 2048;
        const int Width = 488;
        const int Height = 384;
        static Texture2D texture;
        static bool unavailable;

        public static int FrameCount(string clip)
        {
            First(clip, out int count);
            return count;
        }

        /// <summary>Zero-based frame, normalized bottom-left UVs for a 1.27:1 crop. No clock or input.</summary>
        public static bool TryFrame(string clip, int index, out Texture2D atlas, out Rect uv)
        {
            atlas = null;
            uv = default;
            int start = First(clip, out int count);
            if (index < 0 || index >= count || !Load()) return false;
            atlas = texture;
            uv = Region(start + index);
            return true;
        }

        public static bool ValidatePack(out string problem)
        {
            if (!Load())
            {
                problem = "Missing or invalid PULSE training frame atlas.";
                return false;
            }
            problem = string.Empty;
            return true;
        }

        static bool Load()
        {
            if (texture) return true;
            if (unavailable) return false;
            var source = Resources.Load<Texture2D>("RookLessons/Gestures");
            if (!source || source.width != Size || source.height != Size)
            {
                unavailable = true;
                return false;
            }
            texture = source;
            return true;
        }

        static Rect Region(int slot)
        {
            int x = 12 + slot % 4 * 512;
            int top = 16 + slot / 4 * 408;
            int y = Size - top - Height;
            // Keep the sampled border at the centers of the outermost picture pixels.
            return new Rect((x + .5f) / Size, (y + .5f) / Size,
                (Width - 1f) / Size, (Height - 1f) / Size);
        }

        static int First(string clip, out int count)
        {
            count = 2;
            switch (clip)
            {
                case "epinephrine": return 0;
                case "thigh": return 2;
                case "shelter": return 4;
                case "protect": return 6;
                case "preserve": count = 3; return 8;
                case "pressure": return 11;
                case "tourniquet": count = 3; return 13;
                case "backblows": return 16;
                case "thrusts": return 18;
                default: count = 0; return -1;
            }
        }
    }
}
