using System;
using System.Collections.Generic;
using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Transport-independent view of a multiplayer session: host, join, leave, kick, join codes and the
    /// player list. Gameplay and UI talk to this, never to a concrete transport, so Steam can replace
    /// direct IP later without touching them. Players are identified by <see cref="PlayerId"/>;
    /// <see cref="SessionPlayer.ClientId"/> is only a connection handle for the netcode layer.
    /// </summary>
    public interface INetworkSession
    {
        SessionState State { get; }
        SessionRole Role { get; }
        bool IsHost { get; }
        PlayerId LocalPlayerId { get; }
        ulong LocalClientId { get; }

        /// <summary>Human-readable name of the active transport (debug display only).</summary>
        string TransportName { get; }

        /// <summary>Round-trip time to the host in milliseconds (0 on the host itself).</summary>
        int RoundTripMs { get; }

        /// <summary>Round-trip time for a connected player in milliseconds (0 for the host or when unavailable).</summary>
        int GetRoundTripMs(PlayerId player);

        /// <summary>Players in the session, in join order, replicated from the host. Empty while offline.</summary>
        IReadOnlyList<SessionPlayer> Players { get; }

        /// <summary>Host only: the code friends type to join. Its format belongs to the transport.</summary>
        string JoinCode { get; }

        /// <summary>Host only: max players including the host; the host refuses connections above it.</summary>
        int PlayerLimit { get; }

        /// <summary>What this session tells browsers (LAN list now, lobby metadata later).</summary>
        SessionAdvertisement Advertisement { get; }

        /// <summary>How the last session ended, for the menu to explain it. Null before any session ended.</summary>
        SessionEndInfo? LastEnd { get; }

        event Action<SessionState> StateChanged;
        event Action PlayersChanged;
        event Action<SessionEndInfo> SessionEnded;
        event Action JoinCodeChanged;

        /// <summary>Starts a listen-server session with the local player as host.</summary>
        bool Host();

        /// <summary>Joins a session by join code or transport address (format belongs to the transport).</summary>
        bool Join(string joinCodeOrAddress);

        /// <summary>Leaves the session. When called on the host, the session ends for everyone.</summary>
        void Leave();

        /// <summary>Host only: disconnects a player and refuses them for the rest of this session.</summary>
        void Kick(PlayerId player);

        void SetPlayerLimit(int limit);
        void SetAdvertisement(SessionAdvertisement advertisement);

        bool TryGetPlayer(PlayerId player, out SessionPlayer sessionPlayer);
        bool TryGetPlayerByClientId(ulong clientId, out SessionPlayer sessionPlayer);
    }

    /// <summary>Inspector-assignable base for <see cref="INetworkSession"/> implementations.</summary>
    public abstract class NetworkSessionBehaviour : MonoBehaviour, INetworkSession
    {
        public abstract SessionState State { get; }
        public abstract SessionRole Role { get; }
        public bool IsHost => Role == SessionRole.Host;
        public abstract PlayerId LocalPlayerId { get; }
        public abstract ulong LocalClientId { get; }
        public abstract string TransportName { get; }
        public abstract int RoundTripMs { get; }
        public abstract int GetRoundTripMs(PlayerId player);
        public abstract IReadOnlyList<SessionPlayer> Players { get; }
        public abstract string JoinCode { get; }
        public abstract int PlayerLimit { get; }
        public abstract SessionAdvertisement Advertisement { get; }
        public abstract SessionEndInfo? LastEnd { get; }

        public abstract event Action<SessionState> StateChanged;
        public abstract event Action PlayersChanged;
        public abstract event Action<SessionEndInfo> SessionEnded;
        public abstract event Action JoinCodeChanged;

        public abstract bool Host();
        public abstract bool Join(string joinCodeOrAddress);
        public abstract void Leave();
        public abstract void Kick(PlayerId player);
        public abstract void SetPlayerLimit(int limit);
        public abstract void SetAdvertisement(SessionAdvertisement advertisement);

        public bool TryGetPlayer(PlayerId player, out SessionPlayer sessionPlayer)
        {
            foreach (SessionPlayer candidate in Players)
            {
                if (candidate.PlayerId == player)
                {
                    sessionPlayer = candidate;
                    return true;
                }
            }
            sessionPlayer = default;
            return false;
        }

        public bool TryGetPlayerByClientId(ulong clientId, out SessionPlayer sessionPlayer)
        {
            foreach (SessionPlayer candidate in Players)
            {
                if (candidate.ClientId == clientId)
                {
                    sessionPlayer = candidate;
                    return true;
                }
            }
            sessionPlayer = default;
            return false;
        }
    }
}
