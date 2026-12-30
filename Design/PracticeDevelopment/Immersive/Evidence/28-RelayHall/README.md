# Relay Hall | supported pose review

From left to right, the same frame of the original distress clip is sampled at three support weights. The close mesh is Amara from the supplied cast, reimported from the project FBX in Blender. The player’s hands, room, physics and lighting are excluded. These images document a simulated pose and do not teach real-world technique.

| Before support | Transition | Supported |
| --- | --- | --- |
| ![Amara upright](Amara-00.jpg) | ![Amara partway through the movement](Amara-06.jpg) | ![Amara at full lean](Amara-12.jpg) |

The offline sweep measured the feet relative to their positions on the original clip frame. For each of seven adults it tested 13 support positions on five frames of the loop and checked both detail meshes. The measured foot displacement rounded to 0.000 mm. Final upper-back interaction heights ranged from 1.076 m to 1.249 m. Verify both standing and seated reach with hardware. The assisted option lets a player aim at a site without bending toward the floor.

To reproduce the sweep and the illustrated views from the project root with the cast pipeline dependencies installed, run `python -B scripts/CastPipeline/check_diner.py --render Amara`. Output stays under `tmp/diner-lean`.

The [clinical review](../../ClinicalReview.md#2-dining-hall--severe-airway-obstruction) limits this branch to a responsive adult and points to the Red Cross and AHA sources. A real instructor must still review technique and wording. The simulation only measures small controller motions in empty space. Do not practice on another person.
