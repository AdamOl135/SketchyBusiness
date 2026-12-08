using System.Collections.Generic;
using Scrubble.Gameplay;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>Pure movement checks used by the host's guard (unit-testable).</summary>
    public static class MovementCheck
    {
        /// <summary>
        /// True if moving from <paramref name="from"/> to <paramref name="to"/> in <paramref name="seconds"/>
        /// is faster than allowed horizontally. Vertical motion (jumps, falls) is not judged.
        /// </summary>
        public static bool IsTooFast(Vector3 from, Vector3 to, float seconds, float maxSpeed)
        {
            if (seconds <= 0f)
                return false;
            var horizontal = new Vector2(to.x - from.x, to.z - from.z);
            return horizontal.magnitude / seconds > maxSpeed;
        }
    }

    /// <summary>
    /// Host-side sanity check for owner-moved avatars: anyone outside the theater or moving impossibly fast
    /// is sent back to the spawn area. Legit teleports (into the spawn area or onto the podium) are exempt from
    /// the speed check. Movement doesn't affect scoring, so this only needs to stop obvious abuse.
    /// </summary>
    public sealed class AvatarBoundsGuard : NetworkBehaviour
    {
        [SerializeField] private AvatarConfig config;
        [SerializeField] private MapLoader maps;
        [Tooltip("Told when a player drops into the sea (for the 'knock a player overboard' mission). Optional.")]
        [SerializeField] private MissionController missions;

        private readonly Dictionary<PlayerAvatar, Vector3> lastPositions = new();
        private readonly List<PlayerAvatar> stale = new();
        private float nextCheckTime;
        private float lastCheckTime = -1f;

        private void OnEnable()
        {
            if (maps != null)
                maps.Changed += HandleMapChanged;
        }

        private void OnDisable()
        {
            if (maps != null)
                maps.Changed -= HandleMapChanged;
        }

        private void HandleMapChanged(MapRoot _)
        {
            lastPositions.Clear();
            if (!IsSpawned || !IsServer || NetworkManager == null)
                return;

            double graceUntil = NetworkManager.ServerTime.Time + 2d;
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
                avatar.SpeedGraceUntil = System.Math.Max(avatar.SpeedGraceUntil, graceUntil);
        }

        private void Update()
        {
            if (!IsSpawned || !IsServer || Time.unscaledTime < nextCheckTime)
                return;

            float now = Time.unscaledTime;
            float elapsed = lastCheckTime > 0f ? Mathf.Max(0.1f, now - lastCheckTime) : config.CheckIntervalSeconds;
            lastCheckTime = now;
            nextCheckTime = now + config.CheckIntervalSeconds;
            float maxSpeed = config.MaxLegitSpeed;

            if (missions != null)
                missions.OverboardPossible = maps.Current.HasWater;

            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
                Check(avatar, maxSpeed, elapsed);

            ForgetDespawned();
        }

        private void Check(PlayerAvatar avatar, float maxSpeed, float elapsed)
        {
            Vector3 position = avatar.transform.position;
            bool hadPrevious = lastPositions.TryGetValue(avatar, out Vector3 previous);
            lastPositions[avatar] = position;

            MapRoot map = maps.Current;
            SpawnArea spawnArea = map.SpawnArea;
            bool outside = !map.Bounds.Contains(position);
            bool legitTeleport = spawnArea.Contains(position) || map.Podium.Contains(position) || InExtraZone(map.StagePlaces, position);
            bool graced = NetworkManager.ServerTime.Time < avatar.SpeedGraceUntil;
            bool tooFast = hadPrevious && !legitTeleport && !graced &&
                           MovementCheck.IsTooFast(previous, position, elapsed, maxSpeed);
            if (!outside && !tooFast)
                return;

            if (outside && missions != null && map.HasWater && avatar.PlayerId.IsValid)
                missions.ReportOverboard(avatar.PlayerId);

            Debug.LogWarning($"[AvatarGuard] Returning client {avatar.OwnerClientId} to spawn ({(outside ? "out of bounds" : "too fast")}).");
            Vector3 target = spawnArea.RandomPoint();
            avatar.ServerTeleport(target, spawnArea.FacingYaw);
            avatar.SpeedGraceUntil = NetworkManager.ServerTime.Time + 1.5d;
            lastPositions[avatar] = target;
        }

        private static bool InExtraZone(TeleportZone[] zones, Vector3 position)
        {
            if (zones == null)
                return false;
            foreach (TeleportZone zone in zones)
            {
                if (zone != null && zone.Contains(position))
                    return true;
            }
            return false;
        }

        private void ForgetDespawned()
        {
            if (lastPositions.Count <= PlayerAvatar.Active.Count)
                return;

            stale.Clear();
            foreach (PlayerAvatar avatar in lastPositions.Keys)
            {
                if (avatar == null || !avatar.IsSpawned)
                    stale.Add(avatar);
            }
            foreach (PlayerAvatar avatar in stale)
                lastPositions.Remove(avatar);
        }
    }
}
