using System.Collections.Generic;
using System.Text;

namespace Scrubble.Game
{
    /// <summary>
    /// What counts as a playable word, shared by shipped word packs and host custom words:
    /// 2-32 characters of letters (any script, accents allowed), digits, spaces, hyphens and apostrophes.
    /// </summary>
    public static class WordRules
    {
        public const int MinLength = 2;
        public const int MaxLength = 32;

        /// <summary>Trims and collapses inner whitespace. Returns null if the result is not a valid word.</summary>
        public static string Clean(string raw)
        {
            if (string.IsNullOrWhiteSpace(raw))
                return null;

            var builder = new StringBuilder(raw.Length);
            bool lastWasSpace = false;
            foreach (char c in raw.Trim())
            {
                if (char.IsWhiteSpace(c))
                {
                    if (!lastWasSpace)
                        builder.Append(' ');
                    lastWasSpace = true;
                    continue;
                }

                if (!char.IsLetterOrDigit(c) && c != '-' && c != '\'')
                    return null;

                builder.Append(c);
                lastWasSpace = false;
            }

            string word = builder.ToString();
            if (word.Length < MinLength || word.Length > MaxLength || TextNormalizer.Normalize(word).Length < MinLength)
                return null;
            return word;
        }

        /// <summary>Cleans, validates and de-duplicates (by normalized form) a sequence of candidate words.</summary>
        public static List<string> CleanAll(IEnumerable<string> candidates, int maxCount)
        {
            var words = new List<string>();
            var seen = new HashSet<string>();
            foreach (string candidate in candidates)
            {
                if (words.Count >= maxCount)
                    break;

                string word = Clean(candidate);
                if (word != null && seen.Add(TextNormalizer.Normalize(word)))
                    words.Add(word);
            }
            return words;
        }

        /// <summary>Parses a word-pack file: one word per line, '#' starts a comment line.</summary>
        public static List<string> ParseWordList(string text)
        {
            var lines = new List<string>();
            foreach (string line in (text ?? string.Empty).Split('\n'))
            {
                string trimmed = line.Trim();
                if (trimmed.Length > 0 && !trimmed.StartsWith("#"))
                    lines.Add(trimmed);
            }
            return CleanAll(lines, int.MaxValue);
        }

        /// <summary>Parses host-entered custom words separated by commas, semicolons or new lines.</summary>
        public static List<string> ParseCustomWords(string raw, int maxCount) =>
            CleanAll((raw ?? string.Empty).Split(',', ';', '\n', '\r'), maxCount);
    }
}
