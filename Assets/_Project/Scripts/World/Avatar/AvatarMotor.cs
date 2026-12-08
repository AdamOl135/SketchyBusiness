using Scrubble.Core;
using Unity.Netcode;
using Unity.Netcode.Components;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.World
{
    /// <summary>
    /// Owner-side movement: walk relative to the camera, jump, gravity. Other machines see the result through
    /// the owner-authoritative <see cref="NetworkTransform"/>; the host only sanity-checks it
    /// (<see cref="AvatarBoundsGuard"/>). Non-owners swap the CharacterController for a plain capsule collider,
    /// so the local player bumps into them without anyone being pushed.
    /// </summary>
    public sealed class AvatarMotor : NetworkBehaviour
    {
        [SerializeField] private AvatarConfig config;
        [SerializeField] private CharacterController controller;
        [SerializeField] private CapsuleCollider remoteCollider;
        [SerializeField] private NetworkTransform networkTransform;

        [Header("Input")]
        [SerializeField] private InputActionReference moveAction;
        [SerializeField] private InputActionReference jumpAction;
        [SerializeField] private InputActionReference sprintAction;

        private Vector3 velocity;
        private Stamina stamina;
        private float tumbleElapsed;
        private float tumbleTotal;
        private float slideRemaining;
        private float slideSeconds;
        private float slideMeters;
        private bool carried;
        private bool launching;
        private float launchAge;
        private Vector3 launchHorizontal;
        private Vector3 launchDirection;
        private float launchTumbleSeconds;

        private const float LaunchAngleDegrees = 40f;

        /// <summary>Yaw (degrees) that "forward" input follows; set by the camera.</summary>
        public float ReferenceYaw { get; set; }

        /// <summary>When locked (e.g. drawing at the podium) input is ignored and the avatar stays put.</summary>
        public bool Locked { get; set; }

        /// <summary>First person: the body always faces where the camera looks, instead of the walking direction.</summary>
        public bool FaceView { get; set; }

        /// <summary>Aiming a throw: the body turns to face where the camera looks.</summary>
        public bool AimFacing { get; set; }

        /// <summary>Sprint stamina (0..1); only meaningful on the owner's machine.</summary>
        public Stamina Stamina => stamina ??= new Stamina(config.SprintSeconds, config.RefillSeconds, config.RefillDelaySeconds, config.ResumeThreshold);

        public bool IsSprinting { get; private set; }

        /// <summary>Walking speed as a fraction of normal (a chainsaw victim, shrunk, is slower). Owner only.</summary>
        public float SpeedFactor { get; set; } = 1f;

        /// <summary>Legs cut off by the chainsaw: cannot walk, sprint or jump, but can still look around and chat. Owner only.</summary>
        public bool Rooted { get; set; }

        /// <summary>Knocked over: input is ignored until the tumble ends (owner only).</summary>
        public bool IsTumbling => tumbleElapsed < tumbleTotal;

        /// <summary>How far down the avatar is (0 standing, 1 flat), from the shared <see cref="TumbleCurve"/>.</summary>
        public float TumbleBlend => IsTumbling ? TumbleCurve.Blend(tumbleElapsed, tumbleTotal) : 0f;

        /// <summary>The direction the avatar fell towards (world, horizontal).</summary>
        public Vector3 TumbleDirection { get; private set; } = Vector3.forward;

        public bool IsGrounded => controller.enabled && controller.isGrounded;

        /// <summary>Held overhead by another player (owner only): their movement is driven by the carrier.</summary>
        public bool IsCarried => carried;

        /// <summary>Flying after being thrown (owner only).</summary>
        public bool IsLaunched => launching;

        private float LaunchSpeed(float meters) => Mathf.Sqrt(config.Gravity * meters / Mathf.Sin(2f * LaunchAngleDegrees * Mathf.Deg2Rad));

        /// <summary>How long a throw over <paramref name="meters"/> takes (same on every machine, from the shared gravity).</summary>
        public float LaunchFlightSeconds(float meters) => 2f * LaunchSpeed(meters) * Mathf.Sin(LaunchAngleDegrees * Mathf.Deg2Rad) / config.Gravity;

        /// <summary>Owner only: lifted overhead. The controller is switched off and <see cref="SetCarriedPose"/> places the body.</summary>
        public void BeginCarried()
        {
            if (!IsOwner || carried)
                return;

            carried = true;
            launching = false;
            velocity = Vector3.zero;
            slideRemaining = 0f;
            tumbleElapsed = tumbleTotal;
            controller.enabled = false;
        }

        /// <summary>Owner only: where the carrier holds us this frame.</summary>
        public void SetCarriedPose(Vector3 position, Quaternion rotation)
        {
            if (IsOwner && carried)
                transform.SetPositionAndRotation(position, rotation);
        }

        /// <summary>Owner only: put down (we drop from where we were held).</summary>
        public void EndCarried()
        {
            if (!IsOwner || !carried)
                return;

            carried = false;
            velocity = Vector3.zero;
            tumbleElapsed = tumbleTotal;
            slideRemaining = 0f;
            controller.enabled = true;
        }

        /// <summary>
        /// Owner only: thrown <paramref name="meters"/> along <paramref name="direction"/> (a fixed arc, walls stop it); on landing
        /// the avatar is out of control for <paramref name="tumbleSeconds"/>.
        /// </summary>
        public void Launch(Vector3 direction, float meters, float tumbleSeconds)
        {
            if (!IsOwner)
                return;

            EndCarried();
            direction.y = 0f;
            launchDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.forward;
            float speed = LaunchSpeed(meters);
            launchHorizontal = launchDirection * (speed * Mathf.Cos(LaunchAngleDegrees * Mathf.Deg2Rad));
            velocity = new Vector3(launchHorizontal.x, speed * Mathf.Sin(LaunchAngleDegrees * Mathf.Deg2Rad), launchHorizontal.z);
            launchTumbleSeconds = tumbleSeconds;
            launchAge = 0f;
            launching = true;
            slideRemaining = 0f;
            Stamina.Reset();
        }

        public override void OnNetworkSpawn()
        {
            // Netcode instantiates at the prefab's origin and then moves the object to its spawn point. A
            // CharacterController that was already enabled would keep the origin and snap back on its first
            // Move, so both colliders start disabled in the prefab and are only enabled here, after placement.
            controller.enabled = false;
            controller.enabled = IsOwner;
            remoteCollider.enabled = !IsOwner;

            if (IsOwner)
            {
                moveAction.action.Enable();
                jumpAction.action.Enable();
                sprintAction.action.Enable();
                ReferenceYaw = transform.eulerAngles.y;
            }
        }

        private void Update()
        {
            if (!IsSpawned || !IsOwner || carried)
                return;

            float deltaTime = Time.deltaTime;
            bool tumbling = IsTumbling;
            if (tumbling)
                tumbleElapsed += deltaTime;
            bool acceptInput = !Locked && !TextInputFocus.GameplayPaused && !tumbling && !launching;
            bool canMove = acceptInput && !Rooted;

            Vector2 input = canMove ? Vector2.ClampMagnitude(InputScramble.Move(moveAction.action.ReadValue<Vector2>()), 1f) : Vector2.zero;
            bool wantsSprint = canMove && input.sqrMagnitude > 0.04f && sprintAction.action.IsPressed();
            IsSprinting = Stamina.Tick(deltaTime, wantsSprint);
            Quaternion yaw = Quaternion.Euler(0f, ReferenceYaw, 0f);
            float speed = config.WalkSpeed * SpeedFactor * (IsSprinting ? config.SprintMultiplier : 1f);
            Vector3 desired = yaw * new Vector3(input.x, 0f, input.y) * speed;

            Vector3 horizontal;
            if (launching)
            {
                horizontal = launchHorizontal; // In the air: the throw decides.
                launchAge += deltaTime;
            }
            else if (slideRemaining > 0f)
            {
                // The knockback slide: fastest at first, easing to a stop (the distances add up to slideMeters).
                float left = slideRemaining / slideSeconds;
                horizontal = TumbleDirection * (2f * slideMeters / slideSeconds * left);
                slideRemaining -= deltaTime;
            }
            else
            {
                horizontal = Vector3.MoveTowards(new Vector3(velocity.x, 0f, velocity.z), desired, config.Acceleration * (IsSprinting ? config.SprintMultiplier : 1f) * deltaTime);
            }
            velocity.x = horizontal.x;
            velocity.z = horizontal.z;

            if (launching && launchAge < 0.15f)
            {
                velocity.y = Mathf.Max(velocity.y - config.Gravity * deltaTime, -config.MaxFallSpeed); // Lifting off: ignore the floor.
            }
            else if (controller.isGrounded)
            {
                velocity.y = -1f; // Keep a little downward pressure so isGrounded stays stable on slopes.
                if (canMove && jumpAction.action.WasPressedThisFrame())
                    velocity.y = config.JumpSpeed;
            }
            else
            {
                velocity.y = Mathf.Max(velocity.y - config.Gravity * deltaTime, -config.MaxFallSpeed);
            }

            if (tumbling || launching)
            {
                // Lying on the ground or flying: the body keeps its facing.
            }
            else if (FaceView || AimFacing)
            {
                Quaternion facing = Quaternion.Euler(0f, ReferenceYaw, 0f);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, config.TurnSpeed * deltaTime);
            }
            else if (horizontal.sqrMagnitude > 0.01f)
            {
                Quaternion facing = Quaternion.LookRotation(horizontal, Vector3.up);
                transform.rotation = Quaternion.RotateTowards(transform.rotation, facing, config.TurnSpeed * deltaTime);
            }

            controller.Move(velocity * deltaTime);

            if (launching && launchAge > 0.15f && controller.isGrounded)
            {
                // Landed: a short slide, then out of control for a while.
                launching = false;
                velocity = Vector3.zero;
                StartTumble(launchDirection, 1f, 0.3f, launchTumbleSeconds);
            }
        }

        /// <summary>
        /// Owner only: knocked over. Slides <paramref name="meters"/> along <paramref name="direction"/> over
        /// <paramref name="slideSeconds"/> (walls stop it), then stays out of control until <paramref name="tumbleSeconds"/> is up.
        /// </summary>
        public void StartTumble(Vector3 direction, float meters, float slideSeconds, float tumbleSeconds)
        {
            if (!IsOwner)
                return;

            direction.y = 0f;
            TumbleDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.forward;
            tumbleElapsed = 0f;
            tumbleTotal = Mathf.Max(0.1f, tumbleSeconds);
            slideMeters = meters;
            this.slideSeconds = Mathf.Max(0.05f, slideSeconds);
            slideRemaining = this.slideSeconds;
            Stamina.Reset();
        }

        /// <summary>Owner only: jump to a position and facing (spawn, podium, host correction).</summary>
        public void Teleport(Vector3 position, float yaw)
        {
            if (!IsOwner)
                return;

            velocity = Vector3.zero;
            launching = false;
            if (carried)
            {
                carried = false;
                controller.enabled = true;
            }
            tumbleElapsed = tumbleTotal; // A teleport (new turn, podium) ends any tumble.
            slideRemaining = 0f;
            Stamina.Reset();
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            controller.enabled = false;
            transform.SetPositionAndRotation(position, rotation);
            networkTransform.Teleport(position, rotation, transform.localScale);
            controller.enabled = true;
        }
    }
}
