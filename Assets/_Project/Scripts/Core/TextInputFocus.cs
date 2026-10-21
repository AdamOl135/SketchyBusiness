namespace Scrubble.Core
{
    /// <summary>
    /// Set by UI text fields while the player is typing, so gameplay hotkeys (eraser, brush size, debug)
    /// don't fire on the same key presses.
    /// </summary>
    public static class TextInputFocus
    {
        public static bool IsTyping { get; set; }
    }
}
