namespace Scrubble.Core
{
    /// <summary>
    /// Whether gameplay controls (movement, look, hotkeys like eraser or throw) should pause because the player is
    /// busy with the UI: typing in a text field, or driving a menu with the gamepad.
    /// </summary>
    public static class TextInputFocus
    {
        private static bool typing;

        /// <summary>True while typing or while a gamepad menu has focus. Setting it only changes the typing part.</summary>
        public static bool IsTyping
        {
            get => typing || MenuFocus;
            set => typing = value;
        }

        /// <summary>A menu or dialog has the gamepad's focus (set by the UI's gamepad navigator).</summary>
        public static bool MenuFocus { get; set; }

        /// <summary>A modal window or dialog is open on screen (Pause, Settings, Customize, Lobby, Confirm, active Word Choice).</summary>
        public static bool ModalOpen { get; set; }

        /// <summary>True whenever gameplay movement, hotkeys and actions should be paused for typing or an open modal UI.</summary>
        public static bool GameplayPaused => IsTyping || ModalOpen;
    }
}
