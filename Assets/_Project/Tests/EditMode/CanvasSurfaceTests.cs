using NUnit.Framework;
using Scrubble.Drawing;
using UnityEditor;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>
    /// GPU round trip: stamps into the real artwork texture and reads it back, so a vertical flip
    /// (canvas point at the bottom painted at the top) fails on whatever graphics API the editor uses.
    /// </summary>
    public class CanvasSurfaceTests
    {
        private GameObject host;
        private DrawingConfig config;
        private Material material;

        [SetUp]
        public void SetUp()
        {
            config = ScriptableObject.CreateInstance<DrawingConfig>();
            material = new Material(Shader.Find("Scrubble/BrushStamp")) { enableInstancing = true };

            host = new GameObject("CanvasSurfaceTest");
            var surface = host.AddComponent<CanvasSurface>();
            var serialized = new SerializedObject(surface);
            serialized.FindProperty("config").objectReferenceValue = config;
            serialized.FindProperty("stampMaterial").objectReferenceValue = material;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        [TearDown]
        public void TearDown()
        {
            Object.DestroyImmediate(host);
            Object.DestroyImmediate(material);
            Object.DestroyImmediate(config);
        }

        [Test]
        public void StampNearBottom_IsPaintedNearBottom()
        {
            var surface = host.GetComponent<CanvasSurface>();
            Vector2Int size = surface.Size;
            var bottom = new Vector2(size.x * 0.5f, size.y * 0.1f);

            surface.DrawStamps(new[] { bottom }, 40f, Color.black);

            Color atStamp = ReadPixel(surface.Artwork, bottom);
            Color mirrored = ReadPixel(surface.Artwork, new Vector2(bottom.x, size.y - bottom.y));
            Assert.That(atStamp.grayscale, Is.LessThan(0.2f), "Stamp missing at its canvas position.");
            Assert.That(mirrored.grayscale, Is.GreaterThan(0.8f), "Stamp appeared vertically mirrored.");
        }

        private static Color ReadPixel(RenderTexture texture, Vector2 pixel)
        {
            RenderTexture previous = RenderTexture.active;
            var readback = new Texture2D(1, 1, TextureFormat.RGBA32, false);
            try
            {
                // ReadPixels uses a bottom-left origin on every graphics API.
                RenderTexture.active = texture;
                readback.ReadPixels(new Rect(Mathf.Floor(pixel.x), Mathf.Floor(pixel.y), 1, 1), 0, 0);
                readback.Apply();
                return readback.GetPixel(0, 0);
            }
            finally
            {
                RenderTexture.active = previous;
                Object.DestroyImmediate(readback);
            }
        }
    }
}
