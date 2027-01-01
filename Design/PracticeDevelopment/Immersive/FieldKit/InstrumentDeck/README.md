# PULSE • Equipment stations

**1 January 2027 UTC · Unity 6000.5.10f1 · AI-assisted practice build**

In Training, enter Switchback Coffee and follow the aisle to a blue cart. Face a tool from close range. Its outline brightens and the two side bars widen. Press **E** to pick it up and **Q** to return it. In VR, aim with either ray and squeeze the grip. A highlight identifies the object under the pointer. It never grades your decision.

The six new comparisons below use Unity cameras at matched positions in Play Mode. The Game view includes the normal HUD. The close-ups use a second camera to keep the HUD out of the picture. People in the background can move between captures.


![Game view • Aiming at the protective gloves with the desktop controls visible](aim.jpg)

## Before and after

| Before | After |
| --- | --- |
| ![Switchback Coffee • Training • Equipment layout](before-0-tray.jpg) | ![Switchback Coffee • Training • Equipment layout](0-tray.jpg) |
| ![Switchback Coffee • Training • Portable case lid and handle](before-0-lid.jpg) | ![Switchback Coffee • Training • Portable case lid and handle](0-lid.jpg) |
| ![Switchback Coffee • Training • Open case with the six supplies](before-0-inside.jpg) | ![Switchback Coffee • Training • Open case with the six supplies](0-inside.jpg) |
| ![Fabrication Workshop • Training • Equipment layout](before-3-tray.jpg) | ![Fabrication Workshop • Training • Equipment layout](3-tray.jpg) |
| ![North Ridge • Training • Equipment layout](before-4-tray.jpg) | ![North Ridge • Training • Equipment layout](4-tray.jpg) |
| ![Switchback Coffee • Certification • Equipment layout](before-5-tray.jpg) | ![Switchback Coffee • Certification • Equipment layout](5-tray.jpg) |

The café keeps the personal kit with its owner. The workshop points to its separate recovery stand. In Certification, all venues have the same equipment layout. Labels face the edge where the player will stand.

## Aim and recognition

![Switchback Coffee • Training • Glove bay with the aiming highlight](0-detail.jpg)

## Other locations

| Lunch hall | Service road |
| --- | --- |
| ![Relay Hall • Training • Equipment layout](1-tray.jpg) | ![Parcel Exchange • Training • Equipment layout](2-tray.jpg) |

## Development log

- Rebuilt the portable case in the editable Blender source. Raised rails, dark corner pads, stitched pocket faces and a contrasting pull tab retain the original hinge, handle and six storage pivots. Updated the shared equipment shader for fabric, rubber and polished surfaces.
- Added one display mesh per cart, using printed icons, pictorial labels, shaded recesses and an aiming highlight. The new mesh has no colliders. The original controls, stock, treatment rules and lobby are unchanged. If the surface assets are missing, the old signs remain available.
- Corrected a workshop fallback where the inactive recovery item prevented the new surface from appearing. Adjusted the offline test extractor so live carousel UI tests run inside Unity.
- Tool artwork and kit geometry use the existing [equipment sources](../Review.md). The new labels use the same [Barlow Condensed typeface and licence](../../Places/ArtSources.md) as the venue signs. Rebuild them with `scripts/InstrumentArt/deck.py` after restoring the project fonts.
- Tested 20 stations over ten visits in both modes. The desktop reticle test confirmed a real glove hit lit its bay. The Blender checks covered all 17 exported models, the case at 105 opening angles and grip clearance. The new case uses 15,494 triangles in two moving groups.
- These captures were made on a Mac. Stereo legibility, headset performance and physical controller input still need on-device review.

[Selected test results](Checks.txt) from 706 passed checks in the rendered Editor run. Unity logged a Quick Search indexing exception at startup. The integration run then completed successfully.
