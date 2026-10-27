using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>The pages of the Settings screen, in the order of its page list.</summary>
    public enum SettingsPage
    {
        Graphics = 0,
        Audio = 1,
        Controls = 2,
        Gameplay = 3
    }

    /// <summary>
    /// Pure rules of the Settings screen (unit-testable): switching pages, what a page's reset button resets, and how the single
    /// Max FPS slider stands for both the frame rate limit and "unlimited".
    /// </summary>
    public static class SettingsPages
    {
        public const int Count = 4;

        /// <summary>The page <paramref name="steps"/> pages on from <paramref name="current"/> (LB/RB, Q/E), wrapping round.</summary>
        public static SettingsPage Step(SettingsPage current, int steps)
        {
            int next = ((int)current + steps) % Count;
            return (SettingsPage)(next < 0 ? next + Count : next);
        }

        /// <summary>
        /// A copy of <paramref name="settings"/> with only the settings of <paramref name="page"/> put back to their defaults. The avatar
        /// look and the settings of other pages are untouched.
        /// </summary>
        public static PlayerSettings Reset(PlayerSettings settings, SettingsPage page)
        {
            PlayerSettings result = settings.Clone();
            var defaults = new PlayerSettings();
            switch (page)
            {
                case SettingsPage.Graphics:
                    result.WindowMode = defaults.WindowMode;
                    result.ResolutionWidth = defaults.ResolutionWidth;
                    result.ResolutionHeight = defaults.ResolutionHeight;
                    result.VSync = defaults.VSync;
                    result.FrameRateLimit = defaults.FrameRateLimit;
                    result.UnlimitedFps = defaults.UnlimitedFps;
                    result.UiScale = defaults.UiScale;
                    result.ShowFps = defaults.ShowFps;
                    result.QualityLevel = defaults.QualityLevel;
                    result.Brightness = defaults.Brightness;
                    result.ShadowQuality = defaults.ShadowQuality;
                    result.AntiAliasing = defaults.AntiAliasing;
                    result.RenderScale = defaults.RenderScale;
                    break;
                case SettingsPage.Audio:
                    result.MasterVolume = defaults.MasterVolume;
                    result.MusicVolume = defaults.MusicVolume;
                    result.EffectsVolume = defaults.EffectsVolume;
                    result.UiVolume = defaults.UiVolume;
                    break;
                case SettingsPage.Controls:
                    result.MouseSensitivity = defaults.MouseSensitivity;
                    result.StickSensitivity = defaults.StickSensitivity;
                    result.InvertY = defaults.InvertY;
                    break;
                case SettingsPage.Gameplay:
                    result.ScreenShake = defaults.ScreenShake;
                    result.FirstPersonFov = defaults.FirstPersonFov;
                    break;
            }
            return result;
        }

        // ---------- Max FPS: one slider for the limit and "unlimited" ----------

        public const int MinFps = 30;
        public const int MaxFps = 240;
        /// <summary>The slider's last position, one step past the highest limit, stands for no limit at all.</summary>
        public const int UnlimitedPosition = MaxFps + 10;

        /// <summary>The slider position showing these settings.</summary>
        public static int MaxFpsPosition(PlayerSettings settings) =>
            settings.UnlimitedFps ? UnlimitedPosition : Mathf.Clamp(settings.FrameRateLimit, MinFps, MaxFps);

        /// <summary>Puts a slider position into the settings: the unlimited end sets Unlimited, anything else a limit.</summary>
        public static void SetMaxFpsPosition(PlayerSettings settings, int position)
        {
            bool unlimited = position >= UnlimitedPosition;
            settings.UnlimitedFps = unlimited;
            if (!unlimited)
                settings.FrameRateLimit = Mathf.Clamp(position, MinFps, MaxFps);
        }

        /// <summary>The slider is greyed out when the monitor decides the frame rate (VSync on).</summary>
        public static bool MaxFpsAdjustable(PlayerSettings settings) => !settings.VSync;
    }
}
