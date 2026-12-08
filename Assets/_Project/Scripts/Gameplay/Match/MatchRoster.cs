using System;
using System.Collections.Generic;
using Scrubble.Core;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>Per-player match status (ready, guessed, saboteur, score, ping) and their chosen appearance.</summary>
    public struct RosterEntry : INetworkSerializable, IEquatable<RosterEntry>
    {
        public ulong PlayerIdValue;
        public bool IsHost;
        public bool Ready;
        public bool Guessed;
        /// <summary>Guessed this turn and may sabotage the remaining guessers (cleared when the turn ends).</summary>
        public bool Saboteur;
        public int Score;
        /// <summary>Points earned in the current or just-finished turn.</summary>
        public int TurnPoints;
        public ushort PingMs;
        public uint ColorRgb;
        public bool HasColor;
        public byte Accessory;

        public PlayerId PlayerId => new(PlayerIdValue);
        public PlayerAppearance Appearance => new() { ColorRgb = ColorRgb, HasColor = HasColor, Accessory = Accessory };

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref PlayerIdValue);
            serializer.SerializeValue(ref IsHost);
            serializer.SerializeValue(ref Ready);
            serializer.SerializeValue(ref Guessed);
            serializer.SerializeValue(ref Saboteur);
            serializer.SerializeValue(ref Score);
            serializer.SerializeValue(ref TurnPoints);
            serializer.SerializeValue(ref PingMs);
            serializer.SerializeValue(ref ColorRgb);
            serializer.SerializeValue(ref HasColor);
            serializer.SerializeValue(ref Accessory);
        }

        public bool Equals(RosterEntry other) =>
            PlayerIdValue == other.PlayerIdValue && IsHost == other.IsHost && Ready == other.Ready &&
            Guessed == other.Guessed && Saboteur == other.Saboteur && Score == other.Score &&
            TurnPoints == other.TurnPoints && PingMs == other.PingMs && ColorRgb == other.ColorRgb &&
            HasColor == other.HasColor && Accessory == other.Accessory;

        public override bool Equals(object obj) => obj is RosterEntry other && Equals(other);
        public override int GetHashCode() => PlayerIdValue.GetHashCode();
    }

    /// <summary>Replicates the players' match status (in join order) from the host to everyone.</summary>
    public sealed class MatchRoster : NetworkBehaviour
    {
        private readonly List<RosterEntry> entries = new();
        private NetworkList<RosterEntry> networkEntries;

        public IReadOnlyList<RosterEntry> Entries => entries;

        /// <summary>The roster of the match in progress on this machine (null outside the Game scene).</summary>
        public static MatchRoster Current { get; private set; }

        /// <summary>The colour to show for a player: their chosen one, or the default palette colour.</summary>
        public static Color ColorOf(PlayerId player) =>
            Current != null && Current.TryGet(player, out RosterEntry entry) ? entry.Appearance.ColorFor(player) : PlayerColors.For(player);

        public event Action Changed;

        private void Awake()
        {
            networkEntries = new NetworkList<RosterEntry>();
        }

        public override void OnNetworkSpawn()
        {
            Current = this;
            if (IsServer)
                networkEntries.Clear();
            networkEntries.OnListChanged += HandleListChanged;
            Rebuild();
        }

        public override void OnNetworkDespawn()
        {
            networkEntries.OnListChanged -= HandleListChanged;
            entries.Clear();
            if (Current == this)
                Current = null;
        }

        public bool TryGet(PlayerId player, out RosterEntry entry)
        {
            foreach (RosterEntry candidate in entries)
            {
                if (candidate.PlayerIdValue == player.Value)
                {
                    entry = candidate;
                    return true;
                }
            }
            entry = default;
            return false;
        }

        /// <summary>Host only: make the replicated list match <paramref name="desired"/> in place without clearing existing players.</summary>
        internal void ServerSync(List<RosterEntry> desired)
        {
            // Remove players no longer in desired from end to start so indices stay valid and surviving players never vanish.
            for (int i = networkEntries.Count - 1; i >= 0; i--)
            {
                ulong id = networkEntries[i].PlayerIdValue;
                bool keep = false;
                for (int j = 0; j < desired.Count; j++)
                {
                    if (desired[j].PlayerIdValue == id)
                    {
                        keep = true;
                        break;
                    }
                }
                if (!keep)
                    networkEntries.RemoveAt(i);
            }

            // Update existing positions in place and append/insert to match desired order.
            for (int i = 0; i < desired.Count; i++)
            {
                if (i < networkEntries.Count)
                {
                    if (!networkEntries[i].Equals(desired[i]))
                        networkEntries[i] = desired[i];
                }
                else
                {
                    networkEntries.Add(desired[i]);
                }
            }
        }

        private void HandleListChanged(NetworkListEvent<RosterEntry> change) => Rebuild();

        private void Rebuild()
        {
            entries.Clear();
            foreach (RosterEntry entry in networkEntries)
                entries.Add(entry);
            Changed?.Invoke();
        }
    }
}
