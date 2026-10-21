using UnityEngine;

namespace Scrubble.World
{
    /// <summary>The playable volume. The host sends avatars that leave it back to the spawn area.</summary>
    public sealed class TheaterBounds : MonoBehaviour
    {
        [Tooltip("Width, height and depth in metres; the volume's floor sits on this transform.")]
        [SerializeField] private Vector3 size = new(22f, 12f, 26f);

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.z * 0.5f &&
                   local.y >= -1f && local.y <= size.y;
        }

        private void OnDrawGizmosSelected()
        {
            Gizmos.color = Color.yellow;
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawWireCube(new Vector3(0f, size.y * 0.5f, 0f), size);
        }
    }
}
