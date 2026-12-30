// Generated from the surveyed FBXs by scripts/VenuePerformance/plan_cells.py.
// Each rule returns a zero-based destination slot in the same venue.
namespace First180.Practice.Editor
{
    internal static class VenueCellCatalog
    {
        internal const string Folder = "Assets/Practice/Resources/Places/";
        internal static readonly string[] Files =
        {
            Folder + "Switchback.fbx",
            Folder + "RelayHall.fbx",
            Folder + "ParcelExchange.fbx",
            Folder + "NorthRidge.fbx",
        };

        internal static VenueCellPlan Lookup(string path)
        {
            switch (path)
            {
                case Folder + "Switchback.fbx":
                    return new VenueCellPlan(path, 23,
                        "e7b57bc0a44442fe0cc6bbdb7f251a2f594c9337496af74d276dd474eee83635",
                        /* 00 */ new VenueSlot("Acoustic ceiling", 2006, 2996, (x, z) => 0),
                        /* 01 */ new VenueSlot("Avenue paving and kerbs", 376, 2236, (x, z) => 0),
                        /* 02 */ new VenueSlot("Bakery counter and pastry shelves", 8462, 8422, (x, z) =>
                            (z < -25.945f ? 0 : 2)),
                        /* 03 */ new VenueSlot("Banquettes and reading tables", 7202, 5310, (x, z) =>
                            (x < -2.724f ? 3 : (x < 6.581f ? 10 : (z < -16.525f ? 17 : 11)))),
                        /* 04 */ new VenueSlot("Bar back and illustrated ridge", 5430, 5344, (x, z) =>
                            (x < 0.41f ? 4 : 0)),
                        /* 05 */ new VenueSlot("Espresso seating", 9116, 3588, (x, z) =>
                            (x < 3.423f ? (x < -5.376f ? 7 : 9) : (z < 1.55f ? 15 : 5))),
                        /* 06 */ new VenueSlot("Lending library", 5030, 2902, (x, z) =>
                            (z < -14.538f
                                ? (z < -18.356f ? 3 : 6)
                                : (z < -1.868f ? (z < -9.836f ? 6 : (z < -3.909f ? 0 : 7)) : 7))),
                        /* 07 */ new VenueSlot("Limewashed plaster and dado", 70, 1266, (x, z) => 0),
                        /* 08 */ new VenueSlot("Parcel Exchange district van", 1194, 5336, (x, z) => 8),
                        /* 09 */ new VenueSlot("Portal edge lighting", 42, 1940, (x, z) => 0),
                        /* 10 */ new VenueSlot("Reading island and journals", 1856, 4976, (x, z) => 10),
                        /* 11 */ new VenueSlot("Reading room wayfinding", 136, 4608, (x, z) => 0),
                        /* 12 */ new VenueSlot("Spun brass pendants", 6336, 2640, (x, z) =>
                            (z < -7.418f ? (x < -3.915f ? 6 : (x < 6.073f ? 10 : 8)) : (x < 3.38f ? 12 : 13))),
                        /* 13 */ new VenueSlot("Steel storefront and window seats", 192, 2174, (x, z) => 0),
                        /* 14 */ new VenueSlot("Street trees and guards", 6708, 2236, (x, z) =>
                            (z < -6.017f ? (z < -15.617f ? 1 : 8) : (z < 3.595f ? 13 : 14))),
                        /* 15 */ new VenueSlot("Terrazzo apron and oak floorboards", 22, 2604, (x, z) => 0),
                        /* 16 */ new VenueSlot("Upholstered west lounge", 5848, 4864, (x, z) =>
                            (z < -15.398f ? 3 : 16)),
                        /* 17 */ new VenueSlot("Window booths", 8024, 4608, (x, z) =>
                            (z < -13.218f ? (z < -19.575f ? 17 : 11) : 8)));
                case Folder + "RelayHall.fbx":
                    return new VenueCellPlan(path, 29,
                        "63c26ac42293927ce8641c839168a0c560ca81273ba5a4fa6c06e85d6ae60ace",
                        /* 00 */ new VenueSlot("Arcade glazing and tiled sills", 180, 7080, (x, z) => 0),
                        /* 01 */ new VenueSlot("Garden grill south entrance", 1862, 3102, (x, z) => 1),
                        /* 02 */ new VenueSlot("Glossed brick walls", 172, 508, (x, z) => 0),
                        /* 03 */ new VenueSlot("Long communal tables", 9476, 4208, (x, z) =>
                            (x < 0.666f ? (x < -6.191f ? 3 : 6) : 10)),
                        /* 04 */ new VenueSlot("Open prep kitchens", 5632, 6572, (x, z) =>
                            (z < -8.738f ? 1 : (x < 0f ? 7 : 4))),
                        /* 05 */ new VenueSlot("Porcelain pendant lights", 3048, 1016, (x, z) =>
                            (x < 0.003f ? (z < -6.885f ? 11 : (z < 5.015f ? 9 : 7)) : (z < -0.935f ? 5 : 2))),
                        /* 06 */ new VenueSlot("Porcelain tile portal surrounds", 42, 2142, (x, z) => 0),
                        /* 07 */ new VenueSlot("Relay north stalls", 6144, 4164, (x, z) =>
                            (x < 3.551f ? (x < -3.551f ? 7 : 0) : 4)),
                        /* 08 */ new VenueSlot("Relay terrazzo and platform inlays", 48, 2816, (x, z) => 0),
                        /* 09 */ new VenueSlot("Riveted station trusses", 5312, 508, (x, z) => 0),
                        /* 10 */ new VenueSlot("Shuttle stop and skyline", 778, 3126, (x, z) => 0),
                        /* 11 */ new VenueSlot("South Commons overhead sign", 168, 930, (x, z) => 11),
                        /* 12 */ new VenueSlot("Transit guide and market calendar", 130, 1996, (x, z) => 0),
                        /* 13 */ new VenueSlot("Vault and northlight", 364, 2980, (x, z) => 0),
                        /* 14 */ new VenueSlot("Window lunch bays", 11456, 3664, (x, z) =>
                            (x < 0.155f ? (z < -17.23f ? 12 : 13) : (z < -14.781f ? 14 : 8))));
                case Folder + "ParcelExchange.fbx":
                    return new VenueCellPlan(path, 35,
                        "478b5d0c5aee9e2548888eef2b23625d360c04ab060656398c46b12df218bcae",
                        /* 00 */ new VenueSlot("Cross-dock parcels", 140, 652, (x, z) => 0),
                        /* 01 */ new VenueSlot("Dispatch board", 104, 994, (x, z) =>
                            (x < 0.013f ? 9 : (z < -4.953f ? 1 : 9))),
                        /* 02 */ new VenueSlot("Dock crew safety fittings", 3958, 1926, (x, z) =>
                            (z < -10.99f
                                ? (x < -2.534f ? 13 : 5)
                                : (z < 1.583f ? 1 : (x < -5.303f ? 0 : (z < 7.561f ? (x < 7.3f ? 11 : 12) : 2))))),
                        /* 03 */ new VenueSlot("Driver manifest window", 2628, 3358, (x, z) => 3),
                        /* 04 */ new VenueSlot("Driver receipts", 730, 1064, (x, z) => 3),
                        /* 05 */ new VenueSlot("East despatch pallets", 1272, 532, (x, z) => (z < -15.075f ? 8 : 5)),
                        /* 06 */ new VenueSlot("Labels and induction bench", 874, 1830, (x, z) => 6),
                        /* 07 */ new VenueSlot("North lights and portal frames", 4642, 1064, (x, z) => 9),
                        /* 08 */ new VenueSlot("Pallet jack", 724, 1624, (x, z) => 8),
                        /* 09 */ new VenueSlot("Sea blue skirt and rail", 246, 5378, (x, z) => 9),
                        /* 10 */ new VenueSlot("Sectional shutters", 4256, 1064, (x, z) =>
                            (z < -8.56f ? (x < 0f ? 10 : 4) : (x < 0f ? 7 : 2))),
                        /* 11 */ new VenueSlot("Trowelled concrete and traffic markings", 412, 622, (x, z) => 9),
                        /* 12 */ new VenueSlot("Van 05 staged at receiving", 1996, 2490, (x, z) => 12),
                        /* 13 */ new VenueSlot("West parcel racks", 1930, 1314, (x, z) => (z < -16.715f ? 13 : 6)));
                case Folder + "NorthRidge.fbx":
                    return new VenueCellPlan(path, 27,
                        "7d1f8dbad31a9f35f906ba6ce90488fcfb7c93bfa26d32a6502921ebde813b62",
                        /* 00 */ new VenueSlot("Boundary cord and blazes", 6464, 3232, (x, z) => (x < 0.003f ? 0 : 13)),
                        /* 01 */ new VenueSlot("Cantilevered lookout", 2782, 4810, (x, z) => 1),
                        /* 02 */ new VenueSlot("Cast iron stove", 1504, 5711, (x, z) => 2),
                        /* 03 */ new VenueSlot("Cedar deck and posts", 2834, 7158, (x, z) => 3),
                        /* 04 */ new VenueSlot("East spruce stands", 15314, 8165, (x, z) =>
                            (z < -3.665f
                                ? (z < -7.431f ? 4 : 12)
                                : (x < 17.142f ? (z < 4.433f ? 12 : 9) : (z < 2.467f ? 12 : 9)))),
                        /* 05 */ new VenueSlot("East verge", 2502, 1494, (x, z) => (z < -9.981f ? 17 : 5)),
                        /* 06 */ new VenueSlot("Hearth and tea bench", 3382, 2526, (x, z) => (z < 4.393f ? 3 : 6)),
                        /* 07 */ new VenueSlot("Lookout benches", 2076, 2848, (x, z) => (x < 0f ? 7 : 1)),
                        /* 08 */ new VenueSlot("Lookout escarpment", 2816, 2883, (x, z) =>
                            (x < 12.566f ? (x < -12.955f ? 8 : (z < -30.36f ? 8 : 1)) : 10)),
                        /* 09 */ new VenueSlot("Post and beam roof", 3300, 3685, (x, z) => 3),
                        /* 10 */ new VenueSlot("Ridge fork", 356, 900, (x, z) => 14),
                        /* 11 */ new VenueSlot("Route map and rain hood", 134, 2943, (x, z) => 11),
                        /* 12 */ new VenueSlot("Shoulders of the pass", 1536, 3464, (x, z) => 14),
                        /* 13 */ new VenueSlot("Snow and boot tracks", 2, 3232, (x, z) => 14),
                        /* 14 */ new VenueSlot("Snowline and glacier cirque", 6912, 9075, (x, z) => 14),
                        /* 15 */ new VenueSlot("Split log store", 2388, 1594, (x, z) => 2),
                        /* 16 */ new VenueSlot("Timber refuge signage", 168, 1621, (x, z) => 3),
                        /* 17 */ new VenueSlot("Timber rests", 1546, 2046, (x, z) => (z < -3.095f ? 17 : 18)),
                        /* 18 */ new VenueSlot("Trees along the snowbanks", 13751, 3858, (x, z) =>
                            (z < 1.269f
                                ? (x < 0.1f ? (z < -18.139f ? 7 : (z < -9.254f ? 11 : 16)) : (z < -14.766f ? 15 : 21))
                                : (x < -4.05f ? 2 : 18))),
                        /* 19 */ new VenueSlot("Upper forest", 10684, 10415, (x, z) => (x < -14.619f ? 14 : 19)),
                        /* 20 */ new VenueSlot("West spruce stands", 15790, 15300, (x, z) => (z < -20.403f ? 8 : 20)),
                        /* 21 */ new VenueSlot("West verge", 2439, 1720, (x, z) => (z < -9.75f ? 11 : 20)));
                default: return null;
            }
        }
    }
}
