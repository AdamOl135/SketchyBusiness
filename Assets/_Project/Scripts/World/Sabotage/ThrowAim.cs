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
    /// (left click / RT) throws a tomato and ThrowShake (Q / LB) a shake bomb at whatever is under it. Hold Aim
    /// (right mouse / LT) for a tighter view: over the shoulder in third person, zoomed in first person. No
    /// lock-on: the arc goes to the point aimed at when the button is pressed. Nothing throws while the cursor is
    /// free (clicking the UI).
    /// </summary>
    public sealed class ThrowAim : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private Camera viewCamera;
        [SerializeField] private ProjectileVisuals visuals;
        [Tooltip("What the crosshair can land on: level geometry and avatars.")]
        [SerializeField] private LayerMask aimMask;

        [Header("Input")]
        [SerializeField] private InputActionReference aimAction;
        [SerializeField] private InputActionReference throwAction;
        [SerializeField] private InputActionReference throwShakeAction;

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
            throwShakeAction.action.Enable();
        }

        private void OnDisable()
        {
            StopAiming();
        }

        private void Update()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            CanAim = local != null && sabotage.IsSpawned && sabotage.Enabled && IsLocalSaboteur() && cameraController.IsFollowing;

            bool active = CanAim && CursorPolicy.Locked && !TextInputFocus.IsTyping;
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
                Throw(local, SabotageKind.Tomato);
            else if (throwShakeAction.action.WasPressedThisFrame())
                Throw(local, SabotageKind.ShakeBomb);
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
            if (sabotage.ServerTime < ammo.CooldownEndsAt)
                return SabotageDenial.Cooldown;
            bool hasAmmo = kind == SabotageKind.ShakeBomb ? ammo.ShakeBombs > 0 : ammo.TotalTomatoes > 0;
            return hasAmmo ? SabotageDenial.Disabled : SabotageDenial.NoAmmo;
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
