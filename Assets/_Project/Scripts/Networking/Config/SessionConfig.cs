using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>Tunables for session hosting/joining. One shared asset lives in _Project/Config.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Session Config", fileName = "SessionConfig")]
    public sealed class SessionConfig : ScriptableObject
    {
        public const int HardPlayerCap = 12;

        [Header("Compatibility")]
        [Tooltip("Bump whenever the network protocol changes. Mismatched clients are refused by the host.")]
        [SerializeField] private int protocolVersion = 1;

        [Header("Lobby")]
        [Tooltip("Max players including the host.")]
        [Range(2, HardPlayerCap)]
        [SerializeField] private int maxPlayers = 8;

        [Tooltip("Display names longer than this are truncated by the host.")]
        [Range(3, 32)]
        [SerializeField] private int maxDisplayNameLength = 20;

        [Tooltip("Connection payloads larger than this are refused before parsing.")]
        [SerializeField] private int maxConnectionPayloadBytes = 256;

        [Header("Direct connection (development transport)")]
        [SerializeField] private ushort defaultPort = 7777;

        [Tooltip("Address the host listens on. 0.0.0.0 accepts LAN connections; 127.0.0.1 is local-only.")]
        [SerializeField] private string listenAddress = "0.0.0.0";

        [Tooltip("Milliseconds between connection attempts.")]
        [SerializeField] private int connectAttemptIntervalMs = 1000;

        [Tooltip("Attempts before a join is reported as failed.")]
        [SerializeField] private int maxConnectAttempts = 10;

        [Header("LAN discovery (development transport)")]
        [Tooltip("UDP port for LAN game announcements. Must differ from the game port.")]
        [SerializeField] private ushort discoveryPort = 47777;
        [SerializeField] private float beaconIntervalSeconds = 1f;
        [Tooltip("A LAN game disappears from the list after this long without an announcement.")]
        [SerializeField] private float listingTimeoutSeconds = 3.5f;

        public int ProtocolVersion => protocolVersion;
        public int MaxPlayers => maxPlayers;
        public int MaxDisplayNameLength => maxDisplayNameLength;
        public int MaxConnectionPayloadBytes => maxConnectionPayloadBytes;
        public ushort DefaultPort => defaultPort;
        public string ListenAddress => listenAddress;
        public int ConnectAttemptIntervalMs => connectAttemptIntervalMs;
        public int MaxConnectAttempts => maxConnectAttempts;
        public ushort DiscoveryPort => discoveryPort;
        public float BeaconIntervalSeconds => beaconIntervalSeconds;
        public float ListingTimeoutSeconds => listingTimeoutSeconds;
    }
}
