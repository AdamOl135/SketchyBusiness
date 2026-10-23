using System;
using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// This player's own preferences (not the host's match rules). Plain fields so JsonUtility can save them;
    /// new fields must default to the behaviour players had before the field existed (missing fields in an older
    /// settings file keep these initial values).
    /// </summary>
    [Serializable]
    public sealed class PlayerSettings
    {
        // Audio (0..1 linear volume).
        public float MasterVolume = 1f;
        public float MusicVolume = 0.8f;
        public float EffectsVolume = 1f;
        public float UiVolume = 0.8f;

        // Controls.
        /// <summary>Multiplier on the camera's mouse look speed.</summary>
        public float MouseSensitivity = 1f;
        public bool InvertY;
        /// <summary>Multiplier on the camera's gamepad stick look speed.</summary>
        public float StickSensitivity = 1f;

        // Display.
        public FullScreenMode WindowMode = FullScreenMode.FullScreenWindow;
        /// <summary>0 = keep the current (native) resolution.</summary>
        public int ResolutionWidth;
        public int ResolutionHeight;
        /// <summary>On: the monitor's refresh rate sets the frame rate (the limit below is ignored).</summary>
        public bool VSync;
        /// <summary>Frame rate cap when VSync is off (30 to 240).</summary>
        public int FrameRateLimit = 60;
        /// <summary>No cap of our own when VSync is off (the limit above is ignored). Off by default: it runs the GPU flat out.</summary>
        public bool UnlimitedFps;
        /// <summary>First-person vertical field of view in degrees.</summary>
        public float FirstPersonFov = 75f;
        /// <summary>-1 = the project's default quality level.</summary>
        public int QualityLevel = -1;
        /// <summary>UI size multiplier (0.8 to 1.2).</summary>
        public float UiScale = 1f;

        /// <summary>Accessibility: camera shake from sabotage (off replaces it with a still screen-edge pulse).</summary>
        public bool ScreenShake = true;

        /// <summary>Shows the frames-per-second counter in the top-right corner.</summary>
        public bool ShowFps = true;

        /// <summary>Avatar colour and accessory (sent to the host when joining, changeable in the lobby).</summary>
        public PlayerAppearance Appearance;

        public PlayerSettings Clone() => (PlayerSettings)MemberwiseClone();

        /// <summary>Pulls every value into its allowed range (settings files can be edited by hand).</summary>
        public void Clamp()
        {
            MasterVolume = Mathf.Clamp01(MasterVolume);
            MusicVolume = Mathf.Clamp01(MusicVolume);
            EffectsVolume = Mathf.Clamp01(EffectsVolume);
            UiVolume = Mathf.Clamp01(UiVolume);
            MouseSensitivity = Mathf.Clamp(MouseSensitivity, 0.25f, 3f);
            StickSensitivity = Mathf.Clamp(StickSensitivity, 0.25f, 3f);
            UiScale = Mathf.Clamp(UiScale, 0.8f, 1.2f);
            FrameRateLimit = Mathf.Clamp(FrameRateLimit, 30, 240);
            FirstPersonFov = Mathf.Clamp(FirstPersonFov, 60f, 100f);
            if (!Enum.IsDefined(typeof(FullScreenMode), WindowMode))
                WindowMode = FullScreenMode.FullScreenWindow;
        }
    }
}
