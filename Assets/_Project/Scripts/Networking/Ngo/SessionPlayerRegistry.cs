using System;
using System.Collections.Generic;
using Scrubble.Core;
using Unity.Collections;
using Unity.Netcode;

namespace Scrubble.Networking
{
    /// <summary>
    /// Replicates the host's authoritative player list to every client. Lives on an in-scene
    /// NetworkObject and binds itself to the <see cref="NgoNetworkSession"/> next to the NetworkManager.
    /// </summary>
    public sealed class SessionPlayerRegistry : NetworkBehaviour
    {
        private NetworkList<SessionPlayerEntry> entries;
        private readonly List<SessionPlayer> players = new();
        private NgoNetworkSession session;

        public IReadOnlyList<SessionPlayer> Players => players;

        public event Action Changed;

        private void Awake()
        {
            // NGO requires NetworkList to be created in Awake (not a field initializer) to avoid native leaks.
            entries = new NetworkList<SessionPlayerEntry>();
        }

        public override void OnNetworkSpawn()
        {
            entries.OnListChanged += HandleListChanged;
            session = NetworkManager.GetComponent<NgoNetworkSession>();

            if (IsServer && session != null)
            {
                // In-scene objects survive between sessions, so start from a clean list.
                entries.Clear();
                foreach (SessionPlayer player in session.ServerPlayers)
                    AddEntry(player);

                session.ServerPlayerAdded += AddEntry;
                session.ServerPlayerRemoved += RemoveEntry;
            }

            RebuildPlayers();
            if (session != null)
                session.BindRegistry(this);
        }

        public override void OnNetworkDespawn()
        {
            entries.OnListChanged -= HandleListChanged;

            if (session != null)
            {
                session.ServerPlayerAdded -= AddEntry;
                session.ServerPlayerRemoved -= RemoveEntry;
                session.UnbindRegistry(this);
                session = null;
            }

            players.Clear();
        }

        private void AddEntry(SessionPlayer player)
        {
            var name = new FixedString128Bytes();
            name.CopyFromTruncated(player.DisplayName);
            entries.Add(new SessionPlayerEntry
            {
                ClientId = player.ClientId,
                PlayerId = player.PlayerId.Value,
                DisplayName = name
            });
        }

        private void RemoveEntry(ulong clientId)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i].ClientId == clientId)
                    entries.RemoveAt(i);
            }
        }

        private void HandleListChanged(NetworkListEvent<SessionPlayerEntry> change)
        {
            RebuildPlayers();
        }

        private void RebuildPlayers()
        {
            players.Clear();
            foreach (SessionPlayerEntry entry in entries)
                players.Add(new SessionPlayer(entry.ClientId, new PlayerId(entry.PlayerId), entry.DisplayName.ToString()));
            Changed?.Invoke();
        }
    }

    /// <summary>Wire format for one player in <see cref="SessionPlayerRegistry"/>.</summary>
    public struct SessionPlayerEntry : INetworkSerializable, IEquatable<SessionPlayerEntry>
    {
        public ulong ClientId;
        public ulong PlayerId;
        public FixedString128Bytes DisplayName;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ClientId);
            serializer.SerializeValue(ref PlayerId);
            serializer.SerializeValue(ref DisplayName);
        }

        public bool Equals(SessionPlayerEntry other) =>
            ClientId == other.ClientId && PlayerId == other.PlayerId && DisplayName.Equals(other.DisplayName);

        public override bool Equals(object obj) => obj is SessionPlayerEntry other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(ClientId, PlayerId);
    }
}
