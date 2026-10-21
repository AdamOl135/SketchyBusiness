namespace Scrubble.Game
{
    /// <summary>The gameplay numbers for sabotage (ammo, cooldowns, immunity), taken from <see cref="SabotageConfig"/>.</summary>
    public readonly struct SabotageRules
    {
        public readonly int TomatoesPerTurn;
        public readonly int ShakeBombsPerTurn;
        public readonly double ThrowCooldownSeconds;
        /// <summary>After a shake ends, the victim can't be shaken again for this long.</summary>
        public readonly double ShakeImmunitySeconds;
        /// <summary>Extra throws a player can carry from pickups.</summary>
        public readonly int MaxCarried;
        public readonly float MinShakeSeconds;
        public readonly float MaxShakeSeconds;

        public SabotageRules(int tomatoesPerTurn, int shakeBombsPerTurn, double throwCooldownSeconds, double shakeImmunitySeconds,
            int maxCarried, float minShakeSeconds, float maxShakeSeconds)
        {
            TomatoesPerTurn = tomatoesPerTurn;
            ShakeBombsPerTurn = shakeBombsPerTurn;
            ThrowCooldownSeconds = throwCooldownSeconds;
            ShakeImmunitySeconds = shakeImmunitySeconds;
            MaxCarried = maxCarried;
            MinShakeSeconds = minShakeSeconds;
            MaxShakeSeconds = maxShakeSeconds;
        }

        public static SabotageRules Default => new(3, 1, 3d, 4d, 3, 1f, 2f);
    }
}
