using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Picks random free spots for pickups (host only): a random point on a random <see cref="PickupSpawnSurface"/>
    /// (weighted by area), dropped onto whatever is just below it, rejected if it is inside or touching level geometry
    /// (benches, walls, the lectern), outside the theater, or too close to another pickup.
    /// </summary>
    public sealed class PickupSpawner : MonoBehaviour
    {
        [SerializeField] private MapLoader maps;
        [Tooltip("Geometry a pickup must not overlap, and that it can rest on.")]
        [SerializeField] private LayerMask blockingMask;
        [Tooltip("Free space needed around a pickup (sphere radius).")]
        [SerializeField] private float clearance = 0.3f;
        [Tooltip("How far below a surface point the spawner looks for something to rest on.")]
        [SerializeField] private float dropDistance = 0.8f;
        [SerializeField] private int maxAttempts = 40;

        private PickupSpawnSurface[] fixedSurfaces;
        private TheaterBounds fixedBounds;

        /// <summary>Uses the places of whichever map is loaded.</summary>
        public void Configure(MapLoader mapLoader, LayerMask mask)
        {
            maps = mapLoader;
            blockingMask = mask;
        }

        /// <summary>Uses fixed surfaces and bounds (no map loader), for tests.</summary>
        public void Configure(PickupSpawnSurface[] spawnSurfaces, TheaterBounds theaterBounds, LayerMask mask)
        {
            fixedSurfaces = spawnSurfaces;
            fixedBounds = theaterBounds;
            blockingMask = mask;
        }

        private PickupSpawnSurface[] surfaces => fixedSurfaces ?? maps.Current.PickupSurfaces;
        private TheaterBounds bounds => fixedBounds != null ? fixedBounds : maps.Current.Bounds;

        public bool TryPickSpot(System.Random random, IReadOnlyList<Vector3> avoid, float spacing, out Vector3 spot)
        {
            spot = default;
            float totalArea = TotalArea();
            if (totalArea <= 0f)
                return false;

            for (int attempt = 0; attempt < maxAttempts; attempt++)
            {
                PickupSpawnSurface surface = PickSurface(random, totalArea);
                if (TryPlace(surface.RandomPoint(random), out Vector3 candidate) && FarFromAll(candidate, avoid, spacing))
                {
                    spot = candidate;
                    return true;
                }
            }
            return false;
        }

        private bool TryPlace(Vector3 surfacePoint, out Vector3 spot)
        {
            // Rest on whatever is just below the surface point (floor, a table top...).
            Vector3 start = surfacePoint + Vector3.up * 0.3f;
            spot = Physics.Raycast(start, Vector3.down, out RaycastHit ground, dropDistance + 0.3f, blockingMask, QueryTriggerInteraction.Ignore)
                ? ground.point
                : surfacePoint;

            if (bounds != null && !bounds.Contains(spot))
                return false;

            Vector3 centre = spot + Vector3.up * (clearance + 0.05f);
            return !Physics.CheckSphere(centre, clearance, blockingMask, QueryTriggerInteraction.Ignore);
        }

        private static bool FarFromAll(Vector3 candidate, IReadOnlyList<Vector3> avoid, float spacing)
        {
            if (avoid == null)
                return true;
            foreach (Vector3 other in avoid)
            {
                if ((other - candidate).sqrMagnitude < spacing * spacing)
                    return false;
            }
            return true;
        }

        private float TotalArea()
        {
            float total = 0f;
            if (surfaces == null)
                return total;
            foreach (PickupSpawnSurface surface in surfaces)
            {
                if (surface != null)
                    total += surface.Area;
            }
            return total;
        }

        private PickupSpawnSurface PickSurface(System.Random random, float totalArea)
        {
            float pick = (float)random.NextDouble() * totalArea;
            PickupSpawnSurface last = null;
            foreach (PickupSpawnSurface surface in surfaces)
            {
                if (surface == null)
                    continue;
                last = surface;
                pick -= surface.Area;
                if (pick <= 0f)
                    return surface;
            }
            return last;
        }
    }
}
