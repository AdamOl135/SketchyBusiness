namespace Scrubble.Game
{
    /// <summary>What a saboteur throws.</summary>
    public enum SabotageKind : byte
    {
        /// <summary>Splats the victim's screen (stacks) with a plop and a small jolt.</summary>
        Tomato = 0,
        /// <summary>Shakes the victim's view for a moment; the victim is then briefly immune to another shake.</summary>
        ShakeBomb = 1
    }

    /// <summary>Why the host refused a throw or a pickup.</summary>
    public enum SabotageDenial : byte
    {
        None,
        Disabled,
        NotSaboteur,
        Cooldown,
        NoAmmo,
        HandsFull,
        IsDrawer
    }
}
