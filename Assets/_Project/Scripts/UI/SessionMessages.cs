using Scrubble.Networking;

namespace Scrubble.UI
{
    /// <summary>
    /// Player-facing text for session (connection) events. Kept in one place so Phase 5 can move these
    /// strings into a Unity Localization string table without hunting through UI code.
    /// </summary>
    public static class SessionMessages
    {
        public const string StartingHost = "Starting host...";
        public const string Connecting = "Connecting to {0}...";
        public const string ConnectingGeneric = "Connecting...";
        public const string InvalidAddress = "Enter a valid join code or IP address.";
        public const string NoLanGames = "No games found on your network yet.";
        public const string SearchingLan = "Games on your network";

        public static string DescribeListing(SessionListing listing) =>
            $"{listing.Title}   {listing.Players}/{listing.MaxPlayers}{(listing.InProgress ? "   (in game)" : string.Empty)}";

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
                case DisconnectReasons.Banned: return "The host removed you from this lobby.";
                case DisconnectReasons.DuplicatePlayer: return "You are already in this lobby.";
                case DisconnectReasons.HostClosed: return "The host closed the lobby.";
                case DisconnectReasons.TransportConfig: return InvalidAddress;
                case DisconnectReasons.StartFailed: return "Could not start the session. Is the port already in use?";
                default:
                    return duringConnect
                        ? "Could not connect. Check the code and that the host is running."
                        : "Disconnected from the host.";
            }
        }
    }
}
