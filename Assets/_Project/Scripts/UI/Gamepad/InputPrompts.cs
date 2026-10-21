namespace Scrubble.UI
{
    /// <summary>
    /// Which device the player used last, so on-screen prompts can say "Press R" or "Press Y". Updated by the
    /// <see cref="GamepadNavigator"/>.
    /// </summary>
    public static class InputPrompts
    {
        public static bool UsingGamepad { get; internal set; }

        /// <summary>Picks the prompt for the current device.</summary>
        public static string Pick(string keyboard, string gamepad) => UsingGamepad ? gamepad : keyboard;
    }
}
