using System;
using UnityEngine;

namespace First180.Practice
{
    /// <summary>One fixed acoustic origin measured in world metres. Playback belongs to the room mixer.</summary>
    public readonly struct SoundSpot
    {
        public readonly string source;   // FBX mesh name / feature
        public readonly string clip;     // mono basename, extension omitted
        public readonly Vector3 position;
        public readonly float radius;    // outside this distance the spot is silent
        public readonly float volume;    // linear source trim before distance and bus gain
        public readonly float minDelay, maxDelay; // seconds between intermittent sounds
        public readonly bool stopAtIncident;
        public bool loop => maxDelay == 0f;

        internal SoundSpot(string source, string clip, float x, float y, float z,
            float radius, float volume, bool stopAtIncident, float minDelay = 0f, float maxDelay = 0f)
        {
            this.source = source;
            this.clip = clip;
            position = new Vector3(x, y, z);
            this.radius = radius;
            this.volume = volume;
            this.stopAtIncident = stopAtIncident;
            this.minDelay = minDelay;
            this.maxDelay = maxDelay;
        }
    }

    /// <summary>
    /// Local, nonverbal textures only. Room tone, event cues and the patient's sounds run independently.
    /// The gallery and venue art are already aligned to the scene, including the two gallery instruments.
    /// </summary>
    public static class SoundSpots
    {
        public const int Gallery = -1;

        /// <summary>Shared, read-only by convention. Keep timers and playback state on the caller.</summary>
        public static SoundSpot[] For(int sceneId)
        {
            switch (sceneId)
            {
                case Gallery: return Hub;
                case 0: return Cafe;
                case 1: return Dining;
                case 2: return Parcel;
                case 3: return Workshop;
                case 4: return Trail;
                default: return Array.Empty<SoundSpot>();
            }
        }

        // Continuous mechanical and natural sources persist through an incident. Human
        // foley and intermittent details fall away so they cannot mask the onset cue.
        static SoundSpot Bed(string source, string clip, float x, float y, float z,
            float radius, float volume, bool stopAtIncident = false) =>
            new SoundSpot(source, clip, x, y, z, radius, volume, stopAtIncident);

        static SoundSpot Detail(string source, string clip, float x, float y, float z,
            float radius, float volume, float minDelay, float maxDelay) =>
            new SoundSpot(source, clip, x, y, z, radius, volume, true, minDelay, maxDelay);

        static readonly SoundSpot[] Hub =
        {
            Bed("Progress display / rear vent", "unit_idle", -5.795f, 1.746f, -1.782f, 2.65f, .018f),
            Bed("Exhibit 01 trim / inside grille", "vent_soft", -9.040f, 2.635f, 11.636f, 3.75f, .028f),
            Bed("Exhibit 05 trim / inside grille", "vent_soft", 9.040f, 2.635f, 11.636f, 3.75f, .026f),
            Detail("Curved leather seating / workbook bench", "book_leaf", .02f, .594f, 7.58f, 3.4f, .043f, 12f, 28f)
        };

        static readonly SoundSpot[] Cafe =
        {
            Bed("Switchback espresso bar / hot tank", "unit_idle", -6.1f, 1.412f, 5.343f, 4.1f, .044f),
            Bed("Switchback espresso bar / pickup ledge", "queue_hush", -4.12f, 1.129f, 5.06f, 3.15f, .032f, true),
            Bed("Glass street frontage / east window", "window_road", 9.98f, 1.69f, -7.52f, 6.5f, .045f),
            Detail("Banquettes and reading tables / open book", "book_leaf", 3.335f, .774f, -16.68f, 3.4f, .046f, 9f, 22f),
            Detail("Bakery counter and pastry shelves / boiler", "boiler_tick", 7.41f, 1.283f, -25.001f, 4.1f, .033f, 14f, 32f)
        };

        static readonly SoundSpot[] Dining =
        {
            Bed("Relay north stalls / salad pass", "queue_hush", 6.72f, 1.128f, 7.243f, 4.4f, .046f, true),
            Detail("Open prep kitchens / covered pot", "boiler_tick", -7.983f, 1.492f, 11.371f, 7.8f, .051f, 10f, 26f),
            Bed("Cold water dispenser / pump", "unit_idle", 0f, 1.382f, -18.363f, 3.2f, .034f),
            Bed("Bottle cooler and fruit counter / chiller", "unit_idle", 8.53f, 1.529f, -25.16f, 4.3f, .047f),
            Bed("Open prep kitchens / grill hood", "vent_soft", -5.222f, 2.384f, -28.468f, 7.25f, .053f)
        };

        static readonly SoundSpot[] Parcel =
        {
            Bed("Sectional shutters / dock 01 glazing", "window_road", -6.8f, 2.181f, 8.414f, 5.3f, .043f),
            Bed("Glazed dispatch office / monitor", "unit_idle", -9.674f, 1.08f, -6.195f, 2.85f, .029f),
            Bed("Sort line transfer bridge / west drive", "belt_motor", -9.436f, 4.624f, -10.066f, 7.25f, .063f),
            Bed("Sort line at waist height / east roller", "belt_motor", 10.17f, 1.207f, -20.612f, 5.85f, .051f),
            Bed("Driver manifest window / monitor", "unit_idle", -1.112f, 1.086f, -25.633f, 3.05f, .028f)
        };

        static readonly SoundSpot[] Workshop =
        {
            Bed("Fabrication loading doors / west pane", "window_road", -1.22f, 2.164f, 8.395f, 5.2f, .034f),
            Bed("Inspection fixture / robot base", "unit_idle", 11.059f, .645f, .651f, 5.6f, .051f),
            Bed("Trussed timber roof / north fan hub", "fan_blades", .18f, 3.994f, -5.413f, 5f, .054f),
            Bed("Trussed timber roof / dust duct", "vent_soft", -7.111f, 3.923f, -14.36f, 5.6f, .046f),
            Bed("Trussed timber roof / south fan hub", "fan_blades", .18f, 3.994f, -21.878f, 5.65f, .051f)
        };

        static readonly SoundSpot[] Trail =
        {
            Bed("Trees along the snowbanks / upper fork", "pine_sway", .387f, 3.396f, 8.444f, 4.5f, .044f),
            Bed("Cast iron stove / hearth", "stove_ember", -6.718f, .667f, 4.755f, 2.8f, .061f),
            Detail("Cedar deck and posts / porch jamb", "timber_flex", -3.658f, 2.41f, 1.317f, 3.1f, .039f, 15f, 32f),
            Bed("Trees along the snowbanks / east spruce", "pine_sway", 8.722f, 2.352f, -9.236f, 6.85f, .049f),
            Detail("Route map and rain hood / snow cap", "snow_sift", -8.697f, 2.552f, -16.064f, 4.6f, .042f, 12f, 30f),
            // Mid-span vibration on the fixed cable, about 13 m beyond the lookout.
            Bed("Ravine cableway / lower cable", "ropeway_roll", 0f, 6.29f, -37.24f, 21.5f, .1f)
        };
    }
}
