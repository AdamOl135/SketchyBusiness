using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// The look of the Settings screen and its reusable controls (stepper, switch, bar slider): colours and sizes in one asset.
    /// Colours are read live by the controls (selected page, switch state, greyed-out rows); sizes are used when the scenes are generated
    /// (Tools > Scrubble > Build Scenes). Kept apart from the game-wide <see cref="UiTheme"/> on purpose: the other screens get this look
    /// in their own passes.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrubble/Settings Style", fileName = "SettingsStyle")]
    public sealed class SettingsStyle : ScriptableObject
    {
        [Header("Colours")]
        [Tooltip("Covers the game behind the screen.")]
        public Color dim = new(0.1f, 0.04f, 0.03f, 0.94f);
        [Tooltip("The panel the opened page sits on.")]
        public Color panel = new(0.26f, 0.14f, 0.11f, 0.97f);
        public Color panelBorder = new(0.48f, 0.26f, 0.18f, 1f);
        public Color rowA = new(0.32f, 0.19f, 0.16f, 1f);
        public Color rowB = new(0.29f, 0.16f, 0.13f, 1f);
        [Tooltip("Behind steppers, switches and slider bars.")]
        public Color controlBack = new(0.16f, 0.08f, 0.07f, 1f);
        [Tooltip("Selected page, switch position, slider fill, arrows, titles.")]
        public Color accent = new(1f, 0.71f, 0.23f, 1f);
        [Tooltip("Text on top of the accent colour.")]
        public Color onAccent = new(0.23f, 0.11f, 0.05f, 1f);
        public Color text = new(1f, 0.91f, 0.78f, 1f);
        public Color mutedText = new(0.79f, 0.66f, 0.54f, 1f);
        [Tooltip("The glow behind the control the mouse is over or the gamepad has selected.")]
        public Color focus = new(1f, 0.93f, 0.68f, 1f);
        [Range(0.2f, 1f)]
        public float greyedOutAlpha = 0.45f;

        [Header("Sizes (1920x1080 reference)")]
        public float titleFontSize = 64f;
        public float pageFontSize = 44f;
        public float pageTitleFontSize = 50f;
        public float rowFontSize = 28f;
        public float helpFontSize = 24f;
        public float hintFontSize = 22f;
        public float rowHeight = 64f;
        public float controlWidth = 520f;
    }
}
