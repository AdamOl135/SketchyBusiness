using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Placeholder first-person arms on the camera: two little arms at the lower corners that sway while walking,
    /// lift when aiming and swing on a throw. Only shown in first person; the real model replaces them later.
    /// </summary>
    public sealed class FirstPersonArms : MonoBehaviour
    {
        [SerializeField] private CameraModeController cameraController;
        [Tooltip("Child of the camera that holds both arms; switched on only in first person.")]
        [SerializeField] private Transform root;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [Tooltip("Tinted with the local player's colour.")]
        [SerializeField] private Renderer[] tintedRenderers;
        [SerializeField] private float bobAmount = 0.015f;
        [SerializeField] private float bobSpeed = 9f;
        [SerializeField] private float aimLift = 0.06f;
        [SerializeField] private float throwSeconds = 0.35f;
        [SerializeField] private float throwDegrees = 70f;

        private Vector3 leftRest;
        private Vector3 rightRest;
        private Quaternion rightRestRotation;
        private Vector3 lastPosition;
        private float speed;
        private float bobPhase;
        private float throwTimer;
        private float swingTimer;
        private float aimBlend;
        private PlayerAvatar subscribedTo;

        /// <summary>The right arm, where the first-person bat is held.</summary>
        public Transform RightArm => rightArm;
        private const float SwingSeconds = 0.4f;
        private MaterialPropertyBlock colorBlock;

        private void Awake()
        {
            leftRest = leftArm.localPosition;
            rightRest = rightArm.localPosition;
            rightRestRotation = rightArm.localRotation;
        }

        private void OnDisable() => Unsubscribe();

        private void LateUpdate()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            bool show = cameraController.IsFirstPerson && local != null;
            if (root.gameObject.activeSelf != show)
                root.gameObject.SetActive(show);
            if (!show)
            {
                Unsubscribe();
                return;
            }

            if (subscribedTo != local)
            {
                Unsubscribe();
                subscribedTo = local;
                subscribedTo.Animator.Thrown += HandleThrown;
                subscribedTo.Animator.Swung += HandleSwung;
                lastPosition = local.transform.position;
                ApplyColor(local);
            }

            if (Time.frameCount % 20 == 0)
                ApplyColor(local);

            float deltaTime = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 delta = local.transform.position - lastPosition;
            lastPosition = local.transform.position;
            float measured = delta.sqrMagnitude > 4f ? 0f : new Vector2(delta.x, delta.z).magnitude / deltaTime;
            speed = Mathf.Lerp(speed, measured, 1f - Mathf.Exp(-10f * deltaTime));

            bobPhase += speed * deltaTime * bobSpeed * 0.25f;
            float bob = Mathf.Sin(bobPhase * Mathf.PI * 2f) * bobAmount * Mathf.Clamp01(speed / 4f);
            aimBlend = Mathf.MoveTowards(aimBlend, cameraController.Aiming ? 1f : 0f, deltaTime * 6f);
            Vector3 lift = Vector3.up * (aimLift * aimBlend);

            leftArm.localPosition = leftRest + Vector3.up * bob + lift;
            rightArm.localPosition = rightRest + Vector3.up * -bob + lift;

            float swing = 0f;
            if (throwTimer > 0f)
            {
                throwTimer -= deltaTime;
                float t = 1f - Mathf.Clamp01(throwTimer / throwSeconds);
                swing = Mathf.Sin(t * Mathf.PI) * throwDegrees;
            }
            float sweep = 0f;
            if (swingTimer > 0f)
            {
                swingTimer -= deltaTime;
                sweep = Mathf.Sin((1f - Mathf.Clamp01(swingTimer / SwingSeconds)) * Mathf.PI);
            }
            // A bat swing whips the arm across the view from right to left.
            rightArm.localRotation = rightRestRotation * Quaternion.Euler(-swing - sweep * 25f, sweep * 75f, 0f);
        }

        private void ApplyColor(PlayerAvatar local)
        {
            colorBlock ??= new MaterialPropertyBlock();
            colorBlock.SetColor("_BaseColor", Scrubble.Gameplay.MatchRoster.ColorOf(local.PlayerId));
            foreach (Renderer part in tintedRenderers)
            {
                if (part != null)
                    part.SetPropertyBlock(colorBlock);
            }
        }

        private void HandleThrown() => throwTimer = throwSeconds;

        private void HandleSwung() => swingTimer = SwingSeconds;

        private void Unsubscribe()
        {
            if (subscribedTo != null && subscribedTo.Animator != null)
            {
                subscribedTo.Animator.Thrown -= HandleThrown;
                subscribedTo.Animator.Swung -= HandleSwung;
            }
            subscribedTo = null;
            throwTimer = 0f;
            swingTimer = 0f;
            aimBlend = 0f;
        }
    }
}
