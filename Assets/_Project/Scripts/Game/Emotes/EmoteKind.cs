namespace Scrubble.Game
{
    /// <summary>The emotes a player can play, in wheel order (the first is at the top, then clockwise). Sent over the network as a byte.</summary>
    public enum EmoteKind : byte
    {
        Hello,
        Laugh,
        Love,
        Cheer,
        Sad,
        Angry,
        Huh,
        Dance
    }

    public static class Emotes
    {
        public const int Count = 8;

        public static bool IsValid(byte value) => value < Count;
    }
}
