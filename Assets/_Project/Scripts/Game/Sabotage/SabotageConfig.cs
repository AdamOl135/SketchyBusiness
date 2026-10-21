using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>Every sabotage tunable: rules (ammo, cooldowns), throwing, pickups and how the effects look.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Sabotage Config", fileName = "SabotageConfig")]
    public sealed class SabotageConfig : ScriptableObject
    {
        [Header("Rules")]
        [SerializeField] private int tomatoesPerTurn = 3;
        [SerializeField] private int shakeBombsPerTurn = 1;
        [Tooltip("Seconds between a saboteur's throws.")]
        [SerializeField] private float throwCooldownSeconds = 3f;
        [Tooltip("After a shake ends, the victim can't be shaken again for this long.")]
        [SerializeField] private float shakeImmunitySeconds = 4f;
        [Tooltip("Extra tomatoes a player can carry from pickups.")]
        [SerializeField] private int maxCarried = 3;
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

        [Header("Pickups")]
        [SerializeField] private int activePickups = 4;
        [SerializeField] private float pickupRespawnSeconds = 20f;
        [Tooltip("How close a player must be to pick something up.")]
        [SerializeField] private float pickupRadius = 1.6f;
        [Tooltip("New pickups keep at least this distance from the others.")]
        [SerializeField] private float pickupSpacing = 2.5f;

        [Header("Splat (victim's screen)")]
        [SerializeField] private int splatsPerHit = 3;
        [Tooltip("Splat size as a fraction of screen height.")]
        [SerializeField] private Vector2 splatSize = new(0.2f, 0.34f);
        [Tooltip("Opacity of a fresh splat; below 1 so the player can still see through a bit.")]
        [Range(0f, 1f)]
        [SerializeField] private float splatOpacity = 0.85f;
        [SerializeField] private float splatDripSeconds = 10f;
        [Tooltip("How much of every splat one wipe press removes (1 = a whole fresh splat).")]
        [SerializeField] private float wipePerPress = 0.2f;
        [SerializeField] private int maxSplats = 15;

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
            maxCarried, minShakeSeconds, maxShakeSeconds);

        public float ThrowSpeed => throwSpeed;
        public float MinFlightSeconds => minFlightSeconds;
        public float MaxFlightSeconds => maxFlightSeconds;
        public float Gravity => gravity;
        public float MaxRange => maxRange;
        public float HitRadius => hitRadius;
        public float MaxFlightLifetime => maxFlightLifetime;
        public float OriginTolerance => originTolerance;
        public int ActivePickups => activePickups;
        public float PickupRespawnSeconds => pickupRespawnSeconds;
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
