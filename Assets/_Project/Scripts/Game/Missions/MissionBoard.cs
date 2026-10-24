using System;
using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>A player's mission this turn and how far along it is.</summary>
    public readonly struct Mission
    {
        public readonly MissionKind Kind;
        public readonly int Target;
        public readonly int Reward;
        public readonly int Progress;

        public Mission(MissionKind kind, int target, int reward, int progress)
        {
            Kind = kind;
            Target = target;
            Reward = reward;
            Progress = progress;
        }

        public bool Done => Progress >= Target;
    }

    /// <summary>
    /// Who has which mission this turn and how far they are: assigned once, advanced by events that match it, finished
    /// exactly once. Pure rules; the host feeds it events and pays out the reward.
    /// </summary>
    public sealed class MissionBoard
    {
        private readonly Dictionary<PlayerId, Mission> missions = new();

        /// <summary>A mission was assigned, advanced, finished or removed (the player).</summary>
        public event Action<PlayerId> Changed;

        public int Count => missions.Count;

        public IEnumerable<PlayerId> Players => missions.Keys;

        public bool TryGet(PlayerId player, out Mission mission) => missions.TryGetValue(player, out mission);

        /// <summary>Gives a player a mission. False if they already have one this turn.</summary>
        public bool Assign(PlayerId player, MissionEntry entry)
        {
            if (!player.IsValid || entry.Target <= 0 || missions.ContainsKey(player))
                return false;

            missions[player] = new Mission(entry.Kind, entry.Target, entry.Reward, 0);
            Changed?.Invoke(player);
            return true;
        }

        /// <summary>
        /// Counts one event of <paramref name="kind"/> for the player. Returns true exactly when this finishes their mission
        /// (<paramref name="finished"/> is then the finished mission).
        /// </summary>
        public bool Record(PlayerId player, MissionKind kind, out Mission finished)
        {
            finished = default;
            if (!missions.TryGetValue(player, out Mission mission) || mission.Kind != kind || mission.Done)
                return false;

            var advanced = new Mission(mission.Kind, mission.Target, mission.Reward, mission.Progress + 1);
            missions[player] = advanced;
            Changed?.Invoke(player);
            if (!advanced.Done)
                return false;

            finished = advanced;
            return true;
        }

        public void Remove(PlayerId player)
        {
            if (missions.Remove(player))
                Changed?.Invoke(player);
        }

        public void Clear()
        {
            if (missions.Count == 0)
                return;

            var players = new List<PlayerId>(missions.Keys);
            missions.Clear();
            foreach (PlayerId player in players)
                Changed?.Invoke(player);
        }

        /// <summary>The mission a hit of this kind advances (none for effects that are not a mission).</summary>
        public static bool TryKindFor(SabotageKind kind, out MissionKind mission)
        {
            switch (kind)
            {
                case SabotageKind.Tomato:
                    mission = MissionKind.TomatoHits;
                    return true;
                case SabotageKind.Poop:
                    mission = MissionKind.PoopHits;
                    return true;
                case SabotageKind.Bat:
                    mission = MissionKind.BatHits;
                    return true;
                default:
                    mission = default;
                    return false;
            }
        }
    }
}
