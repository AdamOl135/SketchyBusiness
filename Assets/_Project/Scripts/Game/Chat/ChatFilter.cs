using System.Collections.Generic;
using System.Text;

namespace Scrubble.Game
{
    /// <summary>
    /// Masks banned words with asterisks. Runs on the host (no server). Matching is per whole word, so
    /// innocent words that merely contain a banned one are left alone, and it sees through common
    /// substitutions (0→o, 1→i, 3→e, 4→a, 5→s, 7→t, @→a, $→s) and stretched letters ("baaad").
    /// </summary>
    public sealed class ChatFilter
    {
        private readonly HashSet<string> banned = new();
        private readonly HashSet<string> bannedCollapsed = new();

        public ChatFilter(IEnumerable<string> bannedWords)
        {
            foreach (string word in bannedWords)
            {
                string canonical = Canonical(word.Trim());
                if (canonical.Length < 2)
                    continue;
                banned.Add(canonical);
                bannedCollapsed.Add(CollapseRepeats(canonical));
            }
        }

        public int Count => banned.Count;

        /// <summary>Builds a filter from a list file: one word per line, '#' starts a comment.</summary>
        public static ChatFilter FromListText(string text)
        {
            var words = new List<string>();
            foreach (string line in (text ?? string.Empty).Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length > 0 && !trimmed.StartsWith("#"))
                    words.Add(trimmed);
            }
            return new ChatFilter(words);
        }

        public string Filter(string text)
        {
            if (string.IsNullOrEmpty(text) || banned.Count == 0)
                return text;

            char[] output = text.ToCharArray();
            int i = 0;
            while (i < text.Length)
            {
                if (!IsWordChar(text[i]))
                {
                    i++;
                    continue;
                }

                int start = i;
                while (i < text.Length && IsWordChar(text[i]))
                    i++;

                if (IsBanned(text.Substring(start, i - start)))
                {
                    for (int k = start; k < i; k++)
                        output[k] = '*';
                }
            }
            return new string(output);
        }

        private bool IsBanned(string token)
        {
            string canonical = Canonical(token);
            if (canonical.Length == 0)
                return false;
            if (banned.Contains(canonical))
                return true;

            // Only treat a collapsed match as banned if the token was actually stretched,
            // so a short innocent word is not caught by a banned word with a double letter.
            string collapsed = CollapseRepeats(canonical);
            return collapsed.Length < canonical.Length && bannedCollapsed.Contains(collapsed);
        }

        private static bool IsWordChar(char c) => char.IsLetterOrDigit(c) || c == '@' || c == '$';

        private static string Canonical(string token)
        {
            var builder = new StringBuilder(token.Length);
            foreach (char c in token)
            {
                char mapped = c switch
                {
                    '0' => 'o',
                    '1' => 'i',
                    '3' => 'e',
                    '4' => 'a',
                    '5' => 's',
                    '7' => 't',
                    '@' => 'a',
                    '$' => 's',
                    _ => c
                };
                builder.Append(mapped);
            }
            return TextNormalizer.Normalize(builder.ToString());
        }

        private static string CollapseRepeats(string text)
        {
            var builder = new StringBuilder(text.Length);
            foreach (char c in text)
            {
                if (builder.Length == 0 || builder[builder.Length - 1] != c)
                    builder.Append(c);
            }
            return builder.ToString();
        }
    }
}
