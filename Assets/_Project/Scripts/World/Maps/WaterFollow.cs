using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Keeps a big flat water plane centred under the camera (at a fixed height), so the sea has no edge to sail off. The water shader
    /// works in world space, so the waves do not slide when the plane moves.
    /// </summary>
    public sealed class WaterFollow : MonoBehaviour
    {
        private void LateUpdate()
        {
            Camera viewer = Camera.main;
            if (viewer == null)
                return;

            Vector3 position = viewer.transform.position;
            transform.position = new Vector3(position.x, transform.position.y, position.z);
        }
    }
}
