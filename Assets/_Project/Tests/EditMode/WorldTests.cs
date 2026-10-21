using NUnit.Framework;
using Scrubble.Drawing;
using Scrubble.World;
using UnityEngine;

namespace Scrubble.Tests
{
    public class ScreenProjectionTests
    {
        // A 9.6 x 7.2 screen at (0, 5, 14) facing -Z, like the theater's.
        private static readonly Matrix4x4 WorldToLocal =
            Matrix4x4.TRS(new Vector3(0f, 5f, 14f), Quaternion.identity, new Vector3(9.6f, 7.2f, 1f)).inverse;

        [Test]
        public void RayThroughCentre_HitsMiddle()
        {
            var ray = new Ray(new Vector3(0f, 5f, 5f), Vector3.forward);
            Assert.IsTrue(ScreenSurfacePointer.TryProject(ray, WorldToLocal, out Vector2 uv));
            Assert.AreEqual(0.5f, uv.x, 1e-4f);
            Assert.AreEqual(0.5f, uv.y, 1e-4f);
        }

        [Test]
        public void Corners_MapToCanvasCorners_WithXToTheRight()
        {
            var bottomLeft = new Ray(new Vector3(-4.8f, 1.4f, 5f), Vector3.forward);
            var topRight = new Ray(new Vector3(4.8f, 8.6f, 5f), Vector3.forward);
            Assert.IsTrue(ScreenSurfacePointer.TryProject(bottomLeft, WorldToLocal, out Vector2 a));
            Assert.IsTrue(ScreenSurfacePointer.TryProject(topRight, WorldToLocal, out Vector2 b));
            Assert.AreEqual(Vector2.zero.x, a.x, 1e-4f);
            Assert.AreEqual(Vector2.zero.y, a.y, 1e-4f);
            Assert.AreEqual(1f, b.x, 1e-4f);
            Assert.AreEqual(1f, b.y, 1e-4f);
        }

        [Test]
        public void OffScreen_IsOutsideZeroToOne()
        {
            var ray = new Ray(new Vector3(10f, 5f, 5f), Vector3.forward);
            Assert.IsTrue(ScreenSurfacePointer.TryProject(ray, WorldToLocal, out Vector2 uv));
            Assert.Greater(uv.x, 1f);
        }

        [Test]
        public void Behind_OrAway_OrParallel_Fails()
        {
            Assert.IsFalse(ScreenSurfacePointer.TryProject(new Ray(new Vector3(0f, 5f, 20f), Vector3.back), WorldToLocal, out _), "From behind.");
            Assert.IsFalse(ScreenSurfacePointer.TryProject(new Ray(new Vector3(0f, 5f, 5f), Vector3.back), WorldToLocal, out _), "Looking away.");
            Assert.IsFalse(ScreenSurfacePointer.TryProject(new Ray(new Vector3(0f, 5f, 5f), Vector3.right), WorldToLocal, out _), "Parallel.");
        }
    }

    public class EggMeshTests
    {
        [Test]
        public void HasExpectedShape_AndCrispBand()
        {
            EggMesh.Settings settings = EggMesh.Settings.Default;
            Mesh mesh = EggMesh.Create(settings);
            try
            {
                Assert.AreEqual(settings.Height, mesh.bounds.size.y, 1e-3f);
                Assert.That(mesh.bounds.size.x, Is.InRange(settings.Radius * 1.8f, settings.Radius * 2.2f));
                Assert.AreEqual(0f, mesh.bounds.min.y, 1e-4f, "Feet at the origin.");

                // Widest ring sits in the lower half (wobble-doll shape).
                float widestY = 0f, widest = 0f;
                foreach (Vector3 vertex in mesh.vertices)
                {
                    float r = new Vector2(vertex.x, vertex.z).magnitude;
                    if (r > widest)
                    {
                        widest = r;
                        widestY = vertex.y;
                    }
                }
                Assert.Less(widestY, settings.Height * 0.5f);

                // Every band is painted, and its colour only sits inside it (the face band and the panel seams).
                Vector3[] vertices = mesh.vertices;
                Color[] colors = mesh.colors;
                EggMesh.Band face = settings.Bands[settings.Bands.Length - 1];
                int faceVertices = 0;
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (colors[i] != face.Color)
                        continue;
                    faceVertices++;
                    float h = vertices[i].y / settings.Height;
                    Assert.That(h, Is.InRange(face.Bottom - 1e-4f, face.Top + 1e-4f));
                }
                Assert.Greater(faceVertices, 0);
                foreach (EggMesh.Band band in settings.Bands)
                    Assert.Contains(band.Color, colors);
            }
            finally
            {
                Object.DestroyImmediate(mesh);
            }
        }
    }

    public class MovementCheckTests
    {
        [Test]
        public void HorizontalSpeedOnly()
        {
            Assert.IsFalse(MovementCheck.IsTooFast(Vector3.zero, new Vector3(3f, 0f, 0f), 0.5f, 8f), "6 m/s is fine.");
            Assert.IsTrue(MovementCheck.IsTooFast(Vector3.zero, new Vector3(5f, 0f, 0f), 0.5f, 8f), "10 m/s is not.");
            Assert.IsFalse(MovementCheck.IsTooFast(Vector3.zero, new Vector3(0f, 20f, 0f), 0.5f, 8f), "Falling is not judged.");
            Assert.IsFalse(MovementCheck.IsTooFast(Vector3.zero, new Vector3(100f, 0f, 0f), 0f, 8f), "No time elapsed.");
        }
    }
}
