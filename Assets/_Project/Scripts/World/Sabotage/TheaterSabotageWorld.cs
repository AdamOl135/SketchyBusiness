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

        public override bool TryPickPickupSpot(System.Random random, IReadOnlyList<Vector3> avoid, float spacing, out Vector3 spot)
        {
            spot = default;
            return pickupSpawner != null && pickupSpawner.TryPickSpot(random, avoid, spacing, out spot);
        }
    }
}
