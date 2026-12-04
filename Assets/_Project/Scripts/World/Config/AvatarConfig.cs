using UnityEngine;

namespace Scrubble.World
{
    /// <summary>Movement, anti-cheat tolerance and procedural animation tunables for player avatars.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Avatar Config", fileName = "AvatarConfig")]
    public sealed class AvatarConfig : ScriptableObject
    {
        [Header("Movement")]
        [SerializeField] private float walkSpeed = 4f;
        [SerializeField] private float acceleration = 25f;
        [Tooltip("Degrees per second the avatar turns towards its movement direction.")]
        [SerializeField] private float turnSpeed = 720f;
        [SerializeField] private float jumpSpeed = 5.5f;
        [SerializeField] private float gravity = 20f;
        [SerializeField] private float maxFallSpeed = 30f;

        [Header("Sprint")]
        [Tooltip("Walk speed multiplier while sprinting.")]
        [SerializeField] private float sprintMultiplier = 1.6f;
        [Tooltip("How long a full stamina bar lasts while sprinting.")]
        [SerializeField] private float sprintSeconds = 6f;
        [Tooltip("How long an empty bar takes to refill (after the rest delay).")]
        [SerializeField] private float refillSeconds = 5f;
        [Tooltip("Rest time after sprinting before stamina refills.")]
        [SerializeField] private float refillDelaySeconds = 1f;
        [Tooltip("After running out, sprinting is locked until the bar reaches this much (0-1).")]
        [Range(0f, 1f)]
        [SerializeField] private float resumeThreshold = 0.25f;

        [Header("Host sanity checks")]
        [Tooltip("Allowed speed is sprint speed times this, to absorb network jitter.")]
        [SerializeField] private float speedTolerance = 1.3f;
        [SerializeField] private float checkIntervalSeconds = 0.5f;

        [Header("Animation")]
        [Tooltip("Walk cycles per metre travelled.")]
        [SerializeField] private float strideFrequency = 0.9f;
        [SerializeField] private float armSwingDegrees = 40f;
        [SerializeField] private float footStride = 0.12f;
        [SerializeField] private float footLift = 0.06f;
        [SerializeField] private float bodyWobbleDegrees = 6f;
        [SerializeField] private float bodyBob = 0.04f;
        [SerializeField] private float idleSwayDegrees = 2f;
        [SerializeField] private float idleSwaySpeed = 1.6f;
        [SerializeField] private float landingSquash = 0.18f;
        [SerializeField] private float landingSquashSeconds = 0.18f;
        [Tooltip("Length of the throw swing (seconds).")]
        [SerializeField] private float throwSwingSeconds = 0.45f;
        [Tooltip("How far forward and up the right arm swings when throwing.")]
        [SerializeField] private float throwSwingDegrees = 150f;
        [Header("Bat and tumble")]
        [Tooltip("Length of a bat swing (seconds).")]
        [SerializeField] private float swingSeconds = 0.4f;
        [SerializeField] private float swingRaiseDegrees = 80f;
        [SerializeField] private float swingSweepDegrees = 70f;
        [Tooltip("How far the body tips over when knocked down (90 = flat).")]
        [SerializeField] private float tumbleFallDegrees = 82f;
        [Tooltip("The body pivots about the feet when it falls, so it is raised this much (metres) to lie on the floor instead of in it.")]
        [SerializeField] private float tumbleLift = 0.3f;
        [Tooltip("How long an emote's body animation (and its icon bubble) lasts.")]
        [SerializeField] private float emoteSeconds = 2.2f;

        public float WalkSpeed => walkSpeed;
        public float Acceleration => acceleration;
        public float TurnSpeed => turnSpeed;
        public float JumpSpeed => jumpSpeed;
        public float Gravity => gravity;
        public float MaxFallSpeed => maxFallSpeed;
        public float SprintMultiplier => sprintMultiplier;
        public float SprintSeconds => sprintSeconds;
        public float RefillSeconds => refillSeconds;
        public float RefillDelaySeconds => refillDelaySeconds;
        public float ResumeThreshold => resumeThreshold;
        /// <summary>The fastest an avatar may legitimately move horizontally (the host's cheat check).</summary>
        public float MaxLegitSpeed => walkSpeed * Mathf.Max(1f, sprintMultiplier) * speedTolerance;
        public float SpeedTolerance => speedTolerance;
        public float CheckIntervalSeconds => checkIntervalSeconds;
        public float StrideFrequency => strideFrequency;
        public float ArmSwingDegrees => armSwingDegrees;
        public float FootStride => footStride;
        public float FootLift => footLift;
        public float BodyWobbleDegrees => bodyWobbleDegrees;
        public float BodyBob => bodyBob;
        public float IdleSwayDegrees => idleSwayDegrees;
        public float IdleSwaySpeed => idleSwaySpeed;
        public float LandingSquash => landingSquash;
        public float LandingSquashSeconds => landingSquashSeconds;
        public float ThrowSwingSeconds => throwSwingSeconds;
        public float ThrowSwingDegrees => throwSwingDegrees;
        public float SwingSeconds => swingSeconds;
        public float SwingRaiseDegrees => swingRaiseDegrees;
        public float SwingSweepDegrees => swingSweepDegrees;
        public float TumbleFallDegrees => tumbleFallDegrees;
        public float TumbleLift => tumbleLift;
        public float EmoteSeconds => emoteSeconds;
    }
}
