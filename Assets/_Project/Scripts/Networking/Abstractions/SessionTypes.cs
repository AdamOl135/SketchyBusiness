using Scrubble.Core;

namespace Scrubble.Networking
{
    /// <summary>Lifecycle of the local player's session.</summary>
    public enum SessionState
    {
        Offline,
        Connecting,
        Connected,
        ShuttingDown
    }

    /// <summary>What this instance is in the current session.</summary>
    public enum SessionRole
    {
        None,
        Host,
        Client
    }

    /// <summary>Why a session ended, as seen by the local player.</summary>
    public enum SessionEndReason
    {
        /// <summary>The local player chose to leave (or the host closed its own lobby).</summary>
        LocalShutdown,
        /// <summary>The connection could not be established, or the host refused it.</summary>
        ConnectionFailed,
        /// <summary>The host closed the session or dropped while we were connected.</summary>
        HostLeft,
        /// <summary>The host disconnected us with an explicit reason (see <see cref="DisconnectReasons"/>).</summary>
        DisconnectedByHost,
        /// <summary>The session dropped unexpectedly after connecting (e.g. host transport error).</summary>
        Disconnected
    }

    /// <summary>A connected player as seen by every peer.</summary>
    public readonly struct SessionPlayer
    {
        /// <summary>Netcode connection id. Only meaningful for the lifetime of this session.</summary>
        public readonly ulong ClientId;
        /// <summary>Stable platform id (SteamID in release).</summary>
        public readonly PlayerId PlayerId;
        public readonly string DisplayName;

        public SessionPlayer(ulong clientId, PlayerId playerId, string displayName)
        {
            ClientId = clientId;
            PlayerId = playerId;
            DisplayName = displayName;
        }
    }

    /// <summary>Details passed with <see cref="INetworkSession.SessionEnded"/>.</summary>
    public readonly struct SessionEndInfo
    {
        public readonly SessionEndReason Reason;
        /// <summary>A <see cref="DisconnectReasons"/> key or a raw transport message; may be empty.</summary>
        public readonly string ReasonKey;

        public SessionEndInfo(SessionEndReason reason, string reasonKey)
        {
            Reason = reason;
            ReasonKey = reasonKey ?? string.Empty;
        }
    }

    /// <summary>
    /// Machine-readable reason keys sent by the host when it refuses or drops a connection.
    /// UI maps these to (eventually localized) text; never show raw keys to players.
    /// </summary>
    public static class DisconnectReasons
    {
        public const string VersionMismatch = "version_mismatch";
        public const string LobbyFull = "lobby_full";
        public const string InvalidPayload = "invalid_payload";
        public const string Kicked = "kicked";
        public const string HostClosed = "host_closed";
        public const string Banned = "banned";
        public const string DuplicatePlayer = "duplicate_player";
        public const string TransportConfig = "transport_config";
        public const string StartFailed = "start_failed";

        /// <summary>
        /// True for keys the host sends deliberately. Netcode also fills its disconnect reason with internal
        /// transport messages, which must not be mistaken for a host decision.
        /// </summary>
        public static bool IsHostDecision(string key) =>
            key == VersionMismatch || key == LobbyFull || key == InvalidPayload || key == Kicked ||
            key == HostClosed || key == Banned || key == DuplicatePlayer;
    }

    /// <summary>
    /// What a hosted session advertises to people browsing for games (LAN beacon now, Steam lobby
    /// metadata in Phase 6). Player counts come from the session itself.
    /// </summary>
    public readonly struct SessionAdvertisement
    {
        public readonly string Title;
        public readonly bool InProgress;

        public SessionAdvertisement(string title, bool inProgress)
        {
            Title = title ?? string.Empty;
            InProgress = inProgress;
        }
    }
}
