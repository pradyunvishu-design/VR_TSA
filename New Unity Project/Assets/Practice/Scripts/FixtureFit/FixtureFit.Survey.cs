// Verified by scripts/FixtureFit/selection.py. All coordinates in world metres.
#if UNITY_EDITOR
using UnityEngine;

namespace First180.Practice
{
    public static partial class FixtureFit
    {
        static readonly Setting[] Cafe =
        {
            new Setting(Hall, 0.778914f,
                new Pin("sandwich", -1.21f, 0.787f, 2.8500001f, -22f, 0.4163687f, 0.5357143f, 0.3226861f),
                new Pin("plate", -1.21f, 0.76f, 2.8500001f, 0f, 0.3251945f, 0.3f, 0.3251945f)),
            new Setting(Hall, 1.173039f,
                new Pin("muffin", -4f, 1.186f, 5.55f, 17f, 0.4922604f, 0.5631536f, 0.5305192f),
                new Pin("plate-rectangle", -4.1f, 1.151f, 5.55f, 0f, 0.75701f, 0.2692308f, 0.4452848f)),
            new Setting(Hall, 1.173744f,
                new Pin("muffin", -4.27f, 1.186f, 5.55f, 17f, 0.4922604f, 0.5631536f, 0.5305192f),
                new Pin("plate-rectangle", -4.1f, 1.151f, 5.55f, 0f, 0.75701f, 0.2692308f, 0.4452848f)),
            new Setting(South, 0.733396f,
                new Pin("muffin", 8.78f, 0.745f, -13.57f, 0f, 0.3938092f, 0.3938092f, 0.3938092f),
                new Pin("plate", 8.78f, 0.72f, -13.57f, 0f, 0.2579131f, 0.2579131f, 0.2579131f)),
            new Setting(South, 0.733396f,
                new Pin("muffin", 8.78f, 0.745f, -19.82f, 0f, 0.3938092f, 0.3938092f, 0.3938092f),
                new Pin("plate", 8.78f, 0.72f, -19.82f, 0f, 0.2579131f, 0.2579131f, 0.2579131f)),
        };

