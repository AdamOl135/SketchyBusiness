using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Builds the placeholder avatar body: a smooth egg (wider at the bottom, like a wobble doll) with painted
    /// bands baked into vertex colors: the dark face band and thin mecha panel seams. Band edges get duplicated
    /// rings so the paint lines stay crisp. Generated in code so the art pass can simply swap in a real model.
    /// </summary>
    public static class EggMesh
    {
        /// <summary>A painted ring between two heights (fractions of the egg's height).</summary>
        public struct Band
        {
            public float Bottom;
            public float Top;
            public Color Color;

            public Band(float bottom, float top, Color color)
            {
                Bottom = bottom;
                Top = top;
                Color = color;
            }
        }

        public struct Settings
        {
            public float Height;
            public float Radius;
            /// <summary>How much wider the bottom is than the top (0 = symmetric).</summary>
            public float BottomBias;
            public int Rings;
            public int Sectors;
            public Color BodyColor;
            /// <summary>Non-overlapping painted bands (multiplied with the player's colour by the shader).</summary>
            public Band[] Bands;

            public static Settings Default => new()
            {
                Height = 1.2f,
                Radius = 0.42f,
                BottomBias = 0.12f,
                Rings = 28,
                Sectors = 32,
                BodyColor = Color.white,
                Bands = new[]
                {
                    new Band(0.27f, 0.285f, new Color(0.62f, 0.62f, 0.66f)), // Lower panel seam.
                    new Band(0.48f, 0.495f, new Color(0.62f, 0.62f, 0.66f)), // Upper panel seam.
                    new Band(0.66f, 0.8f, new Color(0.35f, 0.3f, 0.32f))     // Face band.
                }
            };
        }

        public static Mesh Create(Settings settings)
        {
            List<(float height, Color color)> rings = BuildRings(settings);
            int sectors = Mathf.Max(3, settings.Sectors);

            var vertices = new List<Vector3>();
            var colors = new List<Color>();
            var uvs = new List<Vector2>();
            var triangles = new List<int>();

            for (int r = 0; r < rings.Count; r++)
            {
                (float h, Color color) = rings[r];
                float theta = Mathf.Acos(1f - 2f * h);
                float radius = settings.Radius * Mathf.Sin(theta) * (1f + settings.BottomBias * Mathf.Cos(theta));
                float y = settings.Height * h;

                for (int s = 0; s <= sectors; s++)
                {
                    float angle = s / (float)sectors * Mathf.PI * 2f;
                    vertices.Add(new Vector3(Mathf.Sin(angle) * radius, y, Mathf.Cos(angle) * radius));
                    colors.Add(color);
                    uvs.Add(new Vector2(s / (float)sectors, h));
                }
            }

            int stride = sectors + 1;
            for (int r = 0; r < rings.Count - 1; r++)
            {
                // Duplicate rings at the band edges share a height: no triangles between them.
                if (Mathf.Approximately(rings[r].height, rings[r + 1].height))
                    continue;

                for (int s = 0; s < sectors; s++)
                {
                    int a = r * stride + s;
                    int b = a + stride;
                    // Clockwise seen from outside (Unity's front face), so the surface faces out.
                    triangles.Add(a);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(b + 1);
                    triangles.Add(b);
                }
            }

            var mesh = new Mesh { name = "EggBody" };
            mesh.SetVertices(vertices);
            mesh.SetColors(colors);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(triangles, 0);
            mesh.RecalculateNormals();
            mesh.RecalculateBounds();
            return mesh;
        }

        private static List<(float, Color)> BuildRings(Settings settings)
        {
            var edges = new List<float>();
            if (settings.Bands != null)
            {
                foreach (Band band in settings.Bands)
                {
                    edges.Add(band.Bottom);
                    edges.Add(band.Top);
                }
            }
            edges.Sort();

            var rings = new List<(float, Color)>();
            int count = Mathf.Max(4, settings.Rings);
            int nextEdge = 0;
            for (int i = 0; i <= count; i++)
            {
                float h = i / (float)count;

                // Each band edge gets two rings at the same height: the colour below and the colour above.
                while (nextEdge < edges.Count && edges[nextEdge] <= h)
                {
                    float edge = edges[nextEdge++];
                    rings.Add((edge, ColorAt(settings, edge - 1e-4f)));
                    rings.Add((edge, ColorAt(settings, edge + 1e-4f)));
                }

                if (!IsEdge(edges, h))
                    rings.Add((h, ColorAt(settings, h)));
            }
            return rings;
        }

        private static Color ColorAt(Settings settings, float h)
        {
            if (settings.Bands != null)
            {
                foreach (Band band in settings.Bands)
                {
                    if (h > band.Bottom && h < band.Top)
                        return band.Color;
                }
            }
            return settings.BodyColor;
        }

        private static bool IsEdge(List<float> edges, float h)
        {
            foreach (float edge in edges)
            {
                if (Mathf.Approximately(edge, h))
                    return true;
            }
            return false;
        }
    }
}
