using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// An area where pickups may appear: a rectangle on this transform's XZ plane. Put one on any object (on, above or
    /// under it) and the <see cref="PickupSpawner"/> includes it; bigger areas are picked proportionally more often.
    /// </summary>
    public sealed class PickupSpawnSurface : MonoBehaviour
    {
        [Tooltip("Width (X) and depth (Z) in metres, centred on this transform.")]
        [SerializeField] private Vector2 size = new(4f, 4f);

        public float Area => size.x * size.y;

        public Vector3 RandomPoint(System.Random random)
        {
            float x = ((float)random.NextDouble() - 0.5f) * size.x;
            float z = ((float)random.NextDouble() - 0.5f) * size.y;
            return transform.TransformPoint(new Vector3(x, 0f, z));
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.95f, 0.3f, 0.25f, 0.35f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(Vector3.zero, new Vector3(size.x, 0.02f, size.y));
        }
    }
}
