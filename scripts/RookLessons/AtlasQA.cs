// Offline contract test. Outside Assets and only compiled by check.py.
#if PULSE_ROOK_TEST
using System;
using First180.Practice;
using UnityEngine;

namespace UnityEngine
{
    public sealed class Texture2D
    {
        public int width = 2048, height = 2048;
        public static implicit operator bool(Texture2D instance) => instance != null;
    }

    public readonly struct Rect
    {
        public readonly float x, y, width, height;
        public Rect(float x, float y, float width, float height)
        {
            this.x = x;
            this.y = y;
            this.width = width;
            this.height = height;
        }
    }

    public static class Resources
    {
        public static Texture2D source = new Texture2D();
        public static int loads;
        public static T Load<T>(string key) where T : class
        {
            if (key != "RookLessons/Gestures" || typeof(T) != typeof(Texture2D))
                throw new InvalidOperationException("Unexpected resource");
            loads++;
            return source as T;
        }
    }
}

static class Test
{
    static void Check(bool accept, string detail)
    {
        if (!accept) throw new InvalidOperationException(detail);
    }

    static int Pixel(float number)
    {
        Check(number == (int)number, "Sample is off-center");
        return (int)number;
    }

    static void Invalid(string key, int index)
    {
        Check(!RookLessons.TryFrame(key, index, out var asset, out var uv), "Invalid request accepted");
        Check(!asset && uv.width == 0 && uv.height == 0, "Invalid request exposes a stale frame");
    }

    public static void Main(string[] keys)
    {
        Invalid(null, 0);
        Invalid(" ", 0);
        Invalid("EPINEPHRINE", 0);
        Invalid("thigh", int.MinValue);
        Invalid("protect", int.MaxValue);
        Check(RookLessons.FrameCount("unknown") == 0 && Resources.loads == 0, "Loaded for unknown input");
        if (keys.Length == 1)
        {
            if (keys[0] == "missing") Resources.source = null;
            else if (keys[0] == "width") Resources.source.width = 2047;
            else if (keys[0] == "height") Resources.source.height = 2047;
            else throw new InvalidOperationException("Unknown case");
            Invalid("pressure", 0);
            Check(!RookLessons.ValidatePack(out string error) && !string.IsNullOrEmpty(error), "Fallback error");
            Invalid("thigh", 1);
            Check(Resources.loads == 1, "Missing atlas requested repeatedly");
            return;
        }
        Check(RookLessons.ValidatePack(out string reason) && string.IsNullOrEmpty(reason), "Valid pack rejected");
        foreach (string key in keys)
        {
            int count = RookLessons.FrameCount(key);
            Invalid(key, -1);
            Invalid(key, count);
            for (int i = 0; i < count; ++i)
            {
                Check(RookLessons.TryFrame(key, i, out Texture2D atlas, out Rect r), "Missing " + key);
                Check(ReferenceEquals(atlas, Resources.source), "Wrong object");
                Check(r.x > 0 && r.y > 0 && r.x + r.width < 1 && r.y + r.height < 1, "Invalid rectangle");
                Console.WriteLine($"{key} {i} {Pixel(r.x * atlas.width - .5f)} {Pixel(r.y * atlas.height - .5f)} " +
                                  $"{Pixel(r.width * atlas.width + 1)} {Pixel(r.height * atlas.height + 1)}");
            }
        }
        Check(Resources.loads == 1, "Redundant loads");
    }
}
#endif
