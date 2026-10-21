using System;
using System.Globalization;
using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// How a player looks: any 24-bit RGB colour (or the default palette colour for their id) and one accessory
    /// (0 = none, otherwise an index into the <see cref="AccessoryCatalog"/>, starting at 1). Plain fields so it can be
    /// saved with JsonUtility and sent over the network.
    /// </summary>
    [Serializable]
    public struct PlayerAppearance : IEquatable<PlayerAppearance>
    {
        /// <summary>0xRRGGBB. Only used when <see cref="HasColor"/> is set.</summary>
        public uint ColorRgb;
        /// <summary>False = use the stable default colour for the player's id.</summary>
        public bool HasColor;
        public byte Accessory;

        public PlayerAppearance(Color32 color, byte accessory)
        {
            ColorRgb = Pack(color);
            HasColor = true;
            Accessory = accessory;
        }

        /// <summary>The colour to show for <paramref name="player"/>.</summary>
        public Color ColorFor(PlayerId player) => HasColor ? (Color)Unpack(ColorRgb) : PlayerColors.For(player);

        public static uint Pack(Color32 color) => ((uint)color.r << 16) | ((uint)color.g << 8) | color.b;

        public static Color32 Unpack(uint rgb) => new((byte)(rgb >> 16), (byte)(rgb >> 8), (byte)rgb, 255);

        public static string ToHex(uint rgb) => (rgb & 0xFFFFFF).ToString("X6", CultureInfo.InvariantCulture);

        /// <summary>Accepts "RRGGBB" or "#RRGGBB" (any case).</summary>
        public static bool TryParseHex(string text, out uint rgb)
        {
            rgb = 0;
            if (string.IsNullOrWhiteSpace(text))
                return false;

            string hex = text.Trim();
            if (hex.StartsWith("#", StringComparison.Ordinal))
                hex = hex.Substring(1);
            return hex.Length == 6 && uint.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out rgb);
        }

        public bool Equals(PlayerAppearance other) =>
            HasColor == other.HasColor && Accessory == other.Accessory && (!HasColor || ColorRgb == other.ColorRgb);

        public override bool Equals(object obj) => obj is PlayerAppearance other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(ColorRgb, HasColor, Accessory);
    }
}
