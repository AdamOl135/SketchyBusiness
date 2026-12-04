using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>Every sabotage tunable: rules (ammo, cooldowns), throwing, pickups and how the effects look.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Sabotage Config", fileName = "SabotageConfig")]
    public sealed class SabotageConfig : ScriptableObject
    {
        [Header("Rules")]
        [Tooltip("Items start at zero: everything comes from pickups on the floor, so these stay 0.")]
        [SerializeField] private int tomatoesPerTurn;
        [SerializeField] private int shakeBombsPerTurn;
        [SerializeField] private int poopPerTurn;
        [Tooltip("Seconds between a saboteur's throws.")]
        [SerializeField] private float throwCooldownSeconds = 3f;
        [Tooltip("After a shake ends, the victim can't be shaken again for this long.")]
        [SerializeField] private float shakeImmunitySeconds = 4f;
        [Tooltip("Extra tomatoes a player can carry from pickups.")]
        [SerializeField] private int maxCarried = 4;
        [Tooltip("Tomatoes one tomato pickup gives.")]
        [SerializeField] private int tomatoPickupAmount = 2;
        [Tooltip("Shake bombs a player can carry.")]
        [SerializeField] private int maxCarriedBombs = 2;
        [Tooltip("Needles a player can carry.")]
        [SerializeField] private int maxCarriedNeedles = 2;
        [Tooltip("Extra poop a player can carry from pickups.")]
        [SerializeField] private int maxCarriedPoop = 2;
        [SerializeField] private float minShakeSeconds = 1f;
        [SerializeField] private float maxShakeSeconds = 2f;

        [Header("Throwing")]
        [Tooltip("Horizontal speed used to pick the flight time; slower is easier to dodge.")]
        [SerializeField] private float throwSpeed = 12f;
        [SerializeField] private float minFlightSeconds = 0.3f;
        [SerializeField] private float maxFlightSeconds = 1.4f;
        [SerializeField] private float gravity = 12f;
        [Tooltip("Aim points further than this are pulled in.")]
        [SerializeField] private float maxRange = 30f;
        [Tooltip("Radius used by the host's hit test (generous, so near misses count).")]
        [SerializeField] private float hitRadius = 0.3f;
        [SerializeField] private float maxFlightLifetime = 4f;
        [Tooltip("How far from the thrower's avatar (host view) a throw may start.")]
        [SerializeField] private float originTolerance = 2.5f;

        [Header("Bat")]
        [Tooltip("Hits before the bat breaks.")]
        [SerializeField] private int batHits = 3;
        [SerializeField] private float batCooldownSeconds = 1.5f;
        [Tooltip("Horizontal reach of a swing, in metres.")]
        [SerializeField] private float batReach = 2f;
        [Tooltip("Extra reach the host allows, since it sees other players slightly behind.")]
        [SerializeField] private float batReachSlack = 0.5f;
        [Tooltip("A swing hits within this angle either side of where the swinger looks.")]
        [SerializeField] private float batHalfAngleDegrees = 55f;
        [Tooltip("How far a hit sends the victim sideways, in metres.")]
        [SerializeField] private float knockbackMeters = 3f;
        [Tooltip("How long the slide takes.")]
        [SerializeField] private float knockbackSeconds = 0.5f;
        [Tooltip("The victim is out of control for this long.")]
        [SerializeField] private float tumbleSeconds = 4f;
        [Tooltip("After getting up, the victim can't be hit by the bat again for this long.")]
        [SerializeField] private float batImmunityExtraSeconds = 4f;
        [Tooltip("A broken bat reappears on the map after this long.")]
        [SerializeField] private float batRespawnSeconds = 30f;
        [Tooltip("Slow blink on the victim's screen: closed fraction at the darkest point (0-1).")]
        [Range(0.3f, 1f)]
        [SerializeField] private float blinkClosed = 1f;
        [Tooltip("Slow blinks over the tumble.")]
        [SerializeField] private int blinkCount = 2;

        [Header("Needle")]
        [Tooltip("How close the injector must be, in metres.")]
        [SerializeField] private float needleReach = 2f;
        [SerializeField] private float needleHalfAngleDegrees = 55f;

        [Header("Serum")]
        [Tooltip("How close a player must be to be grabbed, in metres.")]
        [SerializeField] private float grabReach = 2.5f;
        [Tooltip("How far a thrown player flies, in metres.")]
        [SerializeField] private float serumThrowMeters = 12f;
        [Tooltip("A thrown player is out of control for this long after landing.")]
        [SerializeField] private float thrownTumbleSeconds = 3f;
        [Tooltip("How much bigger the arms get while the serum is active.")]
        [SerializeField] private float serumArmScale = 2f;
        [Tooltip("Height above the carrier's feet where the carried player is held.")]
        [SerializeField] private float carryHeight = 2.2f;

        [Header("Neck bomb")]
        [Tooltip("Neck bombs a player can carry.")]
        [SerializeField] private int maxCarriedNeckBombs = 2;
        [Tooltip("How long a broken neck lasts.")]
        [SerializeField] private float neckBreakSeconds = 8f;
        [Tooltip("After a neck has healed it can't be broken again for this long.")]
        [SerializeField] private float neckImmunitySeconds = 6f;
        [Tooltip("Everyone still guessing within this distance (metres) of where the bomb lands has their neck broken.")]
        [SerializeField] private float neckBlastRadius = 3.5f;
        [Tooltip("Neck bomb pickups on the map.")]
        [SerializeField] private int neckBombPickups = 2;
        [Tooltip("How far the victim's own view rolls sideways (degrees).")]
        [SerializeField] private float neckRollDegrees = 32f;
        [Tooltip("How far a broken-neck avatar leans sideways (degrees).")]
        [SerializeField] private float neckLeanDegrees = 22f;
        [Tooltip("Extra tilt of the head (the accessory) on top of the lean (degrees).")]
        [SerializeField] private float neckHeadTiltDegrees = 30f;

        [Header("Confusion potion")]
        [Tooltip("Potions a player can carry.")]
        [SerializeField] private int maxCarriedPotions = 2;
        [Tooltip("How long a hit player's controls stay reversed.")]
        [SerializeField] private float confusionSeconds = 8f;
        [Tooltip("After the controls are back to normal they can't be reversed again for this long.")]
        [SerializeField] private float confusionImmunitySeconds = 5f;
        [Tooltip("Potion pickups on the map.")]
        [SerializeField] private int potionPickups = 2;

        [Header("Chainsaw")]
        [Tooltip("Chops (that hit) one chainsaw has fuel for.")]
        [SerializeField] private int chainsawCharges = 3;
        [SerializeField] private float chainsawCooldownSeconds = 1.2f;
        [Tooltip("Horizontal reach of a chop, in metres.")]
        [SerializeField] private float chainsawReach = 2.2f;
        [SerializeField] private float chainsawHalfAngleDegrees = 60f;
        [Tooltip("How long a chopped player stays small.")]
        [SerializeField] private float shrinkSeconds = 8f;
        [Tooltip("How long a chopped player loses their legs and cannot move.")]
        [SerializeField] private float legsCutSeconds = 5f;
        [Tooltip("How far down the egg body drops onto the floor while the legs are gone (metres).")]
        [SerializeField] private float legsCutBodyDrop = 0.08f;
        [Tooltip("After growing back, a player can't be shrunk again for this long.")]
        [SerializeField] private float shrinkImmunitySeconds = 5f;
        [Tooltip("How big a shrunk player is (1 = normal).")]
        [Range(0.25f, 0.9f)]
        [SerializeField] private float shrinkScale = 0.5f;
        [Tooltip("Walking speed of a shrunk player, as a fraction of normal.")]
        [Range(0.3f, 1f)]
        [SerializeField] private float shrinkSpeedFactor = 0.65f;
        [Tooltip("Chainsaw pickups on the map (one lies there at a time).")]
        [SerializeField] private int chainsawPickups = 1;

        [Header("Stink cloud (poop)")]
        [SerializeField] private float stinkSeconds = 12f;
        [SerializeField] private float stinkRadius = 2.5f;
        [SerializeField] private float stinkHeight = 3f;
        [Tooltip("Clouds at full strength at once; a new one past this fades the oldest early.")]
        [SerializeField] private int maxClouds = 4;
        [SerializeField] private float cloudFadeInSeconds = 1.2f;
        [SerializeField] private float cloudFadeOutSeconds = 2.5f;
        [SerializeField] private float cloudEarlyFadeSeconds = 1.5f;
        [Tooltip("Particles per second per cloud at full strength.")]
        [SerializeField] private float cloudParticlesPerSecond = 26f;
        [Tooltip("Green tint on the screen when standing in a cloud (0-1).")]
        [Range(0f, 1f)]
        [SerializeField] private float stinkTint = 0.4f;
        [Tooltip("How much the air thickens (dark green haze) at the centre of a cloud (0-1).")]
        [Range(0f, 1f)]
        [SerializeField] private float stinkHaze = 0.8f;
        [SerializeField] private float coughIntervalSeconds = 2.5f;

        [Header("Pickups")]
        [Tooltip("Tomato pickups (crates, cabbages, big tomatoes) on the map.")]
        [SerializeField] private int activePickups = 4;
        [Tooltip("Poop-pile pickups on the map.")]
        [SerializeField] private int poopPickups = 3;
        [SerializeField] private int bombPickups = 2;
        [SerializeField] private int needlePickups = 2;
        [SerializeField] private int serumPickups = 1;
        [Tooltip("Coins on the map (for the 'collect coins' mission).")]
        [SerializeField] private int coinPickups = 8;
        [Tooltip("Nothing lies on the map until someone has guessed the word; then a new item appears every this many seconds.")]
        [SerializeField] private float pickupSpawnIntervalSeconds = 2f;
        [Tooltip("The first correct guess of a turn drops this many items at once (one per frame); after that, one every interval.")]
        [SerializeField] private int pickupStartBurst = 6;
        [Tooltip("An item nobody takes disappears after this long.")]
        [SerializeField] private float pickupLifetimeSeconds = 25f;
        [Tooltip("At most this many items (coins included) lie on the map at once; at the cap the oldest makes room.")]
        [SerializeField] private int maxPickupsOnMap = 12;
        [Tooltip("An item blinks for this long before it disappears.")]
        [SerializeField] private float pickupWarnSeconds = 4f;
        [Header("How often each kind appears (relative; a kind's weight is shared by its slots)")]
        [SerializeField] private float tomatoWeight = 4f;
        [SerializeField] private float poopWeight = 3f;
        [SerializeField] private float bombWeight = 2f;
        [SerializeField] private float needleWeight = 1.5f;
        [SerializeField] private float serumWeight = 1f;
        [SerializeField] private float neckBombWeight = 1.5f;
        [SerializeField] private float potionWeight = 1.5f;
        [SerializeField] private float coinWeight = 5f;
        [SerializeField] private float batWeight = 1f;
        [SerializeField] private float chainsawWeight = 1f;
        [Tooltip("How close a player must be to pick something up.")]
        [SerializeField] private float pickupRadius = 1.6f;
        [Tooltip("New pickups keep at least this distance from the others.")]
        [SerializeField] private float pickupSpacing = 2.5f;

        [Header("Splat (victim's screen)")]
        [SerializeField] private int splatsPerHit = 6;
        [Tooltip("Splat size as a fraction of screen height.")]
        [SerializeField] private Vector2 splatSize = new(0.9f, 1.4f);
        [Tooltip("Opacity of a fresh splat: 0.95 is 5% see-through, barely.")]
        [Range(0f, 1f)]
        [SerializeField] private float splatOpacity = 0.95f;
        [Header("Poop splat (victim's screen)")]
        [SerializeField] private int poopSplatsPerHit = 6;
        [SerializeField] private Vector2 poopSplatSize = new(1f, 1.5f);
        [Range(0f, 1f)]
        [SerializeField] private float poopSplatOpacity = 0.95f;
        [SerializeField] private float poopDripSeconds = 13f;
        [Header("Splat common")]
        [SerializeField] private float splatDripSeconds = 10f;
        [Tooltip("How much of every splat one wipe press removes (1 = a whole fresh splat).")]
        [SerializeField] private float wipePerPress = 0.2f;
        [SerializeField] private int maxSplats = 24;

        [Header("Shake")]
        [SerializeField] private float shakePositionAmplitude = 0.12f;
        [SerializeField] private float shakeRotationAmplitude = 3f;
        [SerializeField] private float shakeFrequency = 18f;
        [Tooltip("The small jolt a tomato hit gives (seconds).")]
        [SerializeField] private float joltSeconds = 0.3f;
        [Range(0f, 1f)]
        [SerializeField] private float joltStrength = 0.6f;

        [Header("Low intensity")]
        [Tooltip("Lobby 'Low' setting scales splat opacity and shake strength by this.")]
        [Range(0f, 1f)]
        [SerializeField] private float lowIntensityScale = 0.55f;

        public SabotageRules Rules => new(tomatoesPerTurn, shakeBombsPerTurn, throwCooldownSeconds, shakeImmunitySeconds,
            maxCarried, minShakeSeconds, maxShakeSeconds, poopPerTurn, maxCarriedPoop, batHits, batCooldownSeconds, tumbleSeconds,
            batImmunityExtraSeconds, maxCarriedBombs, maxCarriedNeedles, 1, tomatoPickupAmount, maxCarriedNeckBombs, neckBreakSeconds, neckImmunitySeconds,
            maxCarriedPotions, confusionSeconds, confusionImmunitySeconds, chainsawCharges, chainsawCooldownSeconds, shrinkSeconds, shrinkImmunitySeconds,
            legsCutSeconds);

        public float ChainsawReach => chainsawReach;
        public float ChainsawHalfAngleDegrees => chainsawHalfAngleDegrees;
        public float ShrinkScale => shrinkScale;
        public float ShrinkSpeedFactor => shrinkSpeedFactor;
        public float LegsCutSeconds => legsCutSeconds;
        public float LegsCutBodyDrop => legsCutBodyDrop;
        public int ChainsawPickups => chainsawPickups;

        public float NeckBlastRadius => neckBlastRadius;
        public float NeckRollDegrees => neckRollDegrees;
        public float NeckLeanDegrees => neckLeanDegrees;
        public float NeckHeadTiltDegrees => neckHeadTiltDegrees;
        public float NeckBreakSeconds => neckBreakSeconds;
        public float ConfusionSeconds => confusionSeconds;

        public float NeedleReach => needleReach;
        public float NeedleHalfAngleDegrees => needleHalfAngleDegrees;
        public float GrabReach => grabReach;
        public float SerumThrowMeters => serumThrowMeters;
        public float ThrownTumbleSeconds => thrownTumbleSeconds;
        public float SerumArmScale => serumArmScale;
        public float CarryHeight => carryHeight;

        public float BatReach => batReach;
        public float BatReachSlack => batReachSlack;
        public float BatHalfAngleDegrees => batHalfAngleDegrees;
        public float KnockbackMeters => knockbackMeters;
        public float KnockbackSeconds => knockbackSeconds;
        public float BatRespawnSeconds => batRespawnSeconds;
        public float BlinkClosed => blinkClosed;
        public int BlinkCount => blinkCount;
        public float StinkSeconds => stinkSeconds;
        public float StinkRadius => stinkRadius;
        public float StinkHeight => stinkHeight;
        public int MaxClouds => maxClouds;
        public float CloudFadeInSeconds => cloudFadeInSeconds;
        public float CloudFadeOutSeconds => cloudFadeOutSeconds;
        public float CloudEarlyFadeSeconds => cloudEarlyFadeSeconds;
        public float CloudParticlesPerSecond => cloudParticlesPerSecond;
        public float StinkTint => stinkTint;
        public float StinkHaze => stinkHaze;
        public float CoughIntervalSeconds => coughIntervalSeconds;
        public int PoopPickups => poopPickups;
        public int PoopSplatsPerHit => poopSplatsPerHit;
        public Vector2 PoopSplatSize => poopSplatSize;
        public float PoopSplatOpacity => poopSplatOpacity;
        public float PoopDripSeconds => poopDripSeconds;

        public float ThrowSpeed => throwSpeed;
        public float MinFlightSeconds => minFlightSeconds;
        public float MaxFlightSeconds => maxFlightSeconds;
        public float Gravity => gravity;
        public float MaxRange => maxRange;
        public float HitRadius => hitRadius;
        public float MaxFlightLifetime => maxFlightLifetime;
        public float OriginTolerance => originTolerance;
        public int ActivePickups => activePickups;
        public int BombPickups => bombPickups;
        public int NeedlePickups => needlePickups;
        public int SerumPickups => serumPickups;

        // Slot layout: tomatoes, poop piles, shake bombs, needles, serum, neck bombs, potions, chainsaw, coins, then the bat (always last).
        public int FirstPoopSlot => activePickups;
        public int FirstBombSlot => activePickups + poopPickups;
        public int FirstNeedleSlot => FirstBombSlot + bombPickups;
        public int FirstSerumSlot => FirstNeedleSlot + needlePickups;
        public int FirstNeckBombSlot => FirstSerumSlot + serumPickups;
        public int NeckBombPickups => neckBombPickups;
        public int FirstPotionSlot => FirstNeckBombSlot + neckBombPickups;
        public int PotionPickups => potionPickups;
        public int FirstChainsawSlot => FirstPotionSlot + potionPickups;
        public int FirstCoinSlot => FirstChainsawSlot + chainsawPickups;
        public int CoinPickups => coinPickups;
        public int BatSlot => FirstCoinSlot + coinPickups;
        public float PickupSpawnIntervalSeconds => pickupSpawnIntervalSeconds;
        public int PickupStartBurst => pickupStartBurst;
        public float PickupLifetimeSeconds => pickupLifetimeSeconds;
        public int MaxPickupsOnMap => maxPickupsOnMap;
        public float PickupWarnSeconds => pickupWarnSeconds;

        /// <summary>How likely the pickup slot is to get the next item: its kind's weight shared among the kind's slots.</summary>
        public float SlotWeight(int slot)
        {
            if (slot == BatSlot)
                return batWeight;
            if (slot >= FirstCoinSlot)
                return coinWeight / Mathf.Max(1, coinPickups);
            if (slot >= FirstChainsawSlot)
                return chainsawWeight / Mathf.Max(1, chainsawPickups);
            if (slot >= FirstPotionSlot)
                return potionWeight / Mathf.Max(1, potionPickups);
            if (slot >= FirstNeckBombSlot)
                return neckBombWeight / Mathf.Max(1, neckBombPickups);
            if (slot >= FirstSerumSlot)
                return serumWeight / Mathf.Max(1, serumPickups);
            if (slot >= FirstNeedleSlot)
                return needleWeight / Mathf.Max(1, needlePickups);
            if (slot >= FirstBombSlot)
                return bombWeight / Mathf.Max(1, bombPickups);
            if (slot >= FirstPoopSlot)
                return poopWeight / Mathf.Max(1, poopPickups);
            return tomatoWeight / Mathf.Max(1, activePickups);
        }
        public float PickupRadius => pickupRadius;
        public float PickupSpacing => pickupSpacing;
        public int SplatsPerHit => splatsPerHit;
        public Vector2 SplatSize => splatSize;
        public float SplatOpacity => splatOpacity;
        public float SplatDripSeconds => splatDripSeconds;
        public float WipePerPress => wipePerPress;
        public int MaxSplats => maxSplats;
        public float ShakePositionAmplitude => shakePositionAmplitude;
        public float ShakeRotationAmplitude => shakeRotationAmplitude;
        public float ShakeFrequency => shakeFrequency;
        public float JoltSeconds => joltSeconds;
        public float JoltStrength => joltStrength;
        public float LowIntensityScale => lowIntensityScale;

        /// <summary>Effect strength for a lobby setting: 1 for Normal, the low scale for Low, 0 for Off.</summary>
        public float IntensityFor(SabotageMode mode) => mode switch
        {
            SabotageMode.Normal => 1f,
            SabotageMode.Low => lowIntensityScale,
            _ => 0f
        };
    }
}
