using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Experimental.Rendering;
using UnityEngine.Rendering;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Owns the two canvas render textures: the artwork layer (the real drawing) and the overlay layer
    /// (sabotage effects, Phase 4). Effects never write to the artwork, so they cannot destroy it.
    /// Brush stamps are GPU-instanced quads drawn straight into the artwork texture.
    /// </summary>
    public sealed class CanvasSurface : MonoBehaviour
    {
        private const int MaxInstancesPerDraw = 1023;

        private static readonly int StampColorId = Shader.PropertyToID("_StampColor");
        private static readonly int EdgeSoftnessId = Shader.PropertyToID("_EdgeSoftness");
        private static readonly int MaskId = Shader.PropertyToID("_MaskTex");
        private static readonly int FillColorId = Shader.PropertyToID("_FillColor");

        [SerializeField] private DrawingConfig config;
        [Tooltip("Material using the Scrubble/BrushStamp shader.")]
        [SerializeField] private Material stampMaterial;
        [Tooltip("Material using the Scrubble/MaskFill shader (the paint bucket).")]
        [SerializeField] private Material fillMaterial;

        private readonly Matrix4x4[] matrices = new Matrix4x4[MaxInstancesPerDraw];
        private RenderTexture artwork;
        private RenderTexture overlay;
        private Mesh quad;
        private CommandBuffer commands;
        private MaterialPropertyBlock properties;
        private Matrix4x4 projection;
        private Texture2D readback;
        private Texture2D maskTexture;
        private byte[] maskBytes;

        public RenderTexture Artwork
        {
            get
            {
                EnsureCreated();
                return artwork;
            }
        }

        public RenderTexture Overlay
        {
            get
            {
                EnsureCreated();
                return overlay;
            }
        }

        public Vector2Int Size => config.CanvasSize;

        private void Awake()
        {
            EnsureCreated();
        }

        private void OnDestroy()
        {
            if (artwork != null)
                artwork.Release();
            if (overlay != null)
                overlay.Release();
            commands?.Release();
            Destroy(artwork);
            Destroy(overlay);
            Destroy(quad);
            Destroy(readback);
            Destroy(maskTexture);
        }

        public void ClearArtwork() => ClearTexture(Artwork, config.BackgroundColor);

        public void ClearOverlay() => ClearTexture(Overlay, Color.clear);

        /// <summary>Stamps round brush dabs onto the artwork layer at the given canvas-pixel positions.</summary>
        public void DrawStamps(IReadOnlyList<Vector2> positionsPixels, float diameterPixels, Color color)
        {
            if (positionsPixels.Count == 0 || diameterPixels <= 0f)
                return;

            EnsureCreated();
            properties.SetVector(StampColorId, ToShaderColor(color));
            properties.SetFloat(EdgeSoftnessId, Mathf.Clamp01(config.EdgeSoftnessPixels * 2f / diameterPixels));
            var scale = new Vector3(diameterPixels, diameterPixels, 1f);

            int index = 0;
            while (index < positionsPixels.Count)
            {
                int count = Mathf.Min(MaxInstancesPerDraw, positionsPixels.Count - index);
                for (int i = 0; i < count; i++)
                {
                    Vector2 position = positionsPixels[index + i];
                    matrices[i] = Matrix4x4.TRS(new Vector3(position.x, position.y, 0f), Quaternion.identity, scale);
                }

                commands.Clear();
                commands.SetRenderTarget(artwork);
                commands.SetViewProjectionMatrices(Matrix4x4.identity, projection);
                commands.DrawMeshInstanced(quad, 0, stampMaterial, 0, matrices, count, properties);
                Graphics.ExecuteCommandBuffer(commands);
                index += count;
            }
        }

        /// <summary>
        /// The paint bucket: reads the artwork back, finds the region around <paramref name="seedPixels"/> (see <see cref="FloodFiller"/>)
        /// and pours <paramref name="color"/> into it through a mask. One readback per fill, so fills are a click, not a stroke.
        /// </summary>
        public void FloodFill(Vector2 seedPixels, Color color, int tolerance, int growPixels)
        {
            EnsureCreated();
            int width = artwork.width;
            int height = artwork.height;
            if (readback == null)
            {
                readback = new Texture2D(width, height, TextureFormat.RGBA32, false, true) { name = "Canvas Readback" };
                maskTexture = new Texture2D(width, height, TextureFormat.R8, false, true) { name = "Fill Mask", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
                maskBytes = new byte[width * height];
            }

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = artwork;
            readback.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            RenderTexture.active = previous;

            System.Array.Clear(maskBytes, 0, maskBytes.Length);
            int seedX = Mathf.Clamp(Mathf.FloorToInt(seedPixels.x), 0, width - 1);
            int seedY = Mathf.Clamp(Mathf.FloorToInt(seedPixels.y), 0, height - 1);
            int filled = FloodFiller.ComputeMask(readback.GetPixels32(), width, height, seedX, seedY, tolerance, growPixels, maskBytes);
            if (filled == 0)
                return;

            // The mask is 0/1 per pixel; the texture is sampled as 0..1, so scale marked pixels to full.
            for (int i = 0; i < maskBytes.Length; i++)
                maskBytes[i] = maskBytes[i] != 0 ? (byte)255 : (byte)0;
            maskTexture.SetPixelData(maskBytes, 0);
            maskTexture.Apply(false);

            properties.Clear();
            properties.SetTexture(MaskId, maskTexture);
            properties.SetVector(FillColorId, ToShaderColor(color));
            commands.Clear();
            commands.SetRenderTarget(artwork);
            commands.SetViewProjectionMatrices(Matrix4x4.identity, projection);
            commands.DrawMesh(quad, Matrix4x4.TRS(new Vector3(width * 0.5f, height * 0.5f, 0f), Quaternion.identity, new Vector3(width, height, 1f)), fillMaterial, 0, 0, properties);
            Graphics.ExecuteCommandBuffer(commands);
            properties.Clear();
        }

        private void EnsureCreated()
        {
            if (artwork != null)
                return;

            Vector2Int size = config.CanvasSize;
            artwork = CreateTexture("Canvas Artwork", size);
            overlay = CreateTexture("Canvas Overlay", size);
            quad = CreateQuad();
            commands = new CommandBuffer { name = "Scrubble Canvas" };
            properties = new MaterialPropertyBlock();
            // renderIntoTexture must be false: when a command buffer targets a render texture, Unity already
            // applies the platform's Y flip to SetViewProjectionMatrices. Passing true flipped it twice,
            // painting strokes mirrored vertically on DirectX/Vulkan.
            projection = GL.GetGPUProjectionMatrix(Matrix4x4.Ortho(0f, size.x, 0f, size.y, -1f, 1f), false);

            ClearTexture(artwork, config.BackgroundColor);
            ClearTexture(overlay, Color.clear);
        }

        private void ClearTexture(RenderTexture target, Color color)
        {
            commands.Clear();
            commands.SetRenderTarget(target);
            commands.ClearRenderTarget(false, true, (Color)ToShaderColor(color));
            Graphics.ExecuteCommandBuffer(commands);
        }

        private static RenderTexture CreateTexture(string textureName, Vector2Int size)
        {
            var descriptor = new RenderTextureDescriptor(size.x, size.y, GraphicsFormat.R8G8B8A8_SRGB, GraphicsFormat.None)
            {
                msaaSamples = 1,
                useMipMap = false,
                autoGenerateMips = false
            };

            var texture = new RenderTexture(descriptor)
            {
                name = textureName,
                filterMode = FilterMode.Bilinear,
                wrapMode = TextureWrapMode.Clamp
            };
            texture.Create();
            return texture;
        }

        private static Mesh CreateQuad()
        {
            var mesh = new Mesh { name = "Brush Stamp Quad" };
            mesh.SetVertices(new[]
            {
                new Vector3(-0.5f, -0.5f, 0f), new Vector3(0.5f, -0.5f, 0f),
                new Vector3(-0.5f, 0.5f, 0f), new Vector3(0.5f, 0.5f, 0f)
            });
            mesh.SetUVs(0, new[] { new Vector2(0f, 0f), new Vector2(1f, 0f), new Vector2(0f, 1f), new Vector2(1f, 1f) });
            mesh.SetTriangles(new[] { 0, 2, 1, 2, 3, 1 }, 0);
            mesh.UploadMeshData(true);
            return mesh;
        }

        // Shader inputs and clear colors are not color-space converted, so linearize explicitly.
        private static Vector4 ToShaderColor(Color color) =>
            QualitySettings.activeColorSpace == ColorSpace.Linear ? color.linear : color;
    }
}
