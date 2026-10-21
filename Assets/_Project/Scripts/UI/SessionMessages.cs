using Scrubble.Core;
using Scrubble.Networking;

namespace Scrubble.UI
{
    /// <summary>Player-facing text for session (connection) events, looked up in the "UI" string table.</summary>
    public static class SessionMessages
    {
        public static string StartingHost => Loc.Get(nameof(StartingHost));
        public static string Connecting => Loc.Get(nameof(Connecting));
        public static string ConnectingGeneric => Loc.Get(nameof(ConnectingGeneric));
        public static string InvalidAddress => Loc.Get(nameof(InvalidAddress));
        public static string NoLanGames => Loc.Get(nameof(NoLanGames));
        public static string SearchingLan => Loc.Get(nameof(SearchingLan));

        public static string DescribeListing(SessionListing listing) =>
            $"{listing.Title}   {listing.Players}/{listing.MaxPlayers}{(listing.InProgress ? "   " + Loc.Get("ListingInGame") : string.Empty)}";

        public static string Describe(SessionEndInfo info)
        {
            switch (info.Reason)
            {
                case SessionEndReason.LocalShutdown:
                    return Loc.Get("EndLocalShutdown");
                case SessionEndReason.HostLeft:
                    return Loc.Get("EndHostLeft");
                default:
                    return DescribeReasonKey(info.ReasonKey, info.Reason == SessionEndReason.ConnectionFailed);
            }
        }

        private static string DescribeReasonKey(string key, bool duringConnect)
        {
            switch (key)
            {
                case DisconnectReasons.VersionMismatch: return Loc.Get("ReasonVersionMismatch");
                case DisconnectReasons.LobbyFull: return Loc.Get("ReasonLobbyFull");
                case DisconnectReasons.InvalidPayload: return Loc.Get("ReasonInvalidPayload");
                case DisconnectReasons.Kicked: return Loc.Get("ReasonKicked");
                case DisconnectReasons.Banned: return Loc.Get("ReasonBanned");
                case DisconnectReasons.DuplicatePlayer: return Loc.Get("ReasonDuplicatePlayer");
                case DisconnectReasons.HostClosed: return Loc.Get("ReasonHostClosed");
                case DisconnectReasons.TransportConfig: return InvalidAddress;
                case DisconnectReasons.StartFailed: return Loc.Get("ReasonStartFailed");
                default:
                    return Loc.Get(duringConnect ? "ReasonConnectFailed" : "ReasonDisconnected");
            }
        }
    }
}
