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

        /// <summary>Knocked over: input is ignored until the tumble ends (owner only).</summary>
        public bool IsTumbling => tumbleElapsed < tumbleTotal;

        /// <summary>How far down the avatar is (0 standing, 1 flat), from the shared <see cref="TumbleCurve"/>.</summary>
        public float TumbleBlend => IsTumbling ? TumbleCurve.Blend(tumbleElapsed, tumbleTotal) : 0f;

        /// <summary>The direction the avatar fell towards (world, horizontal).</summary>
        public Vector3 TumbleDirection { get; private set; } = Vector3.forward;

        public bool IsGrounded => controller.enabled && controller.isGrounded;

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
            if (!IsSpawned || !IsOwner)
                return;

            float deltaTime = Time.deltaTime;
            bool tumbling = IsTumbling;
            if (tumbling)
                tumbleElapsed += deltaTime;
            bool acceptInput = !Locked && !TextInputFocus.IsTyping && !tumbling;

            Vector2 input = acceptInput ? Vector2.ClampMagnitude(moveAction.action.ReadValue<Vector2>(), 1f) : Vector2.zero;
            bool wantsSprint = acceptInput && input.sqrMagnitude > 0.04f && sprintAction.action.IsPressed();
            IsSprinting = Stamina.Tick(deltaTime, wantsSprint);
            Quaternion yaw = Quaternion.Euler(0f, ReferenceYaw, 0f);
            float speed = config.WalkSpeed * (IsSprinting ? config.SprintMultiplier : 1f);
            Vector3 desired = yaw * new Vector3(input.x, 0f, input.y) * speed;

            Vector3 horizontal;
            if (slideRemaining > 0f)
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

            if (controller.isGrounded)
            {
                velocity.y = -1f; // Keep a little downward pressure so isGrounded stays stable on slopes.
                if (acceptInput && jumpAction.action.WasPressedThisFrame())
                    velocity.y = config.JumpSpeed;
            }
            else
            {
                velocity.y = Mathf.Max(velocity.y - config.Gravity * deltaTime, -config.MaxFallSpeed);
            }

            if (tumbling)
            {
                // Lying on the ground: the body keeps its facing.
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
