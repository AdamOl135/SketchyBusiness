using Scrubble.Core;
using Scrubble.Game;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.World
{
    /// <summary>
    /// The local player's camera. Overview (no avatar yet) → Follow (third person) or FirstPerson (the host's view rule)
    /// → Held (a fixed pose: the drawer's eyes on the podium, or the stage during the game-over ceremony).
    /// While the cursor is locked (<see cref="CursorPolicy.Locked"/>) the mouse looks around, the right stick always
    /// does; scroll zooms in third person; hold F turns towards the screen. Saboteurs aiming a throw get a tighter
    /// view. Sabotage shakes are layered on top of every mode. The cursor itself is managed by the UI's cursor controller.
    /// </summary>
    [RequireComponent(typeof(Camera))]
    public sealed class CameraModeController : MonoBehaviour
    {
        private enum Mode
        {
            Overview,
            Follow,
            FirstPerson,
            Held
        }

        [SerializeField] private CameraRigConfig config;
        [Tooltip("Geometry the follow camera must not pass through.")]
        [SerializeField] private LayerMask collisionMask;
        [Tooltip("The loaded map: its screen (for 'look at screen') and the overview pose.")]
        [SerializeField] private MapLoader maps;

        private Transform screenFocus => maps.Current.Screen;
        private Transform overviewPose => maps.Current.OverviewPose;

        [Header("Input")]
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private InputActionReference zoomAction;
        [SerializeField] private InputActionReference focusAction;

        private Camera viewCamera;
        private Mode mode = Mode.Overview;
        private PlayerAvatar target;
        private Transform heldPose;
        private float heldFieldOfView;
        private bool heldHidesBody;
        private bool bodyHidden;
        private ViewMode viewRule = ViewMode.ThirdPerson;
        private float yaw;
        private float pitch;
        private float distance;
        /// <summary>Where scrolling wants the distance; <see cref="distance"/> moves towards it at a constant speed.</summary>
        private float targetDistance;
        private Vector3 shakePosition;
        private Vector3 shakeEuler;
        private float neckRoll;
        private Vector3 basePosition;
        private Quaternion baseRotation;
        private bool hasBasePose;
        private Vector3 smoothedPivot;
        private bool hasPivot;
        private float aimBlend;
        private float clearDistance;
        private bool followSettled;
        private Mode lastMode = Mode.Overview;

        /// <summary>Tighter view while aiming a throw (saboteurs): over the shoulder in third person, zoomed in first person.</summary>
        public bool Aiming { get; set; }

        /// <summary>The player is free-looking (third or first person): not held on a pose and not in the overview.</summary>
        public bool IsFollowing => mode == Mode.Follow || mode == Mode.FirstPerson;

        public bool IsFirstPerson => mode == Mode.FirstPerson;

        /// <summary>A fixed pose is being held (drawing, the ceremony). The cursor is free then.</summary>
        public bool IsHeld => mode == Mode.Held;

        /// <summary>The camera's horizontal facing, for aiming and for turning the avatar to face the view.</summary>
        public float Yaw => yaw;

        /// <summary>First or third person for everyone (the host's rule), applied whenever the camera is free-looking.</summary>
        public void SetViewRule(ViewMode rule)
        {
            if (viewRule == rule)
                return;
            viewRule = rule;
            if (mode == Mode.Follow || mode == Mode.FirstPerson)
                mode = ModeForRule();
        }

        private void Awake()
        {
            viewCamera = GetComponent<Camera>();
        }

        private void OnEnable()
        {
            lookAction.action.Enable();
            zoomAction.action.Enable();
            focusAction.action.Enable();

            PlayerAvatar.LocalSpawned += Attach;
            if (PlayerAvatar.Local != null)
                Attach(PlayerAvatar.Local);
        }

        private void OnDisable()
        {
            PlayerAvatar.LocalSpawned -= Attach;
            SetBodyHidden(false);
        }

        public void EnterDrawing(Transform pose) => HoldPose(pose, config.DrawingFieldOfView, hideOwnBody: true);

        public void ExitDrawing() => ReleasePose();

        /// <summary>
        /// Blend to a fixed camera pose and stay there until <see cref="ReleasePose"/>. With
        /// <paramref name="hideOwnBody"/> the pose is the player's own eyes (the drawer), so their avatar is hidden.
        /// </summary>
        public void HoldPose(Transform pose, float fieldOfView, bool hideOwnBody = false)
        {
            heldPose = pose;
            heldFieldOfView = fieldOfView;
            heldHidesBody = hideOwnBody;
            mode = Mode.Held;
        }

        public void ReleasePose()
        {
            mode = target != null ? ModeForRule() : Mode.Overview;
        }

        /// <summary>Camera-local shake offset applied on top of the current pose (set every frame by <see cref="ScreenShake"/>).</summary>
        public void SetShake(Vector3 localPosition, Vector3 localEuler)
        {
            shakePosition = localPosition;
            shakeEuler = localEuler;
        }

        /// <summary>Tilts the view sideways (degrees; a broken neck), on top of every mode and the shake.</summary>
        public void SetNeckRoll(float degrees) => neckRoll = degrees;

        private Mode ModeForRule() => viewRule == ViewMode.FirstPerson ? Mode.FirstPerson : Mode.Follow;

        private void Attach(PlayerAvatar avatar)
        {
            target = avatar;
            yaw = avatar.transform.eulerAngles.y;
            pitch = config.DefaultPitch;
            distance = targetDistance = config.DefaultDistance;
            if (mode == Mode.Overview)
                mode = ModeForRule();
        }

        private void LateUpdate()
        {
            // Work from the unshaken pose, so the shake never feeds into the smoothing.
            if (hasBasePose)
                transform.SetPositionAndRotation(basePosition, baseRotation);

            if ((mode == Mode.Follow || mode == Mode.FirstPerson) && (target == null || !target.IsSpawned))
                mode = Mode.Overview;

            float deltaTime = Time.deltaTime;
            if (mode != lastMode)
            {
                // Entering the follow view from another pose: glide in once, then track exactly.
                followSettled = false;
                hasPivot = false;
                lastMode = mode;
            }
            switch (mode)
            {
                case Mode.Follow:
                    UpdateFollow(deltaTime);
                    break;
                case Mode.FirstPerson:
                    UpdateFirstPerson(deltaTime);
                    break;
                case Mode.Held:
                    BlendTo(heldPose.position, heldPose.rotation, heldFieldOfView, deltaTime);
                    break;
                default:
                    BlendTo(overviewPose.position, overviewPose.rotation, config.FollowFieldOfView, deltaTime);
                    break;
            }

            SetBodyHidden(mode == Mode.FirstPerson || (mode == Mode.Held && heldHidesBody));
            if (target != null)
                target.Motor.FaceView = mode == Mode.FirstPerson;

            basePosition = transform.position;
            baseRotation = transform.rotation;
            hasBasePose = true;
            if (shakePosition != Vector3.zero || shakeEuler != Vector3.zero || neckRoll != 0f)
                transform.SetPositionAndRotation(basePosition + baseRotation * shakePosition, baseRotation * Quaternion.Euler(shakeEuler) * Quaternion.Euler(0f, 0f, neckRoll));
        }

        private void UpdateFollow(float deltaTime)
        {
            ReadLookInput(deltaTime, config.MinPitch, config.MaxPitch, allowZoom: true);

            Vector3 basePivot = target.transform.position + Vector3.up * config.PivotHeight;
            if (!Aiming && focusAction.action.IsPressed() && !TextInputFocus.IsTyping && screenFocus != null)
                TurnTowards(screenFocus.position - basePivot, deltaTime, config.MinPitch, config.MaxPitch);

            // The camera is rigidly attached to the avatar sideways (the avatar already moves smoothly, so any extra smoothing only
            // makes walking feel floaty); only height is eased, so stairs and jumps do not jerk the view. The view direction comes
            // straight from the mouse, so the camera stops the moment the mouse does, with no drag.
            float smoothing = 1f - Mathf.Exp(-config.FollowSmoothing * deltaTime);
            float easedHeight = hasPivot ? Mathf.Lerp(smoothedPivot.y, basePivot.y, 1f - Mathf.Exp(-config.HeightSmoothing * deltaTime)) : basePivot.y;
            smoothedPivot = new Vector3(basePivot.x, easedHeight, basePivot.z);
            hasPivot = true;
            aimBlend = Mathf.Lerp(aimBlend, Aiming ? 1f : 0f, smoothing);

            Quaternion view = Quaternion.Euler(pitch, yaw, 0f);
            Vector3 pivot = smoothedPivot + view * Vector3.right * (config.AimShoulderOffset * aimBlend);
            float orbitDistance = Mathf.Lerp(distance, Mathf.Min(distance, config.AimDistance), aimBlend);

            // The camera keeps its distance at every angle. Looking up far enough to put it under the floor stops the orbit there and
            // tilts the view instead, rather than pulling the camera in towards the avatar.
            float feetY = target.transform.position.y;
            float lowestOrbit = -Mathf.Asin(Mathf.Clamp01((pivot.y - feetY - config.MinCameraHeight) / orbitDistance)) * Mathf.Rad2Deg;
            float orbitPitch = Mathf.Max(pitch, lowestOrbit);
            float extraLookUp = orbitPitch - pitch; // Degrees the view is tilted beyond the orbit.
            Quaternion orbit = Quaternion.Euler(orbitPitch, yaw, 0f);
            Vector3 toCamera = -(orbit * Vector3.forward);

            // Walls still push the camera in, immediately; it eases back out once the way is clear.
            float allowed = orbitDistance;
            if (Physics.SphereCast(pivot, config.CollisionRadius, toCamera, out RaycastHit hit, orbitDistance, collisionMask, QueryTriggerInteraction.Ignore))
                allowed = Mathf.Max(0.3f, hit.distance);
            clearDistance = allowed < clearDistance || !followSettled ? allowed : Mathf.MoveTowards(clearDistance, allowed, 10f * deltaTime);
            Vector3 desired = pivot + toCamera * clearDistance;

            if (!followSettled)
            {
                float blend = 1f - Mathf.Exp(-config.ModeBlendSpeed * deltaTime);
                transform.position = Vector3.Lerp(transform.position, desired, blend);
                transform.rotation = Quaternion.Slerp(transform.rotation, view, blend);
                followSettled = (transform.position - desired).sqrMagnitude < 0.0025f && Quaternion.Angle(transform.rotation, view) < 1f;
            }
            else
            {
                transform.SetPositionAndRotation(desired, view);
            }
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, Mathf.Lerp(config.FollowFieldOfView, config.AimFieldOfView, aimBlend) + Mathf.Min(config.LookUpFovBoostMax, extraLookUp * config.LookUpFovPerDegree), smoothing);

            target.Motor.ReferenceYaw = yaw;
        }

        private void UpdateFirstPerson(float deltaTime)
        {
            ReadLookInput(deltaTime, config.FirstPersonMinPitch, config.FirstPersonMaxPitch, allowZoom: false);

            if (!Aiming && focusAction.action.IsPressed() && !TextInputFocus.IsTyping && screenFocus != null)
            {
                Vector3 eye = EyePosition();
                TurnTowards(screenFocus.position - eye, deltaTime, config.FirstPersonMinPitch, config.FirstPersonMaxPitch);
            }

            // The eyes sit right on the avatar: no smoothing, so the view never lags behind the body.
            // Knocked down: the head falls with the body, so the view drops and rolls towards the fall.
            float tumble = target.Motor.TumbleBlend;
            Vector3 eyePosition = EyePosition();
            float roll = 0f;
            if (tumble > 0f)
            {
                eyePosition.y -= tumble * (config.FirstPersonEyeHeight - 0.35f);
                float side = Vector3.Dot(target.Motor.TumbleDirection, Quaternion.Euler(0f, yaw, 0f) * Vector3.right);
                roll = -Mathf.Sign(side == 0f ? 1f : side) * tumble * config.TumbleRollDegrees;
            }
            transform.position = eyePosition;
            transform.rotation = Quaternion.Euler(pitch, yaw, roll);

            float fieldOfView = PlayerSettingsStore.Current.FirstPersonFov;
            if (Aiming)
                fieldOfView *= config.FirstPersonAimFovScale;
            float smoothing = 1f - Mathf.Exp(-config.FollowSmoothing * deltaTime);
            viewCamera.fieldOfView = Mathf.Lerp(viewCamera.fieldOfView, fieldOfView, smoothing);

            target.Motor.ReferenceYaw = yaw;
        }

        private Vector3 EyePosition() => target.transform.position + Vector3.up * config.FirstPersonEyeHeight;

        private void ReadLookInput(float deltaTime, float minPitch, float maxPitch, bool allowZoom)
        {
            bool typing = TextInputFocus.IsTyping;
            Vector2 look = CursorPolicy.LookSuppressed ? Vector2.zero : InputScramble.Look(lookAction.action.ReadValue<Vector2>());
            bool fromGamepad = lookAction.action.activeControl?.device is Gamepad;

            PlayerSettings settings = PlayerSettingsStore.Current;
            float invert = settings.InvertY ? -1f : 1f;
            if (fromGamepad && !typing)
            {
                float speed = config.StickSensitivity * settings.StickSensitivity * deltaTime;
                yaw += look.x * speed;
                pitch -= look.y * speed * invert;
            }
            else if (!fromGamepad && CursorPolicy.Locked)
            {
                float speed = config.MouseSensitivity * settings.MouseSensitivity;
                yaw += look.x * speed;
                pitch -= look.y * speed * invert;
            }
            pitch = Mathf.Clamp(pitch, minPitch, maxPitch);

            if (!allowZoom)
                return;

            float scroll = zoomAction.action.ReadValue<float>();
            if (!typing && CursorPolicy.Locked && Mathf.Abs(scroll) > 0.01f)
                targetDistance = Mathf.Clamp(targetDistance - Mathf.Sign(scroll) * config.ZoomStep, config.MinDistance, config.MaxDistance);
            distance = Mathf.MoveTowards(distance, targetDistance, config.ZoomSpeed * deltaTime);
        }

        private void TurnTowards(Vector3 direction, float deltaTime, float minPitch, float maxPitch)
        {
            if (direction.sqrMagnitude < 0.01f)
                return;

            Quaternion look = Quaternion.LookRotation(direction);
            Vector3 euler = look.eulerAngles;
            float targetPitch = Mathf.Clamp(Mathf.DeltaAngle(0f, euler.x), minPitch, maxPitch);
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

        private void SetBodyHidden(bool hidden)
        {
            if (bodyHidden == hidden && (target == null || target.BodyHidden == hidden))
                return;

            bodyHidden = hidden;
            if (target != null)
                target.SetBodyHidden(hidden);
        }
    }
}
