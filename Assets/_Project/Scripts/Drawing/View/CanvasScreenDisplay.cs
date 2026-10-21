using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Shows the canvas on a 3D renderer (the theater screen): artwork layer with the overlay layer on top,
    /// using the Scrubble/CanvasScreen shader.
    /// </summary>
    [RequireComponent(typeof(Renderer))]
    public sealed class CanvasScreenDisplay : MonoBehaviour
    {
        private static readonly int ArtworkId = Shader.PropertyToID("_ArtworkTex");
        private static readonly int OverlayId = Shader.PropertyToID("_OverlayTex");

        [SerializeField] private CanvasSurface surface;

        private void Start()
        {
            var properties = new MaterialPropertyBlock();
            properties.SetTexture(ArtworkId, surface.Artwork);
            properties.SetTexture(OverlayId, surface.Overlay);
            GetComponent<Renderer>().SetPropertyBlock(properties);
        }
    }
}
