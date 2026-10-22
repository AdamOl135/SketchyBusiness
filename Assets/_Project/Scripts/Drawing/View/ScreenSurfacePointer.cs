using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Maps the mouse onto a canvas shown on a 3D quad (the theater screen): a ray from the camera is
    /// intersected with the quad's plane and converted to quad-local coordinates. Uses the plane rather than
    /// a collider, so strokes can be clamped to the edge when the pointer leaves the screen.
    /// </summary>
    public sealed class ScreenSurfacePointer : CanvasPointer
    {
        [Tooltip("The quad showing the canvas. Unity's quad spans -0.5..0.5 in local X and Y, facing -Z.")]
        [SerializeField] private Transform surface;
        [Tooltip("Camera used to cast pointer rays; Camera.main if empty.")]
        [SerializeField] private Camera rayCamera;

        /// <summary>Points the pointer at another screen quad (when the map changes).</summary>
        public void SetSurface(Transform screen) => surface = screen;

        public override bool TryGetNormalizedPoint(Vector2 screenPosition, bool clampToCanvas, out Vector2 normalized)
        {
            normalized = default;
            Camera activeCamera = rayCamera != null ? rayCamera : Camera.main;
            if (activeCamera == null || surface == null)
                return false;

            Ray ray = activeCamera.ScreenPointToRay(screenPosition);
            if (!TryProject(ray, surface.worldToLocalMatrix, out normalized))
                return false;

            bool inside = normalized.x >= 0f && normalized.x <= 1f && normalized.y >= 0f && normalized.y <= 1f;
            if (clampToCanvas)
            {
                normalized = new Vector2(Mathf.Clamp01(normalized.x), Mathf.Clamp01(normalized.y));
                return true;
            }
            return inside;
        }

        /// <summary>
        /// Intersects a world ray with a quad's plane (local Z = 0) and returns the hit as 0..1 coordinates
        /// (unclamped). Fails if the ray is parallel to the plane, points away from it, or hits it from behind.
        /// </summary>
        public static bool TryProject(Ray worldRay, Matrix4x4 worldToLocal, out Vector2 normalized)
        {
            normalized = default;
            Vector3 origin = worldToLocal.MultiplyPoint3x4(worldRay.origin);
            Vector3 direction = worldToLocal.MultiplyVector(worldRay.direction);

            // Unity quads face -Z: a viewer in front has local z < 0 and looks towards +Z.
            if (origin.z >= 0f || direction.z <= 1e-6f)
                return false;

            float distance = -origin.z / direction.z;
            Vector3 hit = origin + direction * distance;
            normalized = new Vector2(hit.x + 0.5f, hit.y + 0.5f);
            return true;
        }
    }
}
