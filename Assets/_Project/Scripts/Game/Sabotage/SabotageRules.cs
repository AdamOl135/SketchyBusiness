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
        /// <summary>Shake bombs a player can carry (they only come from pickups now).</summary>
        public readonly int MaxCarriedBombs;
        public readonly int MaxCarriedNeedles;
        public readonly int MaxSerum;
        /// <summary>Tomatoes one tomato pickup gives (limited by the carry limit).</summary>
        public readonly int TomatoPickupAmount;
        /// <summary>Neck bombs a player can carry.</summary>
        public readonly int MaxCarriedNeckBombs;
        /// <summary>How long a broken neck lasts.</summary>
        public readonly double NeckBreakSeconds;
        /// <summary>After a neck has healed, it can't be broken again for this long.</summary>
        public readonly double NeckImmunitySeconds;
        /// <summary>Confusion potions a player can carry.</summary>
        public readonly int MaxCarriedPotions;
        /// <summary>How long reversed controls last.</summary>
        public readonly double ConfusionSeconds;
        /// <summary>After the controls are back to normal, they can't be reversed again for this long.</summary>
        public readonly double ConfusionImmunitySeconds;
        /// <summary>Chops (that hit) one chainsaw has fuel for.</summary>
        public readonly int ChainsawCharges;
        /// <summary>Seconds between two chops.</summary>
        public readonly double ChainsawCooldownSeconds;
        /// <summary>How long a chopped player stays small.</summary>
        public readonly double ShrinkSeconds;
        /// <summary>After growing back, a player can't be shrunk again for this long.</summary>
        public readonly double ShrinkImmunitySeconds;
        /// <summary>How long a chopped player loses their legs and cannot move.</summary>
        public readonly double LegsCutSeconds;

        public SabotageRules(int tomatoesPerTurn, int shakeBombsPerTurn, double throwCooldownSeconds, double shakeImmunitySeconds,
            int maxCarried, float minShakeSeconds, float maxShakeSeconds, int poopPerTurn = 2, int maxCarriedPoop = 1, int batHits = 3,
            double batCooldownSeconds = 1.5d, double tumbleSeconds = 4d, double batImmunityExtraSeconds = 4d, int maxCarriedBombs = 2,
            int maxCarriedNeedles = 2, int maxSerum = 1, int tomatoPickupAmount = 1, int maxCarriedNeckBombs = 2, double neckBreakSeconds = 8d,
            double neckImmunitySeconds = 6d, int maxCarriedPotions = 2, double confusionSeconds = 8d, double confusionImmunitySeconds = 5d,
            int chainsawCharges = 3, double chainsawCooldownSeconds = 1.2d, double shrinkSeconds = 8d, double shrinkImmunitySeconds = 5d,
            double legsCutSeconds = 5d)
        {
            ChainsawCharges = chainsawCharges;
            ChainsawCooldownSeconds = chainsawCooldownSeconds;
            ShrinkSeconds = shrinkSeconds;
            ShrinkImmunitySeconds = shrinkImmunitySeconds;
            LegsCutSeconds = legsCutSeconds;
            MaxCarriedPotions = maxCarriedPotions;
            ConfusionSeconds = confusionSeconds;
            ConfusionImmunitySeconds = confusionImmunitySeconds;
            MaxCarriedNeckBombs = maxCarriedNeckBombs;
            NeckBreakSeconds = neckBreakSeconds;
            NeckImmunitySeconds = neckImmunitySeconds;
            MaxCarriedBombs = maxCarriedBombs;
            MaxCarriedNeedles = maxCarriedNeedles;
            MaxSerum = maxSerum;
            TomatoPickupAmount = tomatoPickupAmount;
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
