using Scrubble.Core;
using Scrubble.Game;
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
        /// <summary>Footsteps are meant to sit under everything else.</summary>
        private const float FootstepVolume = 0.14f;

        private float phase;
        private int lastStepIndex;
        private float verticalSpeed;
        private float squashTimer;
        private float throwTimer;
        private float swingTimer;
        private float armScaleCurrent = 1f;
        private float armScaleTarget = 1f;
        private float carryBlend;
        private bool carrying;
        private bool heldDown;
        private float carryFlailTime;
        private EmoteKind emoteKind;
        private float emoteElapsed = 999f;
        private float tumbleElapsed = 999f;
        private float tumbleTotal;
        private Vector3 tumbleDirection = Vector3.forward;
        private Vector3 leftFootRest;
        private Vector3 rightFootRest;
        private Vector3 bodyRest;
        private Quaternion leftArmRest;
        private Quaternion rightArmRest;
        private Quaternion accessoryRest = Quaternion.identity;
        private bool neckBroken;
        private int neckSide = 1;
        private float neckLean;
        private float neckHeadTilt;
        private float neckBlend;
        private bool confused;
        private float confusedBlend;
        private bool legsCut;
        private float legsCutDrop;
        private float legsCutBlend;

        private void Awake()
        {
            lastPosition = transform.position;
            leftFootRest = rig.LeftFoot.localPosition;
            rightFootRest = rig.RightFoot.localPosition;
            bodyRest = rig.Body.localPosition;
            leftArmRest = rig.LeftArm.localRotation;
            rightArmRest = rig.RightArm.localRotation;
            if (rig.AccessorySocket != null)
                accessoryRest = rig.AccessorySocket.localRotation;
        }

        /// <summary>Reversed controls (a confusion potion): the body staggers about.</summary>
        public void SetConfused(bool value) => confused = value;

        /// <summary>Chainsaw cut off the feet: the egg body settles onto the floor with a subtle helpless wobble.</summary>
        public void SetLegsCut(bool cut, float dropMeters)
        {
            legsCut = cut;
            legsCutDrop = dropMeters;
        }

        /// <summary>A neck bomb broke (or healed) the neck: the body leans to one side and the head (the accessory) flops further over.</summary>
        public void SetNeckBroken(bool broken, int side, float leanDegrees, float headTiltDegrees)
        {
            neckBroken = broken;
            neckSide = side >= 0 ? 1 : -1;
            neckLean = leanDegrees;
            neckHeadTilt = headTiltDegrees;
        }

        /// <summary>A cough: the body squashes and bounces once (stink clouds).</summary>
        public void PlayCough() => squashTimer = config.LandingSquashSeconds;

        /// <summary>A throw started (the first-person arms mirror it).</summary>
        public event System.Action Thrown;

        /// <summary>A bat swing started (the first-person arms mirror it).</summary>
        public event System.Action Swung;

        /// <summary>Swing the bat: the right arm sweeps across and the body twists with it.</summary>
        public void PlaySwing()
        {
            swingTimer = config.SwingSeconds;
            Swung?.Invoke();
        }

        /// <summary>
        /// Knocked over (every machine plays this): the body falls towards <paramref name="direction"/> (world), lies there
        /// flailing, then gets up. Purely visual; the owner's movement lock is the motor's tumble.
        /// </summary>
        public void PlayTumble(Vector3 direction, float seconds)
        {
            direction.y = 0f;
            tumbleDirection = direction.sqrMagnitude > 1e-4f ? direction.normalized : Vector3.forward;
            tumbleTotal = Mathf.Max(0.1f, seconds);
            tumbleElapsed = 0f;
        }

        /// <summary>Starts an emote's body animation (every machine plays it). Walking, a knock-down or being carried cuts it short.</summary>
        public void PlayEmote(EmoteKind kind)
        {
            emoteKind = kind;
            emoteElapsed = 0f;
        }

        /// <summary>Arm size (the serum makes them big); eased, so they grow and shrink visibly.</summary>
        public void SetArmScale(float scale) => armScaleTarget = scale;

        /// <summary>Holding a player overhead: both arms up.</summary>
        public void SetCarrying(bool value) => carrying = value;

        /// <summary>Being carried: lies flat and flails until released.</summary>
        public void SetCarriedHold(bool value)
        {
            if (value && !heldDown)
            {
                tumbleDirection = transform.right;
                carryFlailTime = 0f;
            }
            heldDown = value;
        }

        /// <summary>Overhand throw with the right arm (triggered on every machine when a launch arrives).</summary>
        public void PlayThrow()
        {
            throwTimer = config.ThrowSwingSeconds;
            Thrown?.Invoke();
        }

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

            bool tumbling = tumbleElapsed < tumbleTotal;
            float walk = heldDown || tumbling ? 0f : Mathf.Clamp01(horizontalSpeed / Mathf.Max(0.01f, config.WalkSpeed));
            if (!heldDown && !tumbling)
                phase += horizontalSpeed * deltaTime * config.StrideFrequency * Mathf.PI * 2f;

            // A foot lands whenever its lift ends (the lift is the positive half of cos(phase)): one footstep each half stride.
            int stepIndex = Mathf.FloorToInt((phase - Mathf.PI * 0.5f) / Mathf.PI);
            if (stepIndex != lastStepIndex)
            {
                lastStepIndex = stepIndex;
                // Every second landing only: half the rate of the feet.
                if ((stepIndex & 1) == 0 && !legsCut && !heldDown && !tumbling && walk > 0.35f && Mathf.Abs(verticalSpeed) < 1f && SfxPlayer.Instance != null)
                    SfxPlayer.Instance.PlayAt(Sfx.Footstep, transform.position, FootstepVolume * (0.7f + 0.3f * walk));
            }

            ApplyLimbs(walk);
            ApplyBody(walk, deltaTime);
            ApplyCarryAndSize(deltaTime);
            ApplyEmote(walk, deltaTime);
            ApplyNeck(deltaTime);
        }

        private void ApplyNeck(float deltaTime)
        {
            confusedBlend = Mathf.MoveTowards(confusedBlend, confused ? 1f : 0f, 3f * deltaTime);
            if (confusedBlend > 0f)
                rig.Body.localRotation *= Quaternion.Euler(Mathf.Sin(Time.time * 3.1f) * 10f * confusedBlend, Mathf.Sin(Time.time * 1.3f) * 25f * confusedBlend, Mathf.Sin(Time.time * 2.4f) * 12f * confusedBlend);

            neckBlend = Mathf.MoveTowards(neckBlend, neckBroken ? 1f : 0f, 3.5f * deltaTime);
            Transform socket = rig.AccessorySocket;
            if (neckBlend <= 0f)
            {
                if (socket != null)
                    socket.localRotation = accessoryRest;
                return;
            }

            // Limp: a slow loll on top of the lean.
            float loll = Mathf.Sin(Time.time * 1.9f) * 3f;
            rig.Body.localRotation *= Quaternion.Euler(0f, 0f, neckSide * (neckLean + loll) * neckBlend);
            if (socket != null)
                socket.localRotation = accessoryRest * Quaternion.Euler(0f, 0f, neckSide * neckHeadTilt * neckBlend);
        }

        /// <summary>Adds the running emote's pose on top of everything else; ends it if the avatar starts doing something else.</summary>
        private void ApplyEmote(float walk, float deltaTime)
        {
            if (emoteElapsed >= config.EmoteSeconds)
                return;

            bool busy = walk > 0.3f || carrying || heldDown || tumbleElapsed < tumbleTotal;
            emoteElapsed += deltaTime;
            if (busy || emoteElapsed >= config.EmoteSeconds)
            {
                emoteElapsed = config.EmoteSeconds;
                return;
            }

            EmotePose pose = EmotePose.Evaluate(emoteKind, emoteElapsed, config.EmoteSeconds);
            rig.Body.localPosition += pose.BodyOffset;
            rig.Body.localRotation *= Quaternion.Euler(pose.BodyEuler);
            rig.Body.localScale = Vector3.Scale(rig.Body.localScale, pose.BodyScale);
            rig.LeftArm.localRotation *= Quaternion.Euler(pose.LeftArmEuler);
            rig.RightArm.localRotation *= Quaternion.Euler(pose.RightArmEuler);
        }

        private void ApplyCarryAndSize(float deltaTime)
        {
            armScaleCurrent = Mathf.MoveTowards(armScaleCurrent, armScaleTarget, 2.5f * deltaTime);
            rig.LeftArm.localScale = Vector3.one * armScaleCurrent;
            rig.RightArm.localScale = Vector3.one * armScaleCurrent;

            carryBlend = Mathf.MoveTowards(carryBlend, carrying ? 1f : 0f, 5f * deltaTime);
            if (carryBlend <= 0f)
                return;

            // Both arms straight up (and a little forward), holding the player overhead.
            rig.LeftArm.localRotation = Quaternion.Slerp(rig.LeftArm.localRotation, Quaternion.Euler(-165f, 0f, 10f), carryBlend);
            rig.RightArm.localRotation = Quaternion.Slerp(rig.RightArm.localRotation, Quaternion.Euler(-165f, 0f, -10f), carryBlend);
        }

        private void ApplyLimbs(float walk)
        {
            float swing = Mathf.Sin(phase) * config.ArmSwingDegrees * walk;
            rig.LeftArm.localRotation = leftArmRest * Quaternion.Euler(swing, 0f, 0f);
            float swingBlend = SwingBlend();
            rig.RightArm.localRotation = rightArmRest * Quaternion.Euler(-swing - ThrowAngle() - swingBlend * config.SwingRaiseDegrees, 0f, -swingBlend * config.SwingSweepDegrees);

            float step = Mathf.Sin(phase) * config.FootStride * walk;
            float liftLeft = Mathf.Max(0f, Mathf.Cos(phase)) * config.FootLift * walk;
            float liftRight = Mathf.Max(0f, -Mathf.Cos(phase)) * config.FootLift * walk;
            rig.LeftFoot.localPosition = leftFootRest + new Vector3(0f, liftLeft, -step);
            rig.RightFoot.localPosition = rightFootRest + new Vector3(0f, liftRight, step);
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

        /// <summary>0 → 1 → 0 over the swing: wind up, whip across, settle.</summary>
        private float SwingBlend()
        {
            if (swingTimer <= 0f)
                return 0f;

            swingTimer -= Time.deltaTime;
            float t = 1f - Mathf.Clamp01(swingTimer / config.SwingSeconds);
            return Mathf.Sin(t * Mathf.PI);
        }

        private void ApplyBody(float walk, float deltaTime)
        {
            legsCutBlend = Mathf.MoveTowards(legsCutBlend, legsCut ? 1f : 0f, 5f * deltaTime);
            float idle = Mathf.Sin(Time.time * config.IdleSwaySpeed) * config.IdleSwayDegrees * (1f - walk);
            float helplessWobble = Mathf.Sin(Time.time * 5.2f) * 5.5f * legsCutBlend;
            float wobble = Mathf.Sin(phase) * config.BodyWobbleDegrees * walk + idle + helplessWobble;
            float bob = Mathf.Abs(Mathf.Sin(phase)) * config.BodyBob * walk;

            rig.Body.localPosition = bodyRest + new Vector3(0f, bob - legsCutDrop * legsCutBlend, 0f);
            rig.Body.localRotation = Quaternion.Euler(0f, 0f, wobble);

            float squash = 0f;
            if (squashTimer > 0f)
            {
                squashTimer -= deltaTime;
                squash = Mathf.Sin(Mathf.Clamp01(squashTimer / config.LandingSquashSeconds) * Mathf.PI) * config.LandingSquash;
            }
            rig.Body.localScale = new Vector3(1f + squash, 1f - squash, 1f + squash);

            ApplyTumble(deltaTime);
        }

        private void ApplyTumble(float deltaTime)
        {
            float blend;
            float flailTime;
            if (heldDown)
            {
                blend = 1f; // Carried: lying flat for as long as we are held.
                carryFlailTime += deltaTime;
                flailTime = carryFlailTime;
                tumbleDirection = transform.right;
            }
            else
            {
                if (tumbleElapsed >= tumbleTotal)
                    return;

                tumbleElapsed += deltaTime;
                blend = TumbleCurve.Blend(tumbleElapsed, tumbleTotal);
                if (blend <= 0f)
                    return;
                flailTime = tumbleElapsed;
            }

            // Fall over towards the knock direction, pivoting about the feet; the arms flop around while down.
            Vector3 axis = Vector3.Cross(Vector3.up, tumbleDirection);
            rig.Body.rotation = Quaternion.AngleAxis(blend * config.TumbleFallDegrees, axis) * rig.Body.rotation;
            rig.Body.localPosition += Vector3.up * (blend * config.TumbleLift);
            float flail = Mathf.Sin(flailTime * 11f) * blend * 55f;
            rig.LeftArm.localRotation *= Quaternion.Euler(flail, 0f, blend * 35f);
            rig.RightArm.localRotation *= Quaternion.Euler(-flail, 0f, -blend * 35f);
            rig.LeftFoot.localPosition += new Vector3(0f, Mathf.Max(0f, Mathf.Sin(flailTime * 9f)) * blend * 0.08f, 0f);
        }
    }
}
