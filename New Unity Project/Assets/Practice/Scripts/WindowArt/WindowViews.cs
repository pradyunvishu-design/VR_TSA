using UnityEngine;
using UnityEngine.Rendering;

namespace First180.Practice
{
    /// <summary>Shared gallery materials for the five 2.12 × 1.06 metre window panes.</summary>
    public static class WindowViews
    {
        static readonly string[] Locations =
            { "Switchback", "RelayHall", "ParcelExchange", "Fabrication", "NorthRidge" };

        const string ShaderName = "PULSE/Gallery/Venue window";
        const string Motion = "_Parallax";

        /// <summary>Returns null for an unrecognized venue or an incomplete installation.</summary>
        public static Material Load(int sceneId)
        {
            if ((uint)sceneId >= (uint)Locations.Length) return null;
            return TryView(Locations[sceneId], out var view, out _) ? view : null;
        }

        /// <summary>Preflight works in a graphics-free import process, too.</summary>
        public static bool ValidatePack(out string problem)
        {
            foreach (var location in Locations)
                if (!TryView(location, out _, out problem)) return false;
            problem = string.Empty;
            return true;
        }

        static bool TryView(string location, out Material view, out string problem)
        {
            view = Resources.Load<Material>("WindowArt/" + location);
            if (!view || view.name != location)
                problem = "Missing window material for " + location;
            else if (!view.shader || view.shader.name != ShaderName ||
                     (SystemInfo.graphicsDeviceType != GraphicsDeviceType.Null && !view.shader.isSupported))
                problem = "Missing or unsupported window shader for " + location;
            else if (!view.HasProperty("_MainTex") || !view.HasProperty("_Front") ||
                     !view.HasProperty("_Depth") || !view.HasProperty(Motion))
                problem = "Incomplete window shader for " + location;
            else if (!ValidLayer(view.GetTexture("_MainTex"), location + " Room") ||
                     !ValidLayer(view.GetTexture("_Front"), location + " Detail"))
                problem = "Invalid 2:1 room or detail texture for " + location;
            else
            {
                var depth = view.GetVector("_Depth");
                if (depth.x > 0 && depth.x < depth.y && depth.y <= .06f &&
                    depth.z > 0 && depth.w > depth.z + .1f && depth.w < .72f &&
                    view.GetFloat(Motion) >= 0 && view.GetFloat(Motion) <= 1)
                {
                    problem = string.Empty;
                    return true;
                }
                problem = "Invalid gallery window depth settings for " + location;
            }
            return false;
        }

        static bool ValidLayer(Texture texture, string key) =>
            texture is Texture2D sheet && sheet && sheet.name == key &&
            sheet.width == 2 * sheet.height && sheet.mipmapCount > 1 &&
            sheet.wrapModeU == TextureWrapMode.Clamp && sheet.wrapModeV == TextureWrapMode.Clamp;

        /// <summary>Call on bind or when the comfort preference changes. Never mutate a shared material.</summary>
        public static void SetReducedMotion(Renderer window, bool reduced)
        {
            if (!window || !window.sharedMaterial || !window.sharedMaterial.HasProperty(Motion)) return;
            var settings = new MaterialPropertyBlock();
            window.GetPropertyBlock(settings);
            settings.SetFloat(Motion, reduced ? 0f : 1f);
            window.SetPropertyBlock(settings);
        }
    }
}
