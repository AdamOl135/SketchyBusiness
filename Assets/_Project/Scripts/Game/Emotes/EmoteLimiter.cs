using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>The host's anti-spam rule for emotes: one per player every <c>cooldownSeconds</c>.</summary>
    public sealed class EmoteLimiter
    {
        private readonly double cooldownSeconds;
        private readonly Dictionary<PlayerId, double> readyAt = new();

        public EmoteLimiter(double cooldownSeconds)
        {
            this.cooldownSeconds = cooldownSeconds;
        }

        /// <summary>True (and the cooldown starts) if <paramref name="player"/> may emote at time <paramref name="now"/>.</summary>
        public bool TryUse(PlayerId player, double now)
        {
            if (readyAt.TryGetValue(player, out double ready) && now < ready)
                return false;

            readyAt[player] = now + cooldownSeconds;
            return true;
        }

        public void Forget(PlayerId player) => readyAt.Remove(player);

        public void Clear() => readyAt.Clear();
    }
}
