namespace Scrubble.Game
{
    /// <summary>The gameplay numbers for sabotage (ammo, cooldowns, immunity, the bat), taken from <see cref="SabotageConfig"/>.</summary>
    public readonly struct SabotageRules
    {
        public readonly int TomatoesPerTurn;
        public readonly int ShakeBombsPerTurn;
        public readonly int PoopPerTurn;
        public readonly double ThrowCooldownSeconds;
        /// <summary>After a shake ends, the victim can't be shaken again for this long.</summary>
        public readonly double ShakeImmunitySeconds;
        /// <summary>Extra tomatoes a player can carry from pickups.</summary>
        public readonly int MaxCarried;
        /// <summary>Extra poop a player can carry from pickups.</summary>
        public readonly int MaxCarriedPoop;
        public readonly float MinShakeSeconds;
        public readonly float MaxShakeSeconds;
        /// <summary>Hits the bat survives before it breaks.</summary>
        public readonly int BatHits;
        public readonly double BatCooldownSeconds;
        /// <summary>How long a bat victim is out of control.</summary>
        public readonly double TumbleSeconds;
        /// <summary>After getting up, a bat victim can't be hit by the bat again for this long.</summary>
        public readonly double BatImmunityExtraSeconds;

        public SabotageRules(int tomatoesPerTurn, int shakeBombsPerTurn, double throwCooldownSeconds, double shakeImmunitySeconds,
            int maxCarried, float minShakeSeconds, float maxShakeSeconds, int poopPerTurn = 2, int maxCarriedPoop = 1, int batHits = 3,
            double batCooldownSeconds = 1.5d, double tumbleSeconds = 4d, double batImmunityExtraSeconds = 4d)
        {
            TomatoesPerTurn = tomatoesPerTurn;
            ShakeBombsPerTurn = shakeBombsPerTurn;
            PoopPerTurn = poopPerTurn;
            ThrowCooldownSeconds = throwCooldownSeconds;
            ShakeImmunitySeconds = shakeImmunitySeconds;
            MaxCarried = maxCarried;
            MaxCarriedPoop = maxCarriedPoop;
            MinShakeSeconds = minShakeSeconds;
            MaxShakeSeconds = maxShakeSeconds;
            BatHits = batHits;
            BatCooldownSeconds = batCooldownSeconds;
            TumbleSeconds = tumbleSeconds;
            BatImmunityExtraSeconds = batImmunityExtraSeconds;
        }

        public static SabotageRules Default => new(3, 1, 3d, 4d, 3, 1f, 2f);
    }
}
