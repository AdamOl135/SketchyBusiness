using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>
    /// Who still draws this round. Every player draws once per round, in join order; players who join
    /// mid-round are queued at the end, and players who leave are dropped.
    /// </summary>
    public sealed class TurnOrder
    {
        private readonly List<PlayerId> queue = new();
        private readonly HashSet<PlayerId> drawnThisRound = new();

        public int Remaining => queue.Count;

        public void BeginRound(IEnumerable<PlayerId> players)
        {
            queue.Clear();
            drawnThisRound.Clear();
            queue.AddRange(players);
        }

        public void AddLate(PlayerId player)
        {
            if (!queue.Contains(player) && !drawnThisRound.Contains(player))
                queue.Add(player);
        }

        public void Remove(PlayerId player) => queue.Remove(player);

        public bool TryNext(out PlayerId drawer)
        {
            if (queue.Count == 0)
            {
                drawer = default;
                return false;
            }

            drawer = queue[0];
            queue.RemoveAt(0);
            drawnThisRound.Add(drawer);
            return true;
        }
    }
}
