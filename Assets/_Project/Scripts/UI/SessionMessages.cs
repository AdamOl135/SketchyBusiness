using Scrubble.Networking;

namespace Scrubble.UI
{
    /// <summary>
    /// Player-facing text for session events. Kept in one place so Phase 5 can move these
    /// strings into a Unity Localization string table without hunting through UI code.
    /// </summary>
    public static class SessionMessages
    {
        public const string Offline = "Not connected.";
        public const string StartingHost = "Starting host...";
        public const string Connecting = "Connecting to {0}...";
        public const string Hosting = "Hosting on port {0}. LAN address: {1}";
        public const string Connected = "Connected.";
        public const string InvalidAddress = "Enter a valid IPv4 address and port.";

        public static string Describe(SessionEndInfo info)
        {
            switch (info.Reason)
            {
                case SessionEndReason.LocalShutdown:
                    return "You left the session.";
                case SessionEndReason.HostLeft:
                    return "The host left. The session has ended.";
                default:
                    return DescribeReasonKey(info.ReasonKey, info.Reason == SessionEndReason.ConnectionFailed);
            }
        }

        private static string DescribeReasonKey(string key, bool duringConnect)
        {
            switch (key)
            {
                case DisconnectReasons.VersionMismatch: return "The host is running a different game version.";
                case DisconnectReasons.LobbyFull: return "The lobby is full.";
                case DisconnectReasons.InvalidPayload: return "The host rejected the connection.";
                case DisconnectReasons.Kicked: return "You were removed from the lobby by the host.";
                case DisconnectReasons.HostClosed: return "The host closed the lobby.";
                case DisconnectReasons.TransportConfig: return InvalidAddress;
                case DisconnectReasons.StartFailed: return "Could not start the session. Is the port already in use?";
                default:
                    return duringConnect
                        ? "Could not connect. Check the address and that the host is running."
                        : "Disconnected from the host.";
            }
        }
    }
}
