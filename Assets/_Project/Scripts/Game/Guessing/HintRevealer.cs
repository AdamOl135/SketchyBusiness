using System;
using System.Collections.Generic;
using System.Text;

namespace Scrubble.Game
{
    /// <summary>
    /// Builds the "_ _ a _" hint mask and decides which letters are revealed when. Spaces, hyphens and
    /// apostrophes are always visible; at most half of the letters are ever revealed.
    /// </summary>
    public static class HintRevealer
    {
        public const char HiddenChar = '_';

        public static bool IsGuessable(char c) => char.IsLetterOrDigit(c);

        public static string CreateMask(string word)
        {
            var builder = new StringBuilder(word.Length);
            foreach (char c in word)
                builder.Append(IsGuessable(c) ? HiddenChar : c);
            return builder.ToString();
        }

        /// <summary>Random letter positions to reveal, in reveal order.</summary>
        public static int[] PickRevealPositions(string word, int hintCount, Random random)
        {
            var candidates = new List<int>();
            for (int i = 0; i < word.Length; i++)
            {
                if (IsGuessable(word[i]))
                    candidates.Add(i);
            }

            int count = Math.Max(0, Math.Min(hintCount, candidates.Count / 2));
            var positions = new int[count];
            for (int i = 0; i < count; i++)
            {
                int pick = random.Next(i, candidates.Count);
                (candidates[i], candidates[pick]) = (candidates[pick], candidates[i]);
                positions[i] = candidates[i];
            }
            return positions;
        }

        /// <summary>Reveal times spread evenly through the drawing phase (never at its very start or end).</summary>
        public static double[] RevealTimes(double drawStart, double drawDuration, int count)
        {
            var times = new double[count];
            for (int i = 0; i < count; i++)
                times[i] = drawStart + drawDuration * (i + 1) / (count + 1);
            return times;
        }

        public static string Reveal(string mask, string word, int position)
        {
            char[] chars = mask.ToCharArray();
            chars[position] = word[position];
            return new string(chars);
        }

        /// <summary>Display form with spaces between characters: "_ _ a _".</summary>
        public static string Spaced(string mask)
        {
            var builder = new StringBuilder(mask.Length * 2);
            for (int i = 0; i < mask.Length; i++)
            {
                if (i > 0)
                    builder.Append(mask[i] == ' ' || mask[i - 1] == ' ' ? "  " : " ");
                builder.Append(mask[i] == ' ' ? ' ' : mask[i]);
            }
            return builder.ToString();
        }
    }
}
