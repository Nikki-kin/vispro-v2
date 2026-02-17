using UnityEngine;

namespace Thermal
{
    public static class ThermalLUTGenerator
    {
        // Thermal-like gradient (blue -> cyan -> green -> yellow -> red -> white)
        public static Gradient DefaultThermalGradient()
        {
            var g = new Gradient();
            g.SetKeys(
                new[]
                {
                    new GradientColorKey(new Color(0.02f, 0.05f, 0.20f), 0.00f),
                    new GradientColorKey(new Color(0.00f, 0.80f, 1.00f), 0.20f),
                    new GradientColorKey(new Color(0.10f, 1.00f, 0.10f), 0.45f),
                    new GradientColorKey(new Color(1.00f, 0.95f, 0.10f), 0.65f),
                    new GradientColorKey(new Color(1.00f, 0.20f, 0.10f), 0.85f),
                    new GradientColorKey(Color.white, 1.00f),
                },
                new[]
                {
                    new GradientAlphaKey(1f, 0f),
                    new GradientAlphaKey(1f, 1f),
                }
            );
            return g;
        }

        // Creates a 1D LUT texture (width x 1). No file needed on disk.
        public static Texture2D CreateLUT(Gradient gradient, int width = 256)
        {
            var tex = new Texture2D(width, 1, TextureFormat.RGBA32, false, true);
            tex.wrapMode = TextureWrapMode.Clamp;
            tex.filterMode = FilterMode.Bilinear;
            tex.name = "ThermalLUT_Runtime";

            for (int x = 0; x < width; x++)
            {
                float t = x / (width - 1f);
                Color c = gradient.Evaluate(t);
                tex.SetPixel(x, 0, c);
            }

            tex.Apply(false, true);
            return tex;
        }
    }
}
