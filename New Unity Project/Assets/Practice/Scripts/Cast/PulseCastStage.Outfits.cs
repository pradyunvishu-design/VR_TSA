using UnityEngine;

namespace First180.Practice
{
    public sealed partial class PulseCastStage
    {
        [SerializeField] int clothingCount;
        public int ClothingCount => clothingCount;

        void FitWardrobe()
        {
            Material fabric = null;
            if (!room || !surface) return;
            foreach (var actor in faces)
            {
                if (!actor) continue;
                var style = WardrobePlan.For(room.scenarioId, actor.Slot, actor.Member, actor.Seated);
                if (style == Uniform.Everyday) continue;
                if (!fabric)
                {
                    Texture2D atlas = Resources.Load<Texture2D>("PulseWardrobe/Gear_Atlas");
                    if (!atlas) return;
                    fabric = new Material(surface)
                    {
                        hideFlags = HideFlags.DontSave, name = "PULSE | Field clothing",
                        mainTexture = atlas
                    };
                    surfaces.Add("PulseWardrobe/Gear_Atlas", fabric);
                }
                string garment = actor.Member.name + "_Gear";
                if (!models.TryGetValue(garment, out var source))
                {
                    source = Resources.Load<GameObject>("PulseWardrobe/" + garment);
                    models.Add(garment, source);
                }
                if (source && actor.FitClothing(source, style, fabric)) ++clothingCount;
                else Debug.LogWarning("Kept everyday outfit for " + actor.Member.name + " / " + style, actor);
            }
        }
    }
}
