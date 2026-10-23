using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// Puts the player's settings into effect: master volume, vsync and quality at startup and on every change;
    /// window mode and resolution only when the player changes them in Settings (Unity itself remembers the window
    /// between runs, and launch flags like -screen-width must win at startup). Lives on the persistent session root.
    /// Other settings are read where they are used (camera sensitivity, UI scale, effect volumes, screen shake).
    /// </summary>
    public sealed class PlayerSettingsApplier : MonoBehaviour
    {
        private FullScreenMode appliedMode;
        private int appliedWidth;
        private int appliedHeight;

        private void OnEnable()
        {
            PlayerSettings settings = PlayerSettingsStore.Current;
            appliedMode = settings.WindowMode;
            appliedWidth = settings.ResolutionWidth;
            appliedHeight = settings.ResolutionHeight;

            PlayerSettingsStore.Changed += Apply;
            ApplyAudioAndQuality(settings);
        }

        private void OnDisable() => PlayerSettingsStore.Changed -= Apply;

        private void Apply()
        {
            PlayerSettings settings = PlayerSettingsStore.Current;
            ApplyAudioAndQuality(settings);

            bool displayChanged = settings.WindowMode != appliedMode || settings.ResolutionWidth != appliedWidth ||
                                  settings.ResolutionHeight != appliedHeight;
            if (!displayChanged)
                return;

            appliedMode = settings.WindowMode;
            appliedWidth = settings.ResolutionWidth;
            appliedHeight = settings.ResolutionHeight;

            // The Editor's game view ignores these; builds honour them.
            if (Application.isEditor)
                return;
            int width = appliedWidth > 0 ? appliedWidth : Screen.currentResolution.width;
            int height = appliedHeight > 0 ? appliedHeight : Screen.currentResolution.height;
            Screen.SetResolution(width, height, appliedMode);
        }

        private static void ApplyAudioAndQuality(PlayerSettings settings)
        {
            AudioListener.volume = settings.MasterVolume;
            QualitySettings.vSyncCount = settings.VSync ? 1 : 0;
            // With VSync on the monitor decides (-1 = no cap of our own); unlimited also means no cap; otherwise cap at the chosen limit.
            Application.targetFrameRate = settings.VSync || settings.UnlimitedFps ? -1 : settings.FrameRateLimit;
            if (settings.QualityLevel >= 0 && settings.QualityLevel < QualitySettings.names.Length && QualitySettings.GetQualityLevel() != settings.QualityLevel)
                QualitySettings.SetQualityLevel(settings.QualityLevel, true);
        }
    }
}
