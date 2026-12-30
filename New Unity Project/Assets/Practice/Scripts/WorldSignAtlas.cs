using UnityEngine;

namespace First180.Practice
{
    [ExecuteAlways]
    public class WorldSignAtlas : MonoBehaviour
    {
        public TextMesh[] signs;
        static readonly int MainTexture = Shader.PropertyToID("_MainTex");
        void OnEnable() { Font.textureRebuilt += UpdateFont; Refresh(); }
        void OnDisable() { Font.textureRebuilt -= UpdateFont; }
        public void Refresh()
        {
            // Some legacy scene signs retain the enamel material but lose their
            // built-in font reference when serialized. Repair only play instances.
            // Setting TextMesh.font can replace a renderer's custom depth shader.
            if (Application.IsPlaying(gameObject) && signs != null)
            {
                Font builtIn = null;
                foreach (var sign in signs)
                {
                    if (!sign || sign.font || !sign.TryGetComponent<MeshRenderer>(out var renderer)) continue;
                    if (!builtIn) builtIn = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
                    if (!builtIn) break;
                    var material = renderer.sharedMaterial;
                    sign.font = builtIn;
                    if (material) renderer.sharedMaterial = material;
                }
            }
            UpdateFont(null);
        }
        void UpdateFont(Font changed)
        {
            if (signs == null) return;
            var properties = new MaterialPropertyBlock();
            foreach (var sign in signs)
            {
                if (!sign || !sign.font || (changed && changed != sign.font)) continue;
                if (!sign.TryGetComponent<MeshRenderer>(out var renderer) || !sign.font.material ||
                    !sign.font.material.mainTexture) continue;
                renderer.GetPropertyBlock(properties);
                properties.SetTexture(MainTexture, sign.font.material.mainTexture);
                renderer.SetPropertyBlock(properties);
            }
        }
    }
}
