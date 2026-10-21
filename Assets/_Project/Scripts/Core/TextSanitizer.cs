using System.Text;

namespace Scrubble.Core
{
    /// <summary>
    /// Cleans untrusted player-supplied text (names now, chat/guesses later) before it is stored or displayed.
    /// Runs locally on the host, so it needs no server.
    /// </summary>
    public static class TextSanitizer
    {
        /// <summary>
        /// Strips control characters and rich-text tag delimiters (prevents TextMeshPro tag injection),
        /// collapses whitespace runs, trims, and clamps to <paramref name="maxLength"/> UTF-16 chars
        /// without splitting a surrogate pair. Returns <paramref name="fallback"/> if nothing is left.
        /// </summary>
        public static string SanitizeDisplayName(string raw, int maxLength, string fallback) =>
            Sanitize(raw, maxLength, fallback);

        /// <summary>Same rules as names; returns an empty string when nothing printable is left.</summary>
        public static string SanitizeChat(string raw, int maxLength) => Sanitize(raw, maxLength, string.Empty);

        private static string Sanitize(string raw, int maxLength, string fallback)
        {
            if (string.IsNullOrEmpty(raw) || maxLength <= 0)
                return fallback;

            var builder = new StringBuilder(raw.Length);
            bool lastWasSpace = true; // Swallows leading whitespace.

            foreach (char c in raw)
            {
                if (char.IsControl(c) || c == '<' || c == '>')
                    continue;

                if (char.IsWhiteSpace(c))
                {
                    if (!lastWasSpace)
                        builder.Append(' ');
                    lastWasSpace = true;
                    continue;
                }

                builder.Append(c);
                lastWasSpace = false;
            }

            string result = builder.ToString().TrimEnd();

            if (result.Length > maxLength)
            {
                int cut = maxLength;
                if (char.IsHighSurrogate(result[cut - 1]))
                    cut--;
                result = result.Substring(0, cut).TrimEnd();
            }

            return result.Length == 0 ? fallback : result;
        }
    }
}
