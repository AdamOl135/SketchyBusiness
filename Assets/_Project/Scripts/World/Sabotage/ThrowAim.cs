using System;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.World
{
    /// <summary>
    /// The local saboteur's aiming and throwing. The crosshair is always shown while the game has the mouse; Throw
    /// (left click / RT) uses the selected item: a tomato, poop or shake bomb is thrown at whatever is under the
    /// crosshair, the bat is swung. Hold Aim (right mouse / LT) for a tighter view: over the shoulder in third person,
    /// zoomed in first person. No lock-on: the arc goes to the point aimed at when the button is pressed. Drop (G)
    /// puts the bat down. Nothing happens while the cursor is free (clicking the UI) or while knocked down.
    /// </summary>
    public sealed class ThrowAim : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private ProjectileVisuals visuals;
        [SerializeField] private ItemSelection items;
        [Tooltip("What the crosshair can land on: level geometry and avatars.")]
        [SerializeField] private LayerMask aimMask;

        [Header("Input")]
        [SerializeField] private InputActionReference aimAction;
        [SerializeField] private InputActionReference throwAction;
        [SerializeField] private InputActionReference dropAction;

        private readonly RaycastHit[] hits = new RaycastHit[16];

        /// <summary>The local player is a saboteur right now (may throw).</summary>
        public bool CanAim { get; private set; }

        /// <summary>Holding aim (right mouse / LT): the view is tightened.</summary>
        public bool IsAiming { get; private set; }

        /// <summary>The crosshair is shown: a saboteur who is free-looking with the game having the mouse.</summary>
        public bool ShowCrosshair => CanAim && CursorPolicy.Locked;

        /// <summary>A throw button was pressed but this machine already knew it wouldn't be allowed (for HUD feedback).</summary>
        public event Action<SabotageDenial, SabotageKind> Blocked;

        private void OnEnable()
        {
            aimAction.action.Enable();
            throwAction.action.Enable();
            dropAction.action.Enable();
        }

        private void OnDisable()
        {
            StopAiming();
        }

        private void Update()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            CanAim = local != null && sabotage.IsSpawned && sabotage.Enabled && IsLocalSaboteur() && cameraController.IsFollowing;

            // Anyone holding something can put it away.
            if (local != null && CursorPolicy.Locked && !TextInputFocus.GameplayPaused && dropAction.action.WasPressedThisFrame())
                sabotage.RequestDrop();

            bool active = CanAim && CursorPolicy.Locked && !TextInputFocus.GameplayPaused && !local.Motor.IsTumbling && !local.Motor.IsCarried && !local.Motor.IsLaunched;
            if (!active)
            {
                StopAiming();
                return;
            }

            if (aimAction.action.IsPressed())
            {
                IsAiming = true;
                cameraController.Aiming = true;
                local.Motor.AimFacing = true;
            }
            else
            {
                StopAiming();
            }

            if (throwAction.action.WasPressedThisFrame())
            {
                if (sabotage.LocalAmmo.Carrying)
                    sabotage.RequestThrowCarried(viewCamera.transform.forward); // Holding a player: the click throws them.
                else if (items.Selected == SabotageItem.Bat)
                    Swing(local);
                else if (items.Selected == SabotageItem.Needle)
                    Inject(local);
                else if (items.Selected == SabotageItem.Chainsaw)
                    Chop(local);
                else if (items.Selected == SabotageItem.Serum)
                    DrinkSerum();
                else
                    Throw(local, ItemSelection.KindOf(items.Selected));
            }
        }

        private void Swing(PlayerAvatar local)
        {
            Vector3 forward = viewCamera.transform.forward;
            if (!sabotage.RequestSwing(forward))
            {
                Blocked?.Invoke(LocalReason(SabotageKind.Bat), SabotageKind.Bat);
                return;
            }

            local.Animator.PlaySwing(); // Our own swing shows at once; the host's result adds the hit.
        }

        private void Inject(PlayerAvatar local)
        {
            if (!sabotage.RequestInject(viewCamera.transform.forward))
            {
                Blocked?.Invoke(LocalReason(SabotageKind.Needle), SabotageKind.Needle);
                return;
            }

            local.Animator.PlaySwing(); // A quick jab; the host's result adds the hit.
        }

        private void Chop(PlayerAvatar local)
        {
            if (!sabotage.RequestChop(viewCamera.transform.forward))
            {
                Blocked?.Invoke(LocalReason(SabotageKind.Chainsaw), SabotageKind.Chainsaw);
                return;
            }

            local.Animator.PlaySwing(); // The chop shows at once; the host's result adds the hit.
        }

        private void DrinkSerum()
        {
            if (!sabotage.RequestUseSerum())
                Blocked?.Invoke(LocalReason(SabotageKind.Serum), SabotageKind.Serum);
        }

        private void Throw(PlayerAvatar local, SabotageKind kind)
        {
            Vector3 origin = local.HandPosition;
            Vector3 aimPoint = FindAimPoint(local);
            if (!sabotage.RequestThrow(kind, origin, aimPoint, out ushort requestId))
            {
                Blocked?.Invoke(LocalReason(kind), kind);
                return;
            }

            // Show our own throw straight away; the host's launch message adopts this projectile.
            SabotageConfig config = sabotage.Config;
            Vector3 velocity = ThrowArc.Solve(origin, aimPoint, config.Gravity, config.ThrowSpeed, config.MinFlightSeconds,
                config.MaxFlightSeconds, out float flightSeconds);
            visuals.SpawnPredicted(requestId, kind, origin, velocity, flightSeconds);
            local.Animator.PlayThrow();
        }

        /// <summary>The first thing under the crosshair that isn't our own avatar, or a point far along the view.</summary>
        private Vector3 FindAimPoint(PlayerAvatar local)
        {
            Ray ray = viewCamera.ViewportPointToRay(new Vector3(0.5f, 0.5f, 0f));
            float range = sabotage.Config.MaxRange;
            int count = Physics.RaycastNonAlloc(ray, hits, range, aimMask, QueryTriggerInteraction.Ignore);

            float nearest = float.MaxValue;
            Vector3 point = ray.GetPoint(range);
            for (int i = 0; i < count; i++)
            {
                RaycastHit hit = hits[i];
                if (hit.distance >= nearest || hit.collider.GetComponentInParent<PlayerAvatar>() == local)
                    continue;
                nearest = hit.distance;
                point = hit.point;
            }
            return point;
        }

        private SabotageDenial LocalReason(SabotageKind kind)
        {
            SabotageAmmo ammo = sabotage.LocalAmmo;
            if (kind == SabotageKind.Bat)
            {
                if (!ammo.HasBat)
                    return SabotageDenial.NoBat;
                return sabotage.ServerTime < ammo.BatCooldownEndsAt ? SabotageDenial.Cooldown : SabotageDenial.Disabled;
            }

            if (kind == SabotageKind.Serum)
                return ammo.SerumActive ? SabotageDenial.HandsFull : SabotageDenial.NoAmmo;
            if (sabotage.ServerTime < ammo.CooldownEndsAt)
                return SabotageDenial.Cooldown;
            return sabotage.HasAmmoFor(kind) ? SabotageDenial.Disabled : SabotageDenial.NoAmmo;
        }

        private bool IsLocalSaboteur() => roster.TryGet(sabotage.LocalPlayerId, out RosterEntry entry) && entry.Saboteur;

        private void StopAiming()
        {
            if (!IsAiming)
                return;

            IsAiming = false;
            cameraController.Aiming = false;
            if (PlayerAvatar.Local != null)
                PlayerAvatar.Local.Motor.AimFacing = false;
        }
    }
}
