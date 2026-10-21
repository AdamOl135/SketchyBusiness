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

        [Header("Host sanity checks")]
        [Tooltip("Allowed speed is walk speed times this, to absorb network jitter.")]
        [SerializeField] private float speedTolerance = 2f;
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
        [SerializeField] private float tailSwayDegrees = 12f;
        [SerializeField] private float tailSwaySpeed = 2.2f;

        public float WalkSpeed => walkSpeed;
        public float Acceleration => acceleration;
        public float TurnSpeed => turnSpeed;
        public float JumpSpeed => jumpSpeed;
        public float Gravity => gravity;
        public float MaxFallSpeed => maxFallSpeed;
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
        public float TailSwayDegrees => tailSwayDegrees;
        public float TailSwaySpeed => tailSwaySpeed;
    }
}
