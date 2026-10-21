using Scrubble.Core;

namespace Scrubble.Game
{
    public enum ChatAudience : byte
    {
        Everyone,
        /// <summary>The drawer and players who already guessed (they know the word).</summary>
        SolvedAndDrawer,
        SenderOnly
    }

    public enum ChatOutcomeKind : byte
    {
        /// <summary>Nothing printable; ignore silently.</summary>
        Dropped,
        RateLimited,
        /// <summary>The drawer or a solved player tried to type the word.</summary>
        BlockedLeak,
        Message,
        CorrectGuess
    }

    public readonly struct ChatOutcome
    {
        public readonly ChatOutcomeKind Kind;
        /// <summary>Sanitized (and filtered, if enabled) text to show. Empty for a correct guess: never broadcast it.</summary>
        public readonly string Text;
        public readonly ChatAudience Audience;
        /// <summary>The message was a guess one edit away from the word; tell only the sender.</summary>
        public readonly bool IsCloseGuess;

        public ChatOutcome(ChatOutcomeKind kind, string text, ChatAudience audience, bool isCloseGuess = false)
        {
            Kind = kind;
            Text = text ?? string.Empty;
            Audience = audience;
            IsCloseGuess = isCloseGuess;
        }
    }

    /// <summary>
    /// Decides what happens to one chat line on the host: guess, message, or blocked, and who may see it.
    /// The single chat box doubles as the guess box, as agreed.
    /// </summary>
    public sealed class ChatProcessor
    {
        private readonly MatchStateMachine machine;
        private readonly ChatFilter filter;
        private readonly ChatRateLimiter limiter;
        private readonly int maxLength;

        public ChatProcessor(MatchStateMachine machine, ChatFilter filter, ChatRateLimiter limiter, int maxLength)
        {
            this.machine = machine;
            this.filter = filter;
            this.limiter = limiter;
            this.maxLength = maxLength;
        }

        public ChatOutcome Process(PlayerId sender, string raw, double now)
        {
            string text = TextSanitizer.SanitizeChat(raw, maxLength);
            if (text.Length == 0)
                return new ChatOutcome(ChatOutcomeKind.Dropped, string.Empty, ChatAudience.SenderOnly);

            if (!limiter.TryConsume(sender, now))
                return new ChatOutcome(ChatOutcomeKind.RateLimited, string.Empty, ChatAudience.SenderOnly);

            if (machine.Phase != MatchPhase.Drawing)
                return new ChatOutcome(ChatOutcomeKind.Message, Clean(text), ChatAudience.Everyone);

            bool knowsWord = sender == machine.Drawer || machine.HasGuessed(sender);
            if (knowsWord)
            {
                if (GuessEvaluator.RevealsWord(text, machine.CurrentWord))
                    return new ChatOutcome(ChatOutcomeKind.BlockedLeak, string.Empty, ChatAudience.SenderOnly);
                return new ChatOutcome(ChatOutcomeKind.Message, Clean(text), ChatAudience.SolvedAndDrawer);
            }

            GuessResult result = machine.SubmitGuess(sender, text);
            if (result == GuessResult.Correct)
                return new ChatOutcome(ChatOutcomeKind.CorrectGuess, string.Empty, ChatAudience.Everyone);

            return new ChatOutcome(ChatOutcomeKind.Message, Clean(text), ChatAudience.Everyone, result == GuessResult.Close);
        }

        private string Clean(string text) => machine.Settings.ChatFilterEnabled ? filter.Filter(text) : text;
    }
}
