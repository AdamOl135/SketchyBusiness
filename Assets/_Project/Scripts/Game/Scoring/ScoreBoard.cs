using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>A player's place in the standings. Tied scores share a rank (1, 2, 2, 4).</summary>
    public readonly struct Standing
    {
        public readonly PlayerId Player;
        public readonly int Score;
        public readonly int Rank;

        public Standing(PlayerId player, int score, int rank)
        {
            Player = player;
            Score = score;
            Rank = rank;
        }
    }

    /// <summary>Match totals and this turn's points per player. Late joiners start at 0; leavers are dropped.</summary>
    public sealed class ScoreBoard
    {
        private readonly Dictionary<PlayerId, int> totals = new();
        private readonly Dictionary<PlayerId, int> turnPoints = new();

        public int TotalOf(PlayerId player) => totals.TryGetValue(player, out int total) ? total : 0;

        public int TurnPointsOf(PlayerId player) => turnPoints.TryGetValue(player, out int points) ? points : 0;

        public void Add(PlayerId player)
        {
            if (!totals.ContainsKey(player))
                totals[player] = 0;
        }

        public void Remove(PlayerId player)
        {
            totals.Remove(player);
            turnPoints.Remove(player);
        }

        public void ResetMatch()
        {
            var players = new List<PlayerId>(totals.Keys);
            foreach (PlayerId player in players)
                totals[player] = 0;
            turnPoints.Clear();
        }

        public void BeginTurn() => turnPoints.Clear();

        public void Award(PlayerId player, int points)
        {
            if (points <= 0 || !totals.ContainsKey(player))
                return;

            totals[player] += points;
            turnPoints[player] = TurnPointsOf(player) + points;
        }

        /// <summary>Sum of this turn's points, excluding one player (the drawer).</summary>
        public int TurnTotalExcluding(PlayerId excluded)
        {
            int sum = 0;
            foreach (KeyValuePair<PlayerId, int> entry in turnPoints)
            {
                if (entry.Key != excluded)
                    sum += entry.Value;
            }
            return sum;
        }

        /// <summary>
        /// Standings for the given players (in their given order for equal scores), highest first.
        /// Equal scores share a rank and the next rank skips accordingly.
        /// </summary>
        public static List<Standing> Rank(IReadOnlyList<(PlayerId player, int score)> scores)
        {
            var ordered = new List<(PlayerId player, int score, int order)>(scores.Count);
            for (int i = 0; i < scores.Count; i++)
                ordered.Add((scores[i].player, scores[i].score, i));
            ordered.Sort((a, b) => a.score != b.score ? b.score.CompareTo(a.score) : a.order.CompareTo(b.order));

            var standings = new List<Standing>(ordered.Count);
            for (int i = 0; i < ordered.Count; i++)
            {
                int rank = i > 0 && ordered[i].score == ordered[i - 1].score ? standings[i - 1].Rank : i + 1;
                standings.Add(new Standing(ordered[i].player, ordered[i].score, rank));
            }
            return standings;
        }
    }
}
