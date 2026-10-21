using Scrubble.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace Scrubble.World
{
    /// <summary>
    /// The local player's camera. Overview (no avatar yet) → third-person Follow (hold right mouse or use the
    /// right stick to look, scroll to zoom, hold F to turn towards the screen) → Held (a fixed pose: the
    /// screen from the podium while drawing, or the stage during the game-over ceremony; cursor free).
    /// The cursor stays visible except while mouse-looking, so the HUD (chat, lobby) is always clickable.
    /// Saboteurs aiming a throw get an over-the-shoulder view; sabotage shakes are layered on top of every mode.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraModeController : MonoBehaviour
    {
        private enum Mode
        {
            Overview,
            Follow,
            Held
        }

        [SerializeField] private CameraRigConfig config;
        [Tooltip("Geometry the follow camera must not pass through.")]
        [SerializeField] private LayerMask collisionMask;
        [Tooltip("Centre of the screen (for 'look at screen').")]
        [SerializeField] private Transform screenFocus;
        [SerializeField] private Transform overviewPose;

        [Header("Input")]
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private InputActionReference lookHoldAction;
        [SerializeField] private InputActionReference zoomAction;
        [SerializeField] private InputActionReference focusAction;

        private Camera viewCamera;
        private Mode mode = Mode.Overview;
        private PlayerAvatar target;
        private Transform heldPose;
        private float heldFieldOfView;
        private float yaw;
        private float pitch;
        private float distance;
        /// <summary>Where scrolling wants the distance; <see cref="distance"/> moves towards it at a constant speed.</summary>
        private float targetDistance;
        private bool mouseLooking;
        private Vector3 shakePosition;
        private Vector3 shakeEuler;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private bool hasBasePose;

        /// <summary>Over-the-shoulder aiming (saboteurs): closer, offset to the side, narrower view. Follow mode only.</summary>
        public bool Aiming { get; set; }

        public bool IsFollowing => mode == Mode.Follow;

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            lookAction.action.Enable();
            lookHoldAction.action.Enable();
            zoomAction.action.Enable();
            focusAction.action.Enable();

            PlayerAvatar.LocalSpawned += Attach;
            if (PlayerAvatar.Local != null)
                Attach(PlayerAvatar.Local);
        }

        private void OnDisable()
        {
            PlayerAvatar.LocalSpawned -= Attach;
            SetMouseLook(false);
        }

        public void EnterDrawing(Transform pose) => HoldPose(pose, config.DrawingFieldOfView);

        public void ExitDrawing() => ReleasePose();

        /// <summary>Blend to a fixed camera pose and stay there until <see cref="ReleasePose"/>.</summary>
        public void HoldPose(Transform pose, float fieldOfView)
        {
            heldPose = pose;
            heldFieldOfView = fieldOfView;
            mode = Mode.Held;
            SetMouseLook(false);
        }

        public void ReleasePose()
        {
            mode = target != null ? Mode.Follow : Mode.Overview;
        }

        /// <summary>Camera-local shake offset applied on top of the current pose (set every frame by <see cref="ScreenShake"/>).</summary>
        public void SetShake(Vector3 localPosition, Vector3 localEuler)
        {
            shakePosition = localPosition;
            shakeEuler = localEuler;
        }

        private void Attach(PlayerAvatar avatar)
        {
            target = avatar;
            yaw = avatar.transform.eulerAngles.y;
            pitch = config.DefaultPitch;
            distance = targetDistance = config.DefaultDistance;
            if (mode == Mode.Overview)
                mode = Mode.Follow;
        }

        private void LateUpdate()
        {
            // Work from the unshaken pose, so the shake never feeds into the smoothing.
            if (hasBasePose)
                transform.SetPositionAndRotation(basePosition, baseRotation);

            if (mode == Mode.Follow && (target == null || !target.IsSpawned))
                mode = Mode.Overview;

            float deltaTime = Time.deltaTime;
            switch (mode)
            {
                case Mode.Follow:
                    UpdateFollow(deltaTime);
                    break;
                case Mode.Held:
                    BlendTo(heldPose.position, heldPose.rotation, heldFieldOfView, deltaTime);
                    break;
                default:
                    BlendTo(overviewPose.position, overviewPose.rotation, config.FollowFieldOfView, deltaTime);
                    break;
            }

            basePosition = transform.position;
            baseRotation = transform.rotation;
            hasBasePose = true;
            if (shakePosition != Vector3.zero || shakeEuler != Vector3.zero)
                transform.SetPositionAndRotation(basePosition + baseRotation * shakePosition, baseRotation * Quaternion.Euler(shakeEuler));
        }

        private void UpdateFollow(float deltaTime)
        {
            ReadLookInput(deltaTime);

            Vector3 pivot = target.transform.position + Vector3.up * config.PivotHeight;
            if (!Aiming && focusAction.action.IsPressed() && !TextInputFocus.IsTyping && screenFocus != null)
                TurnTowards(screenFocus.position - pivot, deltaTime);

            Quaternion orbit = Quaternion.Euler(pitch, yaw, 0f);
            float orbitDistance = distance;
            float fieldOfView = config.FollowFieldOfView;
            if (Aiming)
            {
                pivot += orbit * Vector3.right * config.AimShoulderOffset;
                orbitDistance = Mathf.Min(distance, config.AimDistance);
                fieldOfView = config.AimFieldOfView;
            }
            Vector3 desired = pivot - orbit * Vector3.forward * orbitDistance;

            Vector3 toCamera = desired - pivot;
            if (Physics.SphereCast(pivot, config.CollisionRadius, toCamera.normalized, out RaycastHit hit, toCamera.magnitude, collisionMask, QueryTriggerInteraction.Ignore))
                desired = pivot + toCamera.normalized * Mathf.Max(0.3f, hit.distance);

            float smoothing = 1f - Mathf.Exp(-config.FollowSmoothing * deltaTime);
            transform.position = Vector3.Lerp(transform.position, desired, smoothing);
            transform.rotation = Quaternion.LookRotation(pivot - transform.position, Vector3.up);
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, fieldOfView, smoothing);

            target.Motor.ReferenceYaw = yaw;
        }

        private void ReadLookInput(float deltaTime)
        {
            bool typing = TextInputFocus.IsTyping;
            Vector2 look = lookAction.action.ReadValue<Vector2>();
            bool fromGamepad = lookAction.action.activeControl?.device is Gamepad;

            bool wantsMouseLook = !typing && lookHoldAction.action.IsPressed() && !IsPointerOverUi();
            SetMouseLook(wantsMouseLook || (mouseLooking && lookHoldAction.action.IsPressed()));

            PlayerSettings settings = PlayerSettingsStore.Current;
            float invert = settings.InvertY ? -1f : 1f;
            if (fromGamepad && !typing)
            {
                float speed = config.StickSensitivity * settings.StickSensitivity * deltaTime;
                yaw += look.x * speed;
                pitch -= look.y * speed * invert;
            }
            else if (mouseLooking)
            {
                float speed = config.MouseSensitivity * settings.MouseSensitivity;
                yaw += look.x * speed;
                pitch -= look.y * speed * invert;
            }
            pitch = Mathf.Clamp(pitch, config.MinPitch, config.MaxPitch);

            float scroll = zoomAction.action.ReadValue<float>();
            if (!typing && Mathf.Abs(scroll) > 0.01f && !IsPointerOverUi())
                targetDistance = Mathf.Clamp(targetDistance - Mathf.Sign(scroll) * config.ZoomStep, config.MinDistance, config.MaxDistance);
            distance = Mathf.MoveTowards(distance, targetDistance, config.ZoomSpeed * deltaTime);
        }

        private void TurnTowards(Vector3 direction, float deltaTime)
        {
            if (direction.sqrMagnitude < 0.01f)
                return;

            Quaternion look = Quaternion.LookRotation(direction);
            Vector3 euler = look.eulerAngles;
            float targetPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), config.MinPitch, config.MaxPitch);
            float t = 1f - Mathf.Exp(-config.FocusTurnSpeed * deltaTime);
            yaw = Mathf.LerpAngle(yaw, euler.y, t);
            pitch = Mathf.Lerp(pitch, targetPitch, t);
        }

        private void BlendTo(Vector3 position, Quaternion rotation, float fieldOfView, float deltaTime)
        {
            float t = 1f - Mathf.Exp(-config.ModeBlendSpeed * deltaTime);
            transform.SetPositionAndRotation(Vector3.Lerp(transform.position, position, t), Quaternion.Slerp(transform.rotation, rotation, t));
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, fieldOfView, t);
        }

        private void SetMouseLook(bool active)
        {
            if (mouseLooking == active)
                return;

            mouseLooking = active;
            Cursor.lockState = active ? CursorLockMode.Locked : CursorLockMode.None;
            Cursor.visible = !active;
        }

        private static bool IsPointerOverUi() =>
            EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }
}
