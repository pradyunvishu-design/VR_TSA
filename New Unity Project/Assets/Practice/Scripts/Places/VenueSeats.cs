using System;
using UnityEngine;

namespace First180.Practice
{
    /// <summary>Seats in world metres, measured to the top of the cushion. Face is horizontal.</summary>
    public static class VenueSeats
    {
        public static readonly Vector3 PramMattress = new Vector3(-8.66f, .744f, -19.04f);
        public const float PramYaw = 8f;

        static (Vector3 seat, Vector3 face, string activity) Seat(float x, float y, float z,
            float focusX, float focusZ, string activity) =>
            (new Vector3(x, y, z), new Vector3(focusX - x, 0, focusZ - z).normalized, activity);

        public static (Vector3 seat, Vector3 face, string activity)[] For(int id)
        {
            switch (id)
            {
                case 0:
                    return new[]
                    {
                        Seat(4.02f, .5005f, -16.38f, 3.18f, -16.68f, "Reading a book"),
                        Seat(9.409f, .5285f, -13.4f, 8.77f, -13.4f, "Coffee by the window"),
                        Seat(-9.29f, .49f, -6.95f, -8.49f, -6.95f, "Waiting for coffee"),
                        Seat(6.92f, .5005f, 4.93f, 7.70f, 4.45f, "Enjoying the view")
                    };
                case 1:
                    return new[]
                    {
                        Seat(4.29f, .49f, -16.36f, 3.38f, -16.36f, "Eating lunch"),
                        Seat(2.48f, .49f, -17.30f, 3.38f, -17.30f, "Talking over lunch"),
                        Seat(-4.41f, .49f, 3.05f, -3.45f, 3.05f, "Waiting for a friend"),
                        Seat(5.54f, .49f, 5.41f, 5.54f, 4.45f, "Looking over the menu")
                    };
                default:
                    return Array.Empty<(Vector3, Vector3, string)>();
            }
        }

        // Only features added in the margins of the original rooms need supplementary colliders.
        internal static void AddBoundaries(int id, Transform art)
        {
            var root = new GameObject("Furniture boundaries").transform;
            root.SetParent(art, false);
            void Solid(string label, float x, float z, float width, float height, float depth, float yaw = 0)
            {
                var body = new GameObject(label).AddComponent<BoxCollider>();
                body.transform.SetParent(root, false);
                body.transform.localPosition = new Vector3(x, 0, z);
                body.transform.localRotation = Quaternion.Euler(0, yaw, 0);
                body.center = Vector3.up * (.5f * height);
                body.size = new Vector3(width, height, depth);
            }
            if (id == 0 || id == 1)
                Solid("Parked pram", PramMattress.x, PramMattress.z, .638f, 1.04f, 1.17f, PramYaw);
            if (id == 0)
            {
                Solid("West banquette", -9.29f, -6.02f, .683f, 1.13f, 3.73f);
                foreach (float z in new[] { -6.95f, -5.09f })
                    Solid("West café table", -8.49f, z, .808f, .736f, .808f);
                foreach (float z in new[] { -16.53f, -22.62f })
                {
                    Solid("Window banquette", 9.38f, z, .683f, 1.13f, 2.03f);
                    Solid("Window table", 8.56f, z, .794f, .736f, .794f);
                }
                Solid("Indoor tree", 9.085f, -10.32f, .78f, 1.37f, .78f);
                Solid("Floor planter", -9.10f, -23.49f, .66f, 1.15f, .66f);
            }
            if (id == 1)
            {
                Solid("Tray return", -9.23f, -6.42f, .86f, 1.66f, 2.73f);
                Solid("South drink kiosk", 7.07f, -25.55f, 4.16f, 1.89f, 1.02f);
                Solid("West market table", -8.14f, -.8f, .78f, .74f, 1.68f);
                Solid("Platform planter", 8.991f, -8.623f, .59f, 1.21f, .59f);
                foreach (float x in new[] { 2.48f, 4.29f })
                    Solid("Family bench", x, -16.9f, .44f, .74f, 1.86f);
            }
        }
    }
}
