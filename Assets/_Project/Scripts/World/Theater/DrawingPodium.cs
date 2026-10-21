using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Where the drawer stands, and the camera pose used while drawing (framing the screen head-on).
    /// </summary>
    public sealed class DrawingPodium : MonoBehaviour
    {
        [Tooltip("Where the drawer's feet go; its forward faces the screen.")]
        [SerializeField] private Transform standPoint;
        [Tooltip("Camera pose while drawing.")]
        [SerializeField] private Transform cameraPose;
        [Tooltip("Avatars within this radius of the stand point count as 'at the podium' for the host's checks.")]
        [SerializeField] private float radius = 1.5f;

        public Transform StandPoint => standPoint;
        public Transform CameraPose => cameraPose;

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 offset = worldPoint - standPoint.position;
            offset.y = 0f;
            return offset.sqrMagnitude <= radius * radius;
        }
    }
}
