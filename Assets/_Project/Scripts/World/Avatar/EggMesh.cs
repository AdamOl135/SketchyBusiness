using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Builds the placeholder avatar body: a smooth egg (wider at the bottom, like a wobble doll) with a
    /// painted face band baked into vertex colors. The band edges get duplicated rings so the paint line
    /// stays crisp. Generated in code so the art pass can simply swap in a real model.
    /// </summary>
    public static class EggMesh
    {
        public struct Settings
        {
            public float Height;
            public float Radius;
            /// <summary>How much wider the bottom is than the top (0 = symmetric).</summary>
            public float BottomBias;
            public int Rings;
            public int Sectors;
            public Color BodyColor;
            public Color BandColor;
            /// <summary>Face band span as fractions of the height.</summary>
            public float BandBottom;
            public float BandTop;

            public static Settings Default => new()
            {
                Height = 1.2f,
                Radius = 0.42f,
                BottomBias = 0.12f,
                Rings = 28,
                Sectors = 32,
                BodyColor = Color.white,
                BandColor = new Color(0.35f, 0.3f, 0.32f),
                BandBottom = 0.66f,
                BandTop = 0.8f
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
                    triangles.Add(a);
                    triangles.Add(b);
                    triangles.Add(a + 1);
                    triangles.Add(a + 1);
                    triangles.Add(b);
                    triangles.Add(b + 1);
                }
            }

            var mesh = new Mesh { name = "Egg Body" };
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
            var rings = new List<(float, Color)>();
            int count = Mathf.Max(4, settings.Rings);
            bool bandStarted = false;
            bool bandEnded = false;

            for (int i = 0; i <= count; i++)
            {
                float h = i / (float)count;
                if (!bandStarted && h >= settings.BandBottom)
                {
                    rings.Add((settings.BandBottom, settings.BodyColor));
                    rings.Add((settings.BandBottom, settings.BandColor));
                    bandStarted = true;
                }
                if (!bandEnded && h >= settings.BandTop)
                {
                    rings.Add((settings.BandTop, settings.BandColor));
                    rings.Add((settings.BandTop, settings.BodyColor));
                    bandEnded = true;
                }

                bool inBand = h > settings.BandBottom && h < settings.BandTop;
                if (!Mathf.Approximately(h, settings.BandBottom) && !Mathf.Approximately(h, settings.BandTop))
                    rings.Add((h, inBand ? settings.BandColor : settings.BodyColor));
            }
            return rings;
        }
    }
}
