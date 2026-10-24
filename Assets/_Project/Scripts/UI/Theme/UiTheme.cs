using System;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>Named colour roles; UI elements refer to a role, not a colour.</summary>
    public enum ThemeColor
    {
        Background,
        Panel,
        /// <summary>Gameplay HUD panels (player list, toolbar): see-through so the theater stays visible.</summary>
        HudPanel,
        /// <summary>Chat while not typing (more see-through than other HUD panels).</summary>
        HudPanelIdle,
        Overlay,
        Button,
        ButtonText,
        Text,
        MutedText,
        Accent,
        Warning,
        Dim
    }

    /// <summary>
    /// The look of the whole UI in one asset. Colours and the font apply live through <see cref="Themed"/> components
    /// (edit the asset and the UI updates, even in Play Mode). The HUD measurements are used when the scenes are
    /// generated (Tools > Scrubble > Build Scenes).
    /// </summary>
    [CreateAssetMenu(menuName = "Scrubble/UI Theme", fileName = "UiTheme")]
    public sealed class UiTheme : ScriptableObject
    {
        [Header("Colours")]
        [SerializeField] private Color background = new(0.12f, 0.13f, 0.19f);
        [SerializeField] private Color panel = new(0.18f, 0.2f, 0.28f);
        [SerializeField] private Color hudPanel = new(0.16f, 0.18f, 0.26f, 0.78f);
        [SerializeField] private Color hudPanelIdle = new(0.16f, 0.18f, 0.26f, 0.4f);
        [SerializeField] private Color overlay = new(0.14f, 0.16f, 0.23f, 1f);
        [SerializeField] private Color button = new(0.92f, 0.93f, 0.97f);
        [SerializeField] private Color buttonText = new(0.1f, 0.1f, 0.15f);
        [SerializeField] private Color text = Color.white;
        [SerializeField] private Color mutedText = new(1f, 1f, 1f, 0.7f);
        [SerializeField] private Color accent = new(0.35f, 0.75f, 0.45f);
        [SerializeField] private Color warning = new(1f, 0.75f, 0.35f);
        [SerializeField] private Color dim = new(0f, 0f, 0f, 0.6f);

        [Header("Font")]
        [Tooltip("Leave empty for the TextMeshPro default font.")]
        [SerializeField] private TMP_FontAsset font;

        [Header("Gameplay HUD layout (1920x1080 reference; applied on Build Scenes)")]
        [SerializeField] private float margin = 12f;
        [SerializeField] private float topBarHeight = 56f;
        [SerializeField] private float playerListWidth = 250f;
        [SerializeField] private float playerRowHeight = 40f;
        [SerializeField] private float chatWidth = 340f;
        [Tooltip("Chat height as a fraction of the screen height (it sits in the bottom-right corner).")]
        [Range(0.2f, 1f)]
        [SerializeField] private float chatHeightFraction = 0.275f;
        [SerializeField] private float toolbarHeight = 84f;
        [SerializeField] private Vector2 bannerSize = new(640f, 320f);

        /// <summary>Raised when the asset is edited in the inspector, so themed elements refresh.</summary>
        public event Action Changed;

        public TMP_FontAsset Font => font;
        public float Margin => margin;
        public float TopBarHeight => topBarHeight;
        public float PlayerListWidth => playerListWidth;
        public float PlayerRowHeight => playerRowHeight;
        public float ChatWidth => chatWidth;
        public float ChatHeightFraction => chatHeightFraction;
        public float ToolbarHeight => toolbarHeight;
        public Vector2 BannerSize => bannerSize;

        public Color Get(ThemeColor role) => role switch
        {
            ThemeColor.Background => background,
            ThemeColor.Panel => panel,
            ThemeColor.HudPanel => hudPanel,
            ThemeColor.HudPanelIdle => hudPanelIdle,
            ThemeColor.Overlay => overlay,
            ThemeColor.Button => button,
            ThemeColor.ButtonText => buttonText,
            ThemeColor.Text => text,
            ThemeColor.MutedText => mutedText,
            ThemeColor.Accent => accent,
            ThemeColor.Warning => warning,
            _ => dim
        };

        private void OnValidate() => Changed?.Invoke();
    }
}
