using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>The quality presets of the Graphics page. Custom means the three options below do not match a preset.</summary>
    public enum GraphicsPreset
    {
        Low = 0,
        Medium = 1,
        High = 2,
        Custom = 3
    }

    /// <summary>What a shadow quality level stands for in the render pipeline.</summary>
    public readonly struct ShadowProfile
    {
        public readonly int Resolution;
        public readonly float Distance;
        public readonly int Cascades;

        public ShadowProfile(int resolution, float distance, int cascades)
        {
            Resolution = resolution;
            Distance = distance;
            Cascades = cascades;
        }
    }

    /// <summary>
    /// Pure rules of the Graphics page's quality options (unit-testable): the presets and what they set, which preset the current
    /// options amount to, what each shadow quality and anti-aliasing choice means for the render pipeline, and the brightness curve.
    /// </summary>
    public static class GraphicsPresets
    {
        public const int ShadowLow = 0;
        public const int ShadowMedium = 1;
        public const int ShadowHigh = 2;

        public const int AntiAliasingOff = 0;
        public const int AntiAliasingFxaa = 1;
        public const int AntiAliasingMsaa2 = 2;
        public const int AntiAliasingMsaa4 = 3;

        public const float MinRenderScale = 0.5f;
        public const float MaxRenderScale = 1.25f;
        public const float MinBrightness = 0.5f;
        public const float MaxBrightness = 1.5f;

        /// <summary>
        /// Shadow map size, distance and cascade count per level. High is what the game shipped with (so nothing changes for anyone who
        /// does not touch the option).
        /// </summary>
        public static ShadowProfile ShadowProfileFor(int quality) => Mathf.Clamp(quality, ShadowLow, ShadowHigh) switch
        {
            ShadowLow => new ShadowProfile(1024, 25f, 2),
            ShadowMedium => new ShadowProfile(2048, 35f, 2),
            _ => new ShadowProfile(2048, 45f, 3)
        };

        /// <summary>MSAA sample count for an anti-aliasing choice (1 = none: FXAA and Off use no MSAA).</summary>
        public static int MsaaSamples(int antiAliasing) => antiAliasing switch
        {
            AntiAliasingMsaa2 => 2,
            AntiAliasingMsaa4 => 4,
            _ => 1
        };

        public static bool UsesFxaa(int antiAliasing) => antiAliasing == AntiAliasingFxaa;

        /// <summary>Puts a preset's shadow quality, anti-aliasing and render scale into the settings (Custom changes nothing).</summary>
        public static void Apply(PlayerSettings settings, GraphicsPreset preset)
        {
            switch (preset)
            {
                case GraphicsPreset.Low:
                    Set(settings, ShadowLow, AntiAliasingOff, 0.75f);
                    break;
                case GraphicsPreset.Medium:
                    Set(settings, ShadowMedium, AntiAliasingFxaa, 1f);
                    break;
                case GraphicsPreset.High:
                    Set(settings, ShadowHigh, AntiAliasingMsaa2, 1f);
                    break;
            }
        }

        /// <summary>The preset the settings amount to, or Custom.</summary>
        public static GraphicsPreset Detect(PlayerSettings settings)
        {
            foreach (GraphicsPreset preset in new[] { GraphicsPreset.Low, GraphicsPreset.Medium, GraphicsPreset.High })
            {
                var probe = new PlayerSettings();
                Apply(probe, preset);
                if (probe.ShadowQuality == settings.ShadowQuality && probe.AntiAliasing == settings.AntiAliasing &&
                    Mathf.Abs(probe.RenderScale - settings.RenderScale) < 0.005f)
                    return preset;
            }
            return GraphicsPreset.Custom;
        }

        /// <summary>
        /// The brightness setting (0.5 to 1.5, 1 = as made) as the "gamma" value of the colour grading: 0 changes nothing, positive lifts
        /// the mid-tones (dark scenes and dark monitors), negative darkens them. Highlights and blacks stay put.
        /// </summary>
        public static float BrightnessToGamma(float brightness) => (Mathf.Clamp(brightness, MinBrightness, MaxBrightness) - 1f) * 0.6f;

        private static void Set(PlayerSettings settings, int shadows, int antiAliasing, float renderScale)
        {
            settings.ShadowQuality = shadows;
            settings.AntiAliasing = antiAliasing;
            settings.RenderScale = renderScale;
        }
    }
}