        static readonly Setting[] Relay =
        {
            new Setting(West, 0.774389f,
                new Pin("apple", -3.62f, 0.785f, 4.47f, 21f, 0.4584945f, 0.524237f, 0.4584945f),
                new Pin("plate", -3.62f, 0.76f, 4.47f, 0f, 0.2915537f, 0.2777778f, 0.2915537f)),
            new Setting(West, 0.782038f,
                new Pin("sandwich", -3.29f, 0.795f, 2.8f, 75f, 0.4626318f, 0.5059524f, 0.3687841f),
                new Pin("plate-rectangle", -3.29f, 0.76f, 2.8f, 86f, 0.4425597f, 0.2692308f, 0.4035393f)),
            new Setting(East, 0.774389f,
                new Pin("apple", 6.02f, 0.785f, 4.62f, 111f, 0.4584945f, 0.524237f, 0.4584945f),
                new Pin("plate", 6.02f, 0.76f, 4.62f, 90f, 0.2915537f, 0.2777778f, 0.2915537f)),
            new Setting(East, 0.782038f,
                new Pin("sandwich", 4.35f, 0.795f, 4.29f, 165f, 0.4626318f, 0.5059524f, 0.3687841f),
                new Pin("plate-rectangle", 4.35f, 0.76f, 4.29f, 176f, 0.4425597f, 0.2692308f, 0.4035393f)),
            new Setting(Hall, 1.185501f,
                new Pin("salad", -6.74f, 1.29f, 7.73f, -22f, 0.5376848f, 0.2743577f, 0.4656486f),
                new Pin("bowl", -6.74f, 1.19f, 7.73f, 0f, 0.6969987f, 0.7015089f, 0.6036185f),
                new Pin("Stainless pass", -6.25f, 1.13f, 7.84f, 0f, 4.95f, 0.11f, 1.22f)),
            new Setting(Hall, 1.185501f,
                new Pin("salad", 5.76f, 1.29f, 7.73f, -22f, 0.5376848f, 0.2743577f, 0.4656486f),
                new Pin("bowl", 5.76f, 1.19f, 7.73f, 0f, 0.6969987f, 0.7015089f, 0.6036185f),
                new Pin("Stainless pass", 6.25f, 1.13f, 7.84f, 0f, 4.95f, 0.11f, 1.22f)),
            new Setting(South, 0.7905f,
                new Pin("salad", 3.29f, 0.865f, -16.34f, 0f, 0.2926482f, 0.2926482f, 0.2926482f),
                new Pin("bowl", 3.29f, 0.79f, -16.34f, 0f, 0.5173861f, 0.5173861f, 0.5173861f),
                new Pin("table", 3.38f, 0f, -16.9f, 90f, 2.417869f, 2.417869f, 2.417869f)),
            new Setting(South, 0.7905f,
                new Pin("salad", 3.29f, 0.865f, -17.4f, 0f, 0.2926482f, 0.2926482f, 0.2926482f),
                new Pin("bowl", 3.29f, 0.79f, -17.4f, 0f, 0.5173861f, 0.5173861f, 0.5173861f),
                new Pin("table", 3.38f, 0f, -16.9f, 90f, 2.417869f, 2.417869f, 2.417869f)),
            new Setting(South, 1.0655f,
                new Pin("salad", -5.5f, 1.16f, -25f, 0f, 0.4023913f, 0.4023913f, 0.4023913f),
                new Pin("bowl", -5.5f, 1.07f, -25f, 0f, 0.6381095f, 0.6381095f, 0.6381095f),
                new Pin("Tray slide", -6f, 1.02f, -25.05f, 0f, 5.22f, 0.09f, 1.25f)),
            new Setting(South, 1.0655f,
                new Pin("salad", -6.25f, 1.16f, -25f, 0f, 0.4023913f, 0.4023913f, 0.4023913f),
                new Pin("bowl", -6.25f, 1.07f, -25f, 0f, 0.6381095f, 0.6381095f, 0.6381095f),
                new Pin("Tray slide", -6f, 1.02f, -25.05f, 0f, 5.22f, 0.09f, 1.25f)),
            new Setting(South, 1.0655f,
                new Pin("salad", -7f, 1.16f, -25f, 0f, 0.4023913f, 0.4023913f, 0.4023913f),
                new Pin("bowl", -7f, 1.07f, -25f, 0f, 0.6381095f, 0.6381095f, 0.6381095f),
                new Pin("Tray slide", -6f, 1.02f, -25.05f, 0f, 5.22f, 0.09f, 1.25f)),
            new Setting(South, 1.0655f,
                new Pin("salad", -7.75f, 1.16f, -25f, 0f, 0.4023913f, 0.4023913f, 0.4023913f),
                new Pin("bowl", -7.75f, 1.07f, -25f, 0f, 0.6381095f, 0.6381095f, 0.6381095f),
                new Pin("Tray slide", -6f, 1.02f, -25.05f, 0f, 5.22f, 0.09f, 1.25f)),
        };

        static Vector3 Dimensions(string kind) => kind switch
        {
            "Stainless pass" => new Vector3(1f, 1f, 1f),
            "Tray slide" => new Vector3(1f, 1f, 1f),
            "apple" => new Vector3(0.1962946f, 0.1907534f, 0.1962946f),
            "bowl" => new Vector3(0.502153f, 0.2138248f, 0.5798364f),
            "muffin" => new Vector3(0.3047168f, 0.2486f, 0.2638924f),
            "plate" => new Vector3(0.891774f, 0.09f, 0.891774f),
            "plate-rectangle" => new Vector3(0.8586412f, 0.13f, 0.7186412f),
            "salad" => new Vector3(0.502153f, 0.2733658f, 0.5798364f),
            "sandwich" => new Vector3(0.4323092f, 0.168f, 0.4338582f),
            "table" => new Vector3(0.8414878f, 0.326734f, 0.4473732f),
            _ => Vector3.zero
        };
    }
}
#endif
