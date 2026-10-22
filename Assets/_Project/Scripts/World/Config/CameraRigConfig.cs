using UnityEngine;

namespace Scrubble.World
{
    /// <summary>Third-person follow camera and drawing-view tunables.</summary>
    [CreateAssetMenu(menuName = "Scrubble/Camera Rig Config", fileName = "CameraRigConfig")]
    public sealed class CameraRigConfig : ScriptableObject
    {
        [Header("Follow")]
        [SerializeField] private float defaultDistance = 4.5f;
        [SerializeField] private float minDistance = 3f;
        [SerializeField] private float maxDistance = 6f;
        [Tooltip("Distance change per scroll notch.")]
        [SerializeField] private float zoomStep = 0.25f;
        [Tooltip("Metres per second the camera moves when zooming (constant speed, so the zoom is linear).")]
        [SerializeField] private float zoomSpeed = 1.5f;
        [Tooltip("Height of the orbit pivot above the avatar's feet.")]
        [SerializeField] private float pivotHeight = 1.3f;
        [SerializeField] private float minPitch = -45f;
        [Tooltip("The follow camera never goes lower than this above the avatar's feet; looking further up tilts the view instead.")]
        [SerializeField] private float minCameraHeight = 0.2f;
        [Tooltip("How fast the camera's height eases to the avatar's (stairs, jumps).")]
        [SerializeField] private float heightSmoothing = 8f;
        [Tooltip("Looking up past the camera's lowest orbit widens the field of view by this many degrees per degree, so the avatar stays in frame.")]
        [SerializeField] private float lookUpFovPerDegree = 0.5f;
        [SerializeField] private float lookUpFovBoostMax = 20f;
        [SerializeField] private float maxPitch = 60f;
        [SerializeField] private float defaultPitch = 12f;
        [Tooltip("Degrees per pixel of mouse movement while holding the look button.")]
        [SerializeField] private float mouseSensitivity = 0.15f;
        [Tooltip("Degrees per second at full gamepad stick deflection.")]
        [SerializeField] private float stickSensitivity = 160f;
        [SerializeField] private float collisionRadius = 0.25f;
        [SerializeField] private float followSmoothing = 12f;
        [Tooltip("How quickly holding 'look at screen' turns the camera towards it.")]
        [SerializeField] private float focusTurnSpeed = 6f;

        [Header("Drawing view")]
        [Tooltip("Wide enough that the screen sits between the HUD side panels.")]
        [SerializeField] private float drawingFieldOfView = 57f;
        [SerializeField] private float followFieldOfView = 60f;
        [SerializeField] private float modeBlendSpeed = 6f;

        [Header("First person")]
        [Tooltip("Camera height above the avatar's feet (egg height is 1.2 m).")]
        [SerializeField] private float firstPersonEyeHeight = 1f;
        [SerializeField] private float firstPersonMinPitch = -85f;
        [SerializeField] private float firstPersonMaxPitch = 85f;
        [Tooltip("How far the first-person view rolls towards the fall when knocked down.")]
        [SerializeField] private float tumbleRollDegrees = 70f;
        [Tooltip("Aiming narrows the first-person field of view to this fraction.")]
        [Range(0.3f, 1f)]
        [SerializeField] private float firstPersonAimFovScale = 0.7f;

        [Header("Aiming (saboteurs)")]
        [Tooltip("Camera distance while aiming a throw.")]
        [SerializeField] private float aimDistance = 2.6f;
        [Tooltip("Sideways pivot offset while aiming, so the avatar doesn't block the crosshair.")]
        [SerializeField] private float aimShoulderOffset = 0.6f;
        [SerializeField] private float aimFieldOfView = 52f;

        public float DefaultDistance => defaultDistance;
        public float MinDistance => minDistance;
        public float MaxDistance => maxDistance;
        public float ZoomStep => zoomStep;
        public float ZoomSpeed => zoomSpeed;
        public float PivotHeight => pivotHeight;
        public float MinPitch => minPitch;
        public float MinCameraHeight => minCameraHeight;
        public float HeightSmoothing => heightSmoothing;
        public float LookUpFovPerDegree => lookUpFovPerDegree;
        public float LookUpFovBoostMax => lookUpFovBoostMax;
        public float MaxPitch => maxPitch;
        public float DefaultPitch => defaultPitch;
        public float MouseSensitivity => mouseSensitivity;
        public float StickSensitivity => stickSensitivity;
        public float CollisionRadius => collisionRadius;
        public float FollowSmoothing => followSmoothing;
        public float FocusTurnSpeed => focusTurnSpeed;
        public float DrawingFieldOfView => drawingFieldOfView;
        public float FollowFieldOfView => followFieldOfView;
        public float ModeBlendSpeed => modeBlendSpeed;
        public float FirstPersonEyeHeight => firstPersonEyeHeight;
        public float TumbleRollDegrees => tumbleRollDegrees;
        public float FirstPersonMinPitch => firstPersonMinPitch;
        public float FirstPersonMaxPitch => firstPersonMaxPitch;
        public float FirstPersonAimFovScale => firstPersonAimFovScale;
        public float AimDistance => aimDistance;
        public float AimShoulderOffset => aimShoulderOffset;
        public float AimFieldOfView => aimFieldOfView;
    }
}
