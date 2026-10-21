using System;

namespace Scrubble.Core
{
    /// <summary>
    /// This player's own preferences (not the host's match rules). Plain fields so JsonUtility can save them;
    /// new fields must default to the behaviour players had before the field existed.
    /// </summary>
    [Serializable]
    public sealed class PlayerSettings
    {
        /// <summary>Accessibility: camera shake from sabotage (off replaces it with a still screen-edge pulse).</summary>
        public bool ScreenShake = true;

        public PlayerSettings Clone() => (PlayerSettings)MemberwiseClone();
    }
}
