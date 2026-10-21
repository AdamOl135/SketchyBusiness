using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Shows the canvas layers in the UI and maps screen positions to normalized canvas coordinates.
    /// </summary>
    public sealed class CanvasView : CanvasPointer
    {
        [SerializeField] private CanvasSurface surface;
        [SerializeField] private RawImage artworkImage;
        [SerializeField] private RawImage overlayImage;

        private Canvas rootCanvas;

        private void Start()
        {
            artworkImage.texture = surface.Artwork;
            overlayImage.texture = surface.Overlay;
            rootCanvas = artworkImage.canvas != null ? artworkImage.canvas.rootCanvas : null;
        }

        /// <summary>
        /// Converts a screen position to canvas space (0..1, origin bottom-left).
        /// Returns false when the point is outside the canvas, unless <paramref name="clampToCanvas"/> is set.
        /// </summary>
        public override bool TryGetNormalizedPoint(Vector2 screenPosition, bool clampToCanvas, out Vector2 normalized)
        {
            normalized = default;
            RectTransform rectTransform = artworkImage.rectTransform;
            Camera eventCamera = rootCanvas == null || rootCanvas.renderMode == RenderMode.ScreenSpaceOverlay ? null : rootCanvas.worldCamera;

            if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(rectTransform, screenPosition, eventCamera, out Vector2 local))
                return false;

            Rect rect = rectTransform.rect;
            normalized = new Vector2((local.x - rect.x) / rect.width, (local.y - rect.y) / rect.height);
            bool inside = normalized.x >= 0f && normalized.x <= 1f && normalized.y >= 0f && normalized.y <= 1f;

            if (clampToCanvas)
            {
                normalized = new Vector2(Mathf.Clamp01(normalized.x), Mathf.Clamp01(normalized.y));
                return true;
            }

            return inside;
        }
    }
}
