using Scrubble.Core;
using Scrubble.Networking;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>Name lookup and a stable per-player color, shared by the player list, chat and avatars.</summary>
    public static class PlayerVisuals
    {
        private static readonly Color32[] Palette =
        {
            new(231, 76, 60, 255), new(52, 152, 219, 255), new(46, 204, 113, 255), new(155, 89, 182, 255),
            new(241, 196, 15, 255), new(230, 126, 34, 255), new(26, 188, 156, 255), new(236, 112, 160, 255)
        };

        public static Color ColorFor(PlayerId player) => Palette[(int)(player.Value % (ulong)Palette.Length)];

        public static string ColorHexFor(PlayerId player) => ColorUtility.ToHtmlStringRGB(ColorFor(player));

        public static string NameOf(PlayerId player)
        {
            SessionServices services = SessionServices.Instance;
            if (services != null && services.Session.TryGetPlayer(player, out SessionPlayer sessionPlayer))
                return TextSanitizer.SanitizeDisplayName(sessionPlayer.DisplayName, 32, "?");
            return "?";
        }

        /// <summary>One or two initials for the placeholder avatar.</summary>
        public static string InitialsOf(string displayName)
        {
            if (string.IsNullOrWhiteSpace(displayName))
                return "?";

            string[] parts = displayName.Trim().Split(' ');
            string initials = parts[0].Substring(0, 1);
            if (parts.Length > 1 && parts[parts.Length - 1].Length > 0)
                initials += parts[parts.Length - 1].Substring(0, 1);
            return initials.ToUpperInvariant();
        }
    }
}
