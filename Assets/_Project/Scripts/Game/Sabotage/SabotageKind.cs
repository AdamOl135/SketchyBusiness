namespace Scrubble.Game
{
    /// <summary>What a saboteur uses. Tomato, Poop and ShakeBomb are thrown; the Bat is swung (it only appears in the log).</summary>
    public enum SabotageKind : byte
    {
        /// <summary>Splats the victim's screen (stacks) with a plop and a small jolt.</summary>
        Tomato = 0,
        /// <summary>Shakes the victim's view for a moment; the victim is then briefly immune to another shake.</summary>
        ShakeBomb = 1,
        /// <summary>Splats the victim's screen brown and leaves a stink cloud wherever it lands, visible to everyone.</summary>
        Poop = 2,
        /// <summary>Melee: knocks the victim over (the one bat in the match).</summary>
        Bat = 3
    }

    /// <summary>Which kind of pickup a player takes from the floor.</summary>
    public enum PickupKind : byte
    {
        /// <summary>An extra tomato (carry up to the limit).</summary>
        Tomato = 0,
        /// <summary>An extra poop.</summary>
        Poop = 1,
        /// <summary>The bat (only one exists).</summary>
        Bat = 2
    }

    /// <summary>Why the host refused a throw, swing or pickup.</summary>
    public enum SabotageDenial : byte
    {
        None,
        Disabled,
        NotSaboteur,
        Cooldown,
        NoAmmo,
        HandsFull,
        IsDrawer,
        NoBat
    }

    /// <summary>How the bat left a player's hands.</summary>
    public enum BatLoss : byte
    {
        /// <summary>The holder put it down: it lies where they stood.</summary>
        Dropped,
        /// <summary>It broke after its last hit.</summary>
        Broken,
        /// <summary>The turn ended or the holder left: it goes back to the map.</summary>
        Returned
    }
}
