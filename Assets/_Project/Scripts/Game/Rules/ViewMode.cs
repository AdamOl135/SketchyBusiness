namespace Scrubble.Game
{
    /// <summary>
    /// The camera rule for everyone in a match, chosen by the host before creating the lobby. ThirdPerson is 0, so
    /// preferences saved before this setting existed load as third person. The drawer is always first person.
    /// </summary>
    public enum ViewMode : byte
    {
        ThirdPerson = 0,
        FirstPerson = 1
    }

    public static class ViewModes
    {
        public static ViewMode Next(ViewMode mode) => mode == ViewMode.ThirdPerson ? ViewMode.FirstPerson : ViewMode.ThirdPerson;
    }
}
