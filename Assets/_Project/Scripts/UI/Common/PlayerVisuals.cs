using Scrubble.Core;
using Scrubble.Networking;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>Name lookup and a stable per-player color, shared by the player list, chat and avatars.</summary>
    public static class PlayerVisuals
    {
        public static Color ColorFor(PlayerId player) => PlayerColors.For(player);

        public static string ColorHexFor(PlayerId player) => PlayerColors.HexFor(player);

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
