using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>What a mission asks for.</summary>
    public enum MissionKind : byte
    {
        CollectCoins = 0,
        PoopHits = 1,
        TomatoHits = 2,
        BatHits = 3,
        /// <summary>Knock a player into the water (only on maps with water).</summary>
        Overboard = 4
    }

    /// <summary>One kind of mission: how many times, and the points for it.</summary>
    [Serializable]
    public struct MissionEntry
    {
        public MissionKind Kind;
        public int Target;
        public int Reward;

        public MissionEntry(MissionKind kind, int target, int reward)
        {
            Kind = kind;
            Target = target;
            Reward = reward;
        }
    }

    /// <summary>
    /// The missions a player who has guessed the word can be given (one random one per turn) and their rewards. Guessing is
    /// worth 100-300 points, so the missions stay well below that.
    /// </summary>
    [CreateAssetMenu(menuName = "Scrubble/Mission Config", fileName = "MissionConfig")]
    public sealed class MissionConfig : ScriptableObject
    {
        [Tooltip("Turn missions off entirely (no missions, no coins counted).")]
        [SerializeField] private bool enabled = true;
        [Tooltip("The missions on offer. Leave empty for the built-in set.")]
        [SerializeField] private List<MissionEntry> missions = new(DefaultMissions());
        [Tooltip("Points for every coin collected (on top of the coin mission's reward).")]
        [SerializeField] private int coinPoints = 5;
        [Tooltip("A player knocked into the water counts for whoever hit or threw them in the last seconds.")]
        [SerializeField] private float overboardCreditSeconds = 8f;

        public bool Enabled => enabled;
        public int CoinPoints => coinPoints;
        public float OverboardCreditSeconds => overboardCreditSeconds;
        public IReadOnlyList<MissionEntry> Missions => missions != null && missions.Count > 0 ? missions : DefaultMissions();

        public static List<MissionEntry> DefaultMissions() => new()
        {
            new MissionEntry(MissionKind.CollectCoins, 5, 50),
            new MissionEntry(MissionKind.PoopHits, 2, 60),
            new MissionEntry(MissionKind.TomatoHits, 3, 50),
            new MissionEntry(MissionKind.BatHits, 2, 60),
            new MissionEntry(MissionKind.Overboard, 1, 80)
        };

        /// <summary>A random mission; <paramref name="overboardPossible"/> is false on maps without water. <paramref name="exclude"/> skips one kind (the one just finished).</summary>
        public bool TryPick(System.Random random, bool overboardPossible, out MissionEntry entry, MissionKind? exclude = null)
        {
            IReadOnlyList<MissionEntry> all = Missions;
            var candidates = new List<MissionEntry>(all.Count);
            foreach (MissionEntry candidate in all)
            {
                if (candidate.Target > 0 && candidate.Reward > 0 && (overboardPossible || candidate.Kind != MissionKind.Overboard) && candidate.Kind != exclude)
                    candidates.Add(candidate);
            }

            if (candidates.Count == 0)
            {
                if (exclude.HasValue)
                    return TryPick(random, overboardPossible, out entry); // Only one kind on offer: repeat it.
                entry = default;
                return false;
            }

            entry = candidates[random.Next(candidates.Count)];
            return true;
        }
    }
}
