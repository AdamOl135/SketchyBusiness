using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Maps a screen position to normalized canvas coordinates (0..1, origin bottom-left).
    /// Implemented by the 2D UI view (<see cref="CanvasView"/>) and the 3D theater screen
    /// (<see cref="ScreenSurfacePointer"/>), so drawing input does not care where the canvas is shown.
    /// </summary>
    public abstract class CanvasPointer : MonoBehaviour
    {
        /// <summary>
        /// Returns false when the point is off the canvas, unless <paramref name="clampToCanvas"/> is set
        /// (used while a stroke is in progress, so dragging off the edge keeps drawing along it).
        /// </summary>
        public abstract bool TryGetNormalizedPoint(Vector2 screenPosition, bool clampToCanvas, out Vector2 normalized);
    }
}
