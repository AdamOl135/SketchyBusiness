namespace Scrubble.Game
{
    public enum GuessResult : byte
    {
        /// <summary>The sender is not a guesser right now (drawer, wrong phase, not a player).</summary>
        NotAGuess,
        AlreadyGuessed,
        Wrong,
        /// <summary>One edit away from the word ("close!").</summary>
        Close,
        Correct
    }

    /// <summary>Compares guesses with the secret word and detects messages that would give it away.</summary>
    public static class GuessEvaluator
    {
        /// <summary>Words shorter than this never get a "close" hint (too easy to brute-force).</summary>
        public const int MinCloseLength = 3;

        public static GuessResult Evaluate(string guess, string word)
        {
            string normalizedGuess = TextNormalizer.Normalize(guess);
            string normalizedWord = TextNormalizer.Normalize(word);

            if (normalizedGuess.Length == 0 || normalizedWord.Length == 0)
                return GuessResult.Wrong;
            if (normalizedGuess == normalizedWord)
                return GuessResult.Correct;
            if (normalizedWord.Length >= MinCloseLength && TextNormalizer.EditDistance(normalizedGuess, normalizedWord, 1) == 1)
                return GuessResult.Close;
            return GuessResult.Wrong;
        }

        /// <summary>
        /// True if a message from someone who knows the word contains it, or a token one edit away from it.
        /// Used to stop the drawer and solved players from leaking the answer.
        /// </summary>
        public static bool RevealsWord(string message, string word)
        {
            string normalizedWord = TextNormalizer.Normalize(word);
            if (normalizedWord.Length == 0)
                return false;

            if (TextNormalizer.Normalize(message).Contains(normalizedWord))
                return true;

            foreach (string token in message.Split(' ', '\t', ',', '.', '!', '?', ';', ':'))
            {
                string normalizedToken = TextNormalizer.Normalize(token);
                if (normalizedToken.Length >= MinCloseLength && TextNormalizer.EditDistance(normalizedToken, normalizedWord, 1) <= 1)
                    return true;
            }

            return false;
        }
    }
}
