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
        Bat = 3,
        /// <summary>Melee: injected into a player within reach; blacks out one eye (half the screen) until the turn ends.</summary>
        Needle = 4,
        /// <summary>Used on yourself: your arms grow and you can grab a player and throw them far (one throw).</summary>
        Serum = 5,
        /// <summary>Thrown; explodes on impact and breaks the neck of every player still guessing within the blast (view and neck tilt for a while).</summary>
        NeckBomb = 6,
        /// <summary>Thrown at a player: their controls are reversed for a while. Works on the drawer too.</summary>
        Potion = 7,
        /// <summary>Melee: a chop on a player within reach shrinks them to half size for a while (three chops per chainsaw, one chainsaw at a time).</summary>
        Chainsaw = 8
    }

    /// <summary>Which kind of pickup a player takes from the floor.</summary>
    public enum PickupKind : byte
    {
        /// <summary>An extra tomato (carry up to the limit).</summary>
        Tomato = 0,
        /// <summary>An extra poop.</summary>
        Poop = 1,
        /// <summary>The bat (only one exists).</summary>
        Bat = 2,
        ShakeBomb = 3,
        Needle = 4,
        Serum = 5,
        /// <summary>A coin for the missions: not an item, it never takes the slot.</summary>
        Coin = 6,
        NeckBomb = 7,
        Potion = 8,
        /// <summary>The chainsaw: three chops of fuel, gone at the end of the turn (one lies on the map at a time).</summary>
        Chainsaw = 9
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
