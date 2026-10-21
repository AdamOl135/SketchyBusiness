using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Transport-independent view of a multiplayer session: host, join, leave, kick and the player list.
    /// Gameplay and UI talk to this, never to a concrete transport, so Steam can replace direct IP
    /// without touching them.
    /// </summary>
    public interface INetworkSession
    {
        SessionState State { get; }
        SessionRole Role { get; }
        bool IsHost { get; }
        ulong LocalClientId { get; }

        /// <summary>Human-readable name of the active transport (debug display only).</summary>
        string TransportName { get; }

        /// <summary>Round-trip time to the host in milliseconds (0 on the host itself).</summary>
        int RoundTripMs { get; }

        /// <summary>Players in the session, replicated from the host. Empty while offline.</summary>
        IReadOnlyList<SessionPlayer> Players { get; }

        event Action<SessionState> StateChanged;
        event Action PlayersChanged;
        event Action<SessionEndInfo> SessionEnded;

        /// <summary>Starts a listen-server session with the local player as host.</summary>
        bool Host();

        /// <summary>
        /// Joins a session. The address format belongs to the active transport
        /// ("ip:port" for direct connections, a lobby/Steam id later).
        /// </summary>
        bool Join(string address);

        /// <summary>Leaves the session. When called on the host, the session ends for everyone.</summary>
        void Leave();

        /// <summary>Host only: disconnects a player.</summary>
        void Kick(ulong clientId);

        bool TryGetPlayer(ulong clientId, out SessionPlayer player);
    }

    /// <summary>Inspector-assignable base for <see cref="INetworkSession"/> implementations.</summary>
    public abstract class NetworkSessionBehaviour : MonoBehaviour, INetworkSession
    {
        public abstract SessionState State { get; }
        public abstract SessionRole Role { get; }
        public bool IsHost => Role == SessionRole.Host;
        public abstract ulong LocalClientId { get; }
        public abstract string TransportName { get; }
        public abstract int RoundTripMs { get; }
        public abstract IReadOnlyList<SessionPlayer> Players { get; }

        public abstract event Action<SessionState> StateChanged;
        public abstract event Action PlayersChanged;
        public abstract event Action<SessionEndInfo> SessionEnded;

        public abstract bool Host();
        public abstract bool Join(string address);
        public abstract void Leave();
        public abstract void Kick(ulong clientId);
        public abstract bool TryGetPlayer(ulong clientId, out SessionPlayer player);
    }
}
