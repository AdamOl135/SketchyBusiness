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

        private bool applied;

        /// <summary>Points the display at a canvas (a map prefab can't reference the scene's canvas itself).</summary>
        public void Bind(CanvasSurface canvas)
        {
            surface = canvas;
            applied = false;
            TryApply();
        }

        private void Start() => TryApply();

        private void Update()
        {
            if (!applied)
                TryApply();
        }

        /// <summary>The canvas textures exist a little after the scene loads, so keep trying until they do.</summary>
        private void TryApply()
        {
            if (surface == null || surface.Artwork == null || surface.Overlay == null)
                return;

            var properties = new MaterialPropertyBlock();
            properties.SetTexture(ArtworkId, surface.Artwork);
            properties.SetTexture(OverlayId, surface.Overlay);
            GetComponent<Renderer>().SetPropertyBlock(properties);
            applied = true;
        }
    }
}
