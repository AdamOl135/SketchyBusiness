using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Procedural animation from the avatar's own motion, so it looks the same on every machine without
    /// sending anything extra: arms swing and feet step with walking speed, the egg body wobbles and bobs,
    /// sways when idle, and squashes on landing. <see cref="PlayThrow"/> adds an overhand swing of the right arm.
    /// </summary>
    public sealed class AvatarAnimator : MonoBehaviour
    {
        [SerializeField] private AvatarConfig config;
        [SerializeField] private AvatarRig rig;

        private Vector3 lastPosition;
        private float phase;
        private float verticalSpeed;
        private float squashTimer;
        private float throwTimer;
        private Vector3 leftFootRest;
        private Vector3 rightFootRest;
        private Vector3 bodyRest;
        private Quaternion leftArmRest;
        private Quaternion rightArmRest;
        private Quaternion tailRest;

        private void Awake()
        {
            lastPosition = transform.position;
            leftFootRest = rig.LeftFoot.localPosition;
            rightFootRest = rig.RightFoot.localPosition;
            bodyRest = rig.Body.localPosition;
            leftArmRest = rig.LeftArm.localRotation;
            rightArmRest = rig.RightArm.localRotation;
            if (rig.Tail != null)
                tailRest = rig.Tail.localRotation;
        }

        /// <summary>Overhand throw with the right arm (triggered on every machine when a launch arrives).</summary>
        public void PlayThrow() => throwTimer = config.ThrowSwingSeconds;

        private void LateUpdate()
        {
            float deltaTime = Mathf.Max(Time.deltaTime, 1e-4f);
            Vector3 delta = transform.position - lastPosition;
            lastPosition = transform.position;

            // Teleports (spawn, podium) are not walking.
            if (delta.sqrMagnitude > 4f)
                delta = Vector3.zero;

            float horizontalSpeed = new Vector2(delta.x, delta.z).magnitude / deltaTime;
            float previousVertical = verticalSpeed;
            verticalSpeed = delta.y / deltaTime;
            if (previousVertical < -3f && verticalSpeed > -0.5f)
                squashTimer = config.LandingSquashSeconds;

            float walk = Mathf.Clamp01(horizontalSpeed / Mathf.Max(0.01f, config.WalkSpeed));
            phase += horizontalSpeed * deltaTime * config.StrideFrequency * Mathf.PI * 2f;

            ApplyLimbs(walk);
            ApplyBody(walk, deltaTime);
        }

        private void ApplyLimbs(float walk)
        {
            float swing = Mathf.Sin(phase) * config.ArmSwingDegrees * walk;
            rig.LeftArm.localRotation = leftArmRest * Quaternion.Euler(swing, 0f, 0f);
            rig.RightArm.localRotation = rightArmRest * Quaternion.Euler(-swing - ThrowAngle(), 0f, 0f);

            float step = Mathf.Sin(phase) * config.FootStride * walk;
            float liftLeft = Mathf.Max(0f, Mathf.Cos(phase)) * config.FootLift * walk;
            float liftRight = Mathf.Max(0f, -Mathf.Cos(phase)) * config.FootLift * walk;
            rig.LeftFoot.localPosition = leftFootRest + new Vector3(0f, liftLeft, -step);
            rig.RightFoot.localPosition = rightFootRest + new Vector3(0f, liftRight, step);

            // The tail swishes lazily when idle and quicker, wider while walking.
            if (rig.Tail != null)
            {
                float swish = Mathf.Sin(Time.time * config.TailSwaySpeed * (1f + walk)) * config.TailSwayDegrees * (1f + walk);
                rig.Tail.localRotation = tailRest * Quaternion.Euler(0f, swish, 0f);
            }
        }

        /// <summary>Arm wind-up then swing forward: 0 → back → over the top → rest, over the throw time.</summary>
        private float ThrowAngle()
        {
            if (throwTimer <= 0f)
                return 0f;

            throwTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(throwTimer / config.ThrowSwingSeconds);
            return Mathf.Sin(t * Mathf.PI) * config.ThrowSwingDegrees;
        }

        private void ApplyBody(float walk, float deltaTime)
        {
            float idle = Mathf.Sin(Time.time * config.IdleSwaySpeed) * config.IdleSwayDegrees * (1f - walk);
            float wobble = Mathf.Sin(phase) * config.BodyWobbleDegrees * walk + idle;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * config.BodyBob * walk;

            rig.Body.localPosition = bodyRest + new Vector3(0f, bob, 0f);
            rig.Body.localRotation = Quaternion.Euler(0f, 0f, wobble);

            float squash = 0f;
            if (squashTimer > 0f)
            {
                squashTimer -= deltaTime;
                squash = Mathf.Sin(Mathf.Clamp01(squashTimer / config.LandingSquashSeconds) * Mathf.PI) * config.LandingSquash;
            }
            rig.Body.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);
        }
    }
}
