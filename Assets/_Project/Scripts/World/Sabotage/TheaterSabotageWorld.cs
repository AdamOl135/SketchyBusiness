using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The theater's side of sabotage for the host: avatar positions, the flight hit test (avatars and level
    /// geometry, never the thrower's own avatar) and pickup spots.
    /// </summary>
    public sealed class TheaterSabotageWorld : SabotageWorldBehaviour
    {
        [Tooltip("What a projectile can hit: level geometry and avatars.")]
        [SerializeField] private LayerMask hitMask;
        [Tooltip("The floor and other level geometry (no avatars): what clouds and a dropped bat rest on.")]
        [SerializeField] private LayerMask groundMask;
        [SerializeField] private PickupSpawner pickupSpawner;

        private readonly RaycastHit[] hits = new RaycastHit[16];

        public override bool TryGetPlayerPosition(PlayerId player, out Vector3 position)
        {
            PlayerAvatar avatar = PlayerAvatar.Find(player);
            position = avatar != null ? avatar.transform.position : default;
            return avatar != null;
        }

        public override bool Cast(Vector3 from, Vector3 to, float radius, PlayerId ignore, out SabotageCastHit hit)
        {
            hit = default;
            Vector3 delta = to - from;
            float distance = delta.magnitude;
            if (distance < 1e-4f)
                return false;

            int count = Physics.SphereCastNonAlloc(from, radius, delta / distance, hits, distance, hitMask, QueryTriggerInteraction.Ignore);
            float nearest = float.MaxValue;
            bool found = false;
            for (int i = 0; i < count; i++)
            {
                RaycastHit candidate = hits[i];
                PlayerAvatar avatar = candidate.collider.GetComponentInParent<PlayerAvatar>();
                if (avatar != null && avatar.PlayerId == ignore)
                    continue;
                if (candidate.distance >= nearest)
                    continue;

                nearest = candidate.distance;
                found = true;
                // A sweep that starts inside a collider reports distance 0 and no point: use the segment start.
                bool startedInside = candidate.distance <= 0f && candidate.point == Vector3.zero;
                hit = new SabotageCastHit
                {
                    Point = startedInside ? from : candidate.point,
                    Normal = startedInside ? -delta / distance : candidate.normal,
                    Player = avatar != null ? avatar.PlayerId : default
                };
            }
            return found;
        }

        public override void GrantSpeedGrace(PlayerId player, float seconds)
        {
            PlayerAvatar avatar = PlayerAvatar.Find(player);
            if (avatar != null && Unity.Netcode.NetworkManager.Singleton != null)
                avatar.SpeedGraceUntil = Unity.Netcode.NetworkManager.Singleton.ServerTime.Time + seconds;
        }

        public override Vector3 GroundAt(Vector3 point)
        {
            // Straight down onto level geometry; with nothing below, the point itself on the floor plane.
            Vector3 start = point + Vector3.up * 0.5f;
            return Physics.Raycast(start, Vector3.down, out RaycastHit hit, 8f, groundMask, QueryTriggerInteraction.Ignore)
                ? hit.point
                : new Vector3(point.x, 0f, point.z);
        }

        public override bool TryPickPickupSpot(System.Random random, IReadOnlyList<Vector3> avoid, float spacing, out Vector3 spot)
        {
            spot = default;
            return pickupSpawner != null && pickupSpawner.TryPickSpot(random, avoid, spacing, out spot);
        }
    }
}
