using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// A spot avatars are legitimately teleported to (e.g. the stage podium places at game over). The host's
    /// guard does not treat arriving here as speeding. Its forward is the facing used on arrival.
    /// </summary>
    public sealed class TeleportZone : MonoBehaviour
    {
        [SerializeField] private float radius = 1f;

        public Vector3 Position => transform.position;
        public float FacingYaw => transform.eulerAngles.y;

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 offset = worldPoint - transform.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.5f);
            Gizmos.DrawWireSphere(transform.position, radius);
        }
    }
}
