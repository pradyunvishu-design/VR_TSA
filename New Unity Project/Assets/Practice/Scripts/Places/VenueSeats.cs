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
                case 2:
                    return new[]
                    {
                        Seat(-8.665f, .495f, -6.195f, -9.865f, -6.195f, "Checking the dispatch board"),
                        Seat(1.154f, .495f, -24.583f, 1.154f, -25.635f, "Booking a delivery"),
                        Seat(-1.112f, .495f, -24.583f, -1.112f, -25.635f, "Checking in a driver")
                    };
                case 3:
                    return new[]
                    {
                        Seat(-8.566f, .495f, -6.088f, -9.543f, -6.088f, "Reviewing a shop drawing"),
                        Seat(-1.061f, .495f, -24.672f, -1.061f, -25.611f, "Checking a bracket"),
                        Seat(1.061f, .495f, -24.672f, 1.061f, -25.611f, "Comparing the plans")
                    };
                case 4:
                    return new[]
                    {
                        Seat(-6.6f, .496f, -25.27f, -6.6f, -24.27f, "Resting at the lookout"),
                        Seat(6.6f, .496f, -25.27f, 6.6f, -24.27f, "Checking the trail"),
                        Seat(9.04f, .496f, -15.78f, 8.04f, -15.78f, "Waiting for a hiker"),
                        Seat(6.617f, .496f, 8.612f, 6.617f, 7.612f, "Taking a break")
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
            if (id == 2)
            {
                foreach (float x in new[] { -10.01f, 10.01f })
                    Solid("Parcel hall lining", x, -18.096f, .16f, 3.53f, 16.22f);
                Solid("Dispatch table", -9.567f, -6.186f, .685f, .778f, 3.664f);
                Solid("Driver check-in", 0, -25.544f, 4.736f, .783f, .741f);
                foreach (var position in For(id))
                    Solid("Staff chair", position.seat.x, position.seat.z, .526f, .95f, .555f);
                Solid("East receiving van", 6.43f, 6.43f, 2.095f, 2.444f, 4.78f, 79f);
                Solid("Packing counter", -9.486f, -16.751f, .694f, .933f, 2.548f);
                Solid("Parcel jack", 9.186f, -18.481f, .582f, 1.303f, 1.617f, 81f);
                Solid("Staff lockers", 9.579f, -.566f, .574f, 1.822f, 1.654f);
                Solid("Rear rail west", -2.02f, 7.977f, 4.17f, 1.038f, .161f);
                Solid("Rear rail east", 3.636f, 7.977f, 1.574f, 1.038f, .161f);
                foreach (int side in new[] { -1, 1 })
                foreach (float x in new[] { 4.85f, 8.75f })
                    Solid("Receiving bollard", side * x, 8.171f, .186f, 1.04f, .186f);
                foreach (float x in new[] { -6.8f, 6.8f })
                    Solid("Receiving shutter", x, 8.599f, 4.32f, 4.87f, .575f);
                foreach (float x in new[] { -9.367f, 9.367f })
                    Solid("Dock rail", x, 5.361f, .164f, 1.038f, 3.744f);
                foreach (float z in new[] { -12.7f, -20.73f })
                    Solid("Parcel shelving", -9.23f, z, 1.173f, 4.421f, 2.087f);
            }
            if (id == 3)
            {
                foreach (float x in new[] { -9.982f, 9.982f })
                    Solid("Workshop lining", x, -18.092f, .179f, 3.531f, 16.22f);
                Solid("Supervisor table", -9.52f, -5.625f, .681f, .781f, 3.371f);
                Solid("Drawing office", 0, -25.681f, 4.714f, .763f, .813f);
                foreach (var position in For(id))
                    Solid("Staff chair", position.seat.x, position.seat.z, .526f, .95f, .555f);
                Solid("Stock rack", -9.178f, 5.113f, 1.023f, 2.565f, 5.838f);
                Solid("Safety equipment", 6.298f, -25.683f, 5.211f, 2.074f, .841f);
                foreach (int side in new[] { -1, 1 })
                {
                    Solid("Locker bank", 7.39f * side, 8.28f, 2.701f, 1.832f, .566f);
                    Solid("Loading rail", 4.359f * side, 8.101f, 3.062f, 1.063f, .168f);
                }
            }
            if (id == 4)
            {
                foreach (var spot in For(id))
                {
                    var point = spot.seat - spot.face * .066f;
                    Solid("Rest bench", point.x, point.z, 2.48f, .932f, .651f, spot.face.x == 0f ? 0 : 90);
                }
                Solid("Stove rail", -6.983f, 4.75f, .796f, 1.027f, .902f);
                Solid("Wood store", -8.026f, 5.339f, .782f, 1.677f, 2.255f);
                Solid("Ski return", 8.796f, 4.173f, .732f, 2.536f, 3.117f);
                Solid("Sled rack", -8.933f, -8.726f, .528f, 1.855f, 2.391f);
                Solid("Ridge map", -8.795f, -16.064f, .265f, 2.304f, 1.466f);
                Solid("Rail", 0, -26.12f, 19.058f, 1.168f, .179f);
                void Spruce(float x, float z) => Solid("Spruce bank", x, z, 1.53f, 1.53f, 1.64f);
                Spruce(-8.67f, -5.92f);
                Spruce(8.719f, -9.231f);
                Spruce(8.747f, -20.622f);
                Spruce(-8.584f, -23.69f);
                Spruce(-9.197f, -12.91f);
                Spruce(.387f, 8.444f);
                Spruce(2.131f, 8.89f);
                Spruce(-8.213f, 8.137f);
            }
        }
    }
}
