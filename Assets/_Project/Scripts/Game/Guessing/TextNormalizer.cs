using System;
using System.Globalization;
using System.Text;

namespace Scrubble.Game
{
    /// <summary>
    /// Canonical form for comparing guesses with words: lowercase, accents removed, and only letters and
    /// digits kept ("Ice-Cream", "ice cream" and "icecream" all match). Culture-invariant.
    /// </summary>
    public static class TextNormalizer
    {
        public static string Normalize(string text)
        {
            if (string.IsNullOrEmpty(text))
                return string.Empty;

            string decomposed = text.Normalize(NormalizationForm.FormD);
            var builder = new StringBuilder(decomposed.Length);
            foreach (char c in decomposed)
            {
                if (CharUnicodeInfo.GetUnicodeCategory(c) == UnicodeCategory.NonSpacingMark)
                    continue;
                if (char.IsLetterOrDigit(c))
                    builder.Append(char.ToLowerInvariant(c));
            }
            return builder.ToString();
        }

        /// <summary>
        /// Optimal string alignment distance (insert, delete, substitute, swap neighbours), stopping early
        /// once it exceeds <paramref name="limit"/>; returns limit + 1 in that case.
        /// </summary>
        public static int EditDistance(string a, string b, int limit)
        {
            if (Math.Abs(a.Length - b.Length) > limit)
                return limit + 1;

            var previousPrevious = new int[b.Length + 1];
            var previous = new int[b.Length + 1];
            var current = new int[b.Length + 1];
            for (int j = 0; j <= b.Length; j++)
                previous[j] = j;

            for (int i = 1; i <= a.Length; i++)
            {
                current[0] = i;
                int rowMinimum = current[0];
                for (int j = 1; j <= b.Length; j++)
                {
                    int cost = a[i - 1] == b[j - 1] ? 0 : 1;
                    int value = Math.Min(Math.Min(previous[j] + 1, current[j - 1] + 1), previous[j - 1] + cost);
                    if (i > 1 && j > 1 && a[i - 1] == b[j - 2] && a[i - 2] == b[j - 1])
                        value = Math.Min(value, previousPrevious[j - 2] + 1);
                    current[j] = value;
                    rowMinimum = Math.Min(rowMinimum, value);
                }

                if (rowMinimum > limit)
                    return limit + 1;

                (previousPrevious, previous, current) = (previous, current, previousPrevious);
            }

            return Math.Min(previous[b.Length], limit + 1);
        }
    }
}
