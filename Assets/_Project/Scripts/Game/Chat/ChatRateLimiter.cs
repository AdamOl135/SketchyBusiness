using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>Sliding-window limit on chat messages per player (host-side spam guard).</summary>
    public sealed class ChatRateLimiter
    {
        private readonly int maxMessages;
        private readonly double windowSeconds;
        private readonly Dictionary<PlayerId, Queue<double>> history = new();

        public ChatRateLimiter(int maxMessages, double windowSeconds)
        {
            this.maxMessages = maxMessages;
            this.windowSeconds = windowSeconds;
        }

        public bool TryConsume(PlayerId sender, double now)
        {
            if (!history.TryGetValue(sender, out Queue<double> times))
            {
                times = new Queue<double>();
                history.Add(sender, times);
            }

            while (times.Count > 0 && now - times.Peek() >= windowSeconds)
                times.Dequeue();

            if (times.Count >= maxMessages)
                return false;

            times.Enqueue(now);
            return true;
        }

        public void Forget(PlayerId player) => history.Remove(player);
    }
}
