using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Draws the emote icons (and the wheel's soft disc) as small sprites: round badges with simple faces, a heart, a star, a
    /// question mark and a music note. Everything is shapes in a -1..1 square, rendered with 3 x 3 supersampling and written as
    /// PNGs under Art/Textures/Emotes by Build Scenes, so changing a colour or a face is a matter of editing this file.
    /// </summary>
    internal static class EmoteIcons
    {
        public const string Folder = "Assets/_Project/Art/Textures/Emotes";
        private const int Size = 128;

        private static readonly Color Ink = new(0.18f, 0.12f, 0.07f);
        private static readonly Color Yellow = new(1f, 0.81f, 0.23f);
        private static readonly Color White = Color.white;

        private delegate bool Shape(Vector2 p);

        /// <summary>One sprite per EmoteKind, in wheel order.</summary>
        public static Sprite[] BuildAll()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                ScrubbleSceneBuilder.EnsureAssetFolder(Folder);

            return new[]
            {
                Save("Hello", Hello()),
                Save("Laugh", Laugh()),
                Save("Love", Love()),
                Save("Cheer", Cheer()),
                Save("Sad", Sad()),
                Save("Angry", Angry()),
                Save("Huh", Huh()),
                Save("Dance", Dance())
            };
        }

        /// <summary>A soft dark disc: the wheel's backdrop and the pointer dot.</summary>
        public static Sprite Disc(string name, Color color)
        {
            var painter = new Painter();
            painter.Fill(Circle(Vector2.zero, 0.96f), color);
            return Save(name, painter);
        }

        // ---------- The icons ----------

        private static Painter Hello()
        {
            Painter p = Badge(Yellow);
            p.Fill(Circle(new Vector2(-0.3f, 0.2f), 0.09f), Ink);
            p.Fill(Circle(new Vector2(0.3f, 0.2f), 0.09f), Ink);
            p.Fill(Arc(new Vector2(0f, 0.05f), 0.45f, 205f, 335f, 0.09f), Ink);
            return p;
        }

        private static Painter Laugh()
        {
            Painter p = Badge(Yellow);
            p.Fill(Line(new[] { new Vector2(-0.46f, 0.18f), new Vector2(-0.3f, 0.34f), new Vector2(-0.14f, 0.18f) }, 0.09f), Ink);
            p.Fill(Line(new[] { new Vector2(0.14f, 0.18f), new Vector2(0.3f, 0.34f), new Vector2(0.46f, 0.18f) }, 0.09f), Ink);
            Shape mouth = q => q.sqrMagnitude <= 0.5f * 0.5f && q.y < -0.02f;
            p.Fill(mouth, Ink);
            p.Fill(q => mouth(q) && (q - new Vector2(0f, -0.46f)).sqrMagnitude <= 0.2f * 0.2f, new Color(0.92f, 0.3f, 0.3f));
            return p;
        }

        private static Painter Love()
        {
            var p = new Painter();
            p.Fill(Heart(1.0f), Ink);
            p.Fill(Heart(0.88f), new Color(0.93f, 0.2f, 0.32f));
            p.Fill(Circle(new Vector2(-0.38f, 0.38f), 0.13f), new Color(1f, 1f, 1f, 0.55f));
            return p;
        }

        private static Painter Cheer()
        {
            var p = new Painter();
            p.Fill(Star(0.97f, 0.42f), Ink);
            p.Fill(Star(0.82f, 0.36f), new Color(1f, 0.82f, 0.18f));
            p.Fill(Circle(new Vector2(-0.18f, 0.22f), 0.08f), new Color(1f, 1f, 1f, 0.6f));
            return p;
        }

        private static Painter Sad()
        {
            Painter p = Badge(Yellow);
            p.Fill(Circle(new Vector2(-0.3f, 0.15f), 0.09f), Ink);
            p.Fill(Circle(new Vector2(0.3f, 0.15f), 0.09f), Ink);
            p.Fill(Arc(new Vector2(0f, -0.62f), 0.42f, 50f, 130f, 0.09f), Ink);
            Color tear = new(0.35f, 0.65f, 1f);
            p.Fill(Circle(new Vector2(0.36f, -0.12f), 0.1f), tear);
            p.Fill(Circle(new Vector2(0.36f, -0.3f), 0.08f), tear);
            return p;
        }

        private static Painter Angry()
        {
            Painter p = Badge(new Color(0.96f, 0.42f, 0.24f));
            p.Fill(Line(new[] { new Vector2(-0.6f, 0.42f), new Vector2(-0.1f, 0.22f) }, 0.1f), Ink);
            p.Fill(Line(new[] { new Vector2(0.6f, 0.42f), new Vector2(0.1f, 0.22f) }, 0.1f), Ink);
            p.Fill(Circle(new Vector2(-0.3f, 0.05f), 0.09f), Ink);
            p.Fill(Circle(new Vector2(0.3f, 0.05f), 0.09f), Ink);
            p.Fill(Arc(new Vector2(0f, -0.62f), 0.34f, 55f, 125f, 0.09f), Ink);
            return p;
        }

        private static Painter Huh()
        {
            Painter p = Badge(new Color(0.31f, 0.56f, 0.88f));
            var hook = new List<Vector2>();
            for (int i = 0; i <= 24; i++)
            {
                float angle = Mathf.Lerp(160f, -60f, i / 24f) * Mathf.Deg2Rad;
                hook.Add(new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 0.27f + new Vector2(0f, 0.3f));
            }
            hook.Add(new Vector2(0f, -0.08f));
            hook.Add(new Vector2(0f, -0.2f));
            p.Fill(Line(hook.ToArray(), 0.13f), White);
            p.Fill(Circle(new Vector2(0f, -0.45f), 0.09f), White);
            return p;
        }

        private static Painter Dance()
        {
            Painter p = Badge(new Color(0.54f, 0.35f, 0.85f));
            p.Fill(Circle(new Vector2(-0.18f, -0.32f), 0.18f), White);
            p.Fill(Line(new[] { new Vector2(-0.03f, -0.32f), new Vector2(-0.03f, 0.5f) }, 0.1f), White);
            p.Fill(Line(new[] { new Vector2(-0.03f, 0.5f), new Vector2(0.3f, 0.36f), new Vector2(0.3f, 0.14f) }, 0.1f), White);
            return p;
        }

        private static Painter Badge(Color color)
        {
            var p = new Painter();
            p.Fill(Circle(Vector2.zero, 0.96f), Ink);
            p.Fill(Circle(Vector2.zero, 0.84f), color);
            return p;
        }

        // ---------- Shapes (all in a -1..1 square, y up) ----------

        private static Shape Circle(Vector2 center, float radius) => p => (p - center).sqrMagnitude <= radius * radius;

        private static Shape Line(Vector2[] points, float width) => p =>
        {
            for (int i = 0; i + 1 < points.Length; i++)
            {
                if (DistanceToSegment(p, points[i], points[i + 1]) <= width * 0.5f)
                    return true;
            }
            return false;
        };

        private static Shape Arc(Vector2 center, float radius, float fromDegrees, float toDegrees, float width)
        {
            const int steps = 24;
            var points = new Vector2[steps + 1];
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(fromDegrees, toDegrees, i / (float)steps) * Mathf.Deg2Rad;
                points[i] = center + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * radius;
            }
            return Line(points, width);
        }

        /// <summary>The classic implicit heart curve, scaled to fit the square.</summary>
        private static Shape Heart(float scale) => p =>
        {
            float x = p.x / scale * 1.3f;
            float y = (p.y / scale + 0.08f) * 1.3f;
            float a = x * x + y * y - 1f;
            return a * a * a - x * x * y * y * y <= 0f;
        };

        private static Shape Star(float outer, float inner)
        {
            var points = new Vector2[10];
            for (int i = 0; i < 10; i++)
            {
                float angle = (90f + i * 36f) * Mathf.Deg2Rad;
                points[i] = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * (i % 2 == 0 ? outer : inner);
            }
            return p => InsidePolygon(p, points);
        }

        private static bool InsidePolygon(Vector2 p, Vector2[] polygon)
        {
            bool inside = false;
            for (int i = 0, j = polygon.Length - 1; i < polygon.Length; j = i++)
            {
                if ((polygon[i].y > p.y) != (polygon[j].y > p.y) &&
                    p.x < (polygon[j].x - polygon[i].x) * (p.y - polygon[i].y) / (polygon[j].y - polygon[i].y) + polygon[i].x)
                    inside = !inside;
            }
            return inside;
        }

        private static float DistanceToSegment(Vector2 p, Vector2 a, Vector2 b)
        {
            Vector2 ab = b - a;
            float t = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(1e-6f, ab.sqrMagnitude));
            return (p - (a + ab * t)).magnitude;
        }

        // ---------- Drawing and saving ----------

        private sealed class Painter
        {
            public readonly Color[] Pixels = new Color[Size * Size];

            /// <summary>Paints <paramref name="shape"/> over what is there, antialiased by 3 x 3 sampling.</summary>
            public void Fill(Shape shape, Color color)
            {
                for (int y = 0; y < Size; y++)
                {
                    for (int x = 0; x < Size; x++)
                    {
                        int hits = 0;
                        for (int sy = 0; sy < 3; sy++)
                        {
                            for (int sx = 0; sx < 3; sx++)
                            {
                                var point = new Vector2(
                                    ((x + (sx + 0.5f) / 3f) / Size) * 2f - 1f,
                                    ((y + (sy + 0.5f) / 3f) / Size) * 2f - 1f);
                                if (shape(point))
                                    hits++;
                            }
                        }

                        if (hits == 0)
                            continue;

                        float alpha = hits / 9f * color.a;
                        Color below = Pixels[y * Size + x];
                        float outAlpha = alpha + below.a * (1f - alpha);
                        Color mixed = outAlpha <= 0f ? Color.clear
                            : (new Color(color.r, color.g, color.b) * alpha + new Color(below.r, below.g, below.b) * (below.a * (1f - alpha))) / outAlpha;
                        Pixels[y * Size + x] = new Color(mixed.r, mixed.g, mixed.b, outAlpha);
                    }
                }
            }
        }

        private static Sprite Save(string name, Painter painter)
        {
            string path = $"{Folder}/Emote_{name}.png";
            var texture = new Texture2D(Size, Size, TextureFormat.RGBA32, false);
            texture.SetPixels(painter.Pixels);
            File.WriteAllBytes(path, texture.EncodeToPNG());
            UnityEngine.Object.DestroyImmediate(texture);
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);

            var importer = (TextureImporter)AssetImporter.GetAtPath(path);
            importer.textureType = TextureImporterType.Sprite;
            importer.spriteImportMode = SpriteImportMode.Single;
            importer.spritePixelsPerUnit = Size; // One metre wide at scale 1.
            importer.mipmapEnabled = false;
            importer.alphaIsTransparency = true;
            importer.maxTextureSize = 256;
            importer.SaveAndReimport();
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }
    }
}
