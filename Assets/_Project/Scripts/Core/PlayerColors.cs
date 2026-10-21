using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>A stable color per player, shared by avatars, name tags, the player list and chat.</summary>
    public static class PlayerColors
    {
        private static readonly Color32[] Palette =
        {
            new(231, 76, 60, 255), new(52, 152, 219, 255), new(46, 204, 113, 255), new(155, 89, 182, 255),
            new(241, 196, 15, 255), new(230, 126, 34, 255), new(26, 188, 156, 255), new(236, 112, 160, 255)
        };

        /// <summary>The default colours, also offered as quick presets in the colour picker.</summary>
        public static System.Collections.Generic.IReadOnlyList<Color32> Presets => Palette;

        public static Color For(PlayerId player) => Palette[(int)(player.Value % (ulong)Palette.Length)];

        public static string HexFor(PlayerId player) => ColorUtility.ToHtmlStringRGB(For(player));

        /// <summary>
        /// The same hue, lifted towards white when it is too dark to read as text on the dark UI (names in chat,
        /// name tags). Bodies and swatches keep the exact colour.
        /// </summary>
        public static Color Readable(Color color)
        {
            float luminance = 0.2126f * color.r + 0.7152f * color.g + 0.0722f * color.b;
            const float minimum = 0.35f;
            return luminance >= minimum ? color : Color.Lerp(color, Color.white, (minimum - luminance) / minimum * 0.8f);
        }
    }
}
