namespace Scrubble.Core
{
    /// <summary>
    /// Whether the mouse cursor is currently locked to the game view (mouse-look and click-to-throw are active) or free
    /// (the player is using the UI). Written by the UI's cursor controller, read wherever mouse input must not leak
    /// into the world, such as the camera's mouse-look and throwing.
    /// </summary>
    public static class CursorPolicy
    {
        public static bool Locked { get; set; }

        /// <summary>The emote wheel is open and is using the look input to pick a slot, so the camera must not turn.</summary>
        public static bool LookSuppressed { get; set; }

        /// <summary>
        /// The rule for locking the cursor: it is free whenever the player is typing, a dialog is open or the camera is
        /// held on a pose, and (for mouse players only) while UI mode is on. Gamepad players never need the cursor
        /// for the lobby, so UI mode does not apply to them.
        /// </summary>
        public static bool ShouldLock(bool uiMode, bool typing, bool dialogOpen, bool cameraHeld, bool usingGamepad)
        {
            bool free = typing || dialogOpen || cameraHeld || (uiMode && !usingGamepad);
            return !free;
        }

        /// <summary>UI mode at the start of a phase: only the lobby starts with the free cursor.</summary>
        public static bool UiModeAtPhaseStart(bool isLobby) => isLobby;
    }
}
