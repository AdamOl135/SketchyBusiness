using System;
using System.Collections.Generic;

namespace Scrubble.Game
{
    /// <summary>Supplies word choices to the match. Abstract so tests can use fixed words.</summary>
    public interface IWordSource
    {
        bool HasEnoughWords(int count, bool customOnly);
        IReadOnlyList<string> Pick(int count, bool customOnly);
        /// <summary>Forget which words were used (called when a new match starts).</summary>
        void ResetMatch();
    }

    /// <summary>
    /// Picks distinct words from the pack plus the host's custom words, avoiding repeats within a match.
    /// When the pool runs dry the used set for that pool is reset rather than failing.
    /// </summary>
    public sealed class WordPicker : IWordSource
    {
        private readonly Random random;
        private readonly HashSet<string> used = new(StringComparer.OrdinalIgnoreCase);
        private IReadOnlyList<string> packWords;
        private IReadOnlyList<string> customWords = Array.Empty<string>();

        public WordPicker(IReadOnlyList<string> packWords, Random random)
        {
            this.packWords = packWords ?? Array.Empty<string>();
            this.random = random;
        }

        public int CustomWordCount => customWords.Count;

        public void SetPackWords(IReadOnlyList<string> words) => packWords = words ?? Array.Empty<string>();

        public void SetCustomWords(IReadOnlyList<string> words) => customWords = words ?? Array.Empty<string>();

        public bool HasEnoughWords(int count, bool customOnly) => BuildPool(customOnly).Count >= count;

        public IReadOnlyList<string> Pick(int count, bool customOnly)
        {
            List<string> pool = BuildPool(customOnly);
            var available = pool.FindAll(word => !used.Contains(word));
            if (available.Count < count)
            {
                foreach (string word in pool)
                    used.Remove(word);
                available = pool;
            }

            var picks = new List<string>(count);
            var candidates = new List<string>(available);
            for (int i = 0; i < count && candidates.Count > 0; i++)
            {
                int index = random.Next(candidates.Count);
                picks.Add(candidates[index]);
                used.Add(candidates[index]);
                candidates.RemoveAt(index);
            }
            return picks;
        }

        public void ResetMatch() => used.Clear();

        private List<string> BuildPool(bool customOnly)
        {
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            var pool = new List<string>(customWords.Count + (customOnly ? 0 : packWords.Count));
            foreach (string word in customWords)
            {
                if (seen.Add(word))
                    pool.Add(word);
            }
            if (!customOnly)
            {
                foreach (string word in packWords)
                {
                    if (seen.Add(word))
                        pool.Add(word);
                }
            }
            return pool;
        }
    }
}
