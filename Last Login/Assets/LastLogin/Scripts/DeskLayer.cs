using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace LastLogin
{
    /// Ren's desk things (the monitor, the PC case, the lamp, the pen mug, the headset, her
    /// laptop...) sit on their own rendering layer instead of the default one, so his monitor's
    /// glow can leave them out of its shadows: the glow hangs in front of the screen, and the
    /// monitor and the lamp threw a hard, magnified silhouette over the corkboard and the wall
    /// (user: "black solid shadow"). Every other light lights them and is shadowed by them as
    /// before -- lights made later (snapshot torches, the sparks) call Lights() too.
    public static class DeskLayer
    {
        public const uint Bit = 1u << 6;

        /// A light that lights the default layer lights the desk's layer too.
        public static void Lights(Light l)
        {
            var ad = l.GetUniversalAdditionalLightData();
            uint m = ad.renderingLayers;
            if ((m & 1u) != 0u && (m & Bit) == 0u) ad.renderingLayers = m | Bit;
        }

        /// This light lights the desk's things but they cast no shadow from it.
        public static void Unshadowed(Light l)
        {
            Lights(l);
            var ad = l.GetUniversalAdditionalLightData();
            ad.shadowRenderingLayers = (uint)ad.renderingLayers & ~Bit;
            ad.customShadowLayers = true;
        }
    }
}
