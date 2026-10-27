using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// A tiny handwriting font made of pen strokes, so text can be written onto the canvas stroke by stroke like a drawer would
    /// (the title screen writes "Welcome!" or "Willkommen!"). Each glyph is a list of polylines in a box that is 1 high (baseline 0, capitals and tall letters
    /// up to 1, lower case up to 0.5), written in the order they would be drawn. Only the letters the game needs are defined (the greeting in each interface language); anything
    /// else is skipped.
    /// </summary>
    public static class StrokeFont
    {
        private const float Gap = 0.16f;
        private const float SpaceWidth = 0.4f;

        private readonly struct Glyph
        {
            public readonly float Width;
            public readonly List<List<Vector2>> Strokes;

            public Glyph(float width, List<List<Vector2>> strokes)
            {
                Width = width;
                Strokes = strokes;
            }
        }

        /// <summary>
        /// The strokes of <paramref name="text"/> in canvas pixels (origin bottom-left, y up), scaled so the text is <paramref name="widthPixels"/> wide
        /// and centred on <paramref name="center"/>.
        /// </summary>
        public static List<List<Vector2>> Layout(string text, Vector2 center, float widthPixels)
        {
            var strokes = new List<List<Vector2>>();
            float cursor = 0f;
            foreach (char letter in text)
            {
                if (letter == ' ')
                {
                    cursor += SpaceWidth;
                    continue;
                }
                if (!TryGlyph(letter, out Glyph glyph))
                    continue;

                foreach (List<Vector2> stroke in glyph.Strokes)
                {
                    var moved = new List<Vector2>(stroke.Count);
                    foreach (Vector2 point in stroke)
                        moved.Add(new Vector2(point.x + cursor, point.y));
                    strokes.Add(moved);
                }
                cursor += glyph.Width + Gap;
            }

            float total = Mathf.Max(0.001f, cursor - Gap);
            float scale = widthPixels / total;
            foreach (List<Vector2> stroke in strokes)
            {
                for (int i = 0; i < stroke.Count; i++)
                    stroke[i] = center + new Vector2((stroke[i].x - total * 0.5f) * scale, (stroke[i].y - 0.5f) * scale);
            }
            return strokes;
        }

        /// <summary>Whether <paramref name="letter"/> can be written (spaces are handled by the layout; other characters are skipped).</summary>
        public static bool HasGlyph(char letter) => TryGlyph(letter, out _);

        private static bool TryGlyph(char letter, out Glyph glyph)
        {
            switch (letter)
            {
                case 'W':
                    glyph = new Glyph(1f, One(P(0f, 1f), P(0.25f, 0f), P(0.5f, 0.66f), P(0.75f, 0f), P(1f, 1f)));
                    return true;
                case 'e':
                {
                    var stroke = new List<Vector2> { P(0f, 0.25f), P(0.5f, 0.25f) };
                    Arc(stroke, P(0.25f, 0.25f), 0.25f, 0.25f, 0f, 320f);
                    glyph = new Glyph(0.52f, new List<List<Vector2>> { stroke });
                    return true;
                }
                case 'l':
                {
                    var stroke = new List<Vector2> { P(0.1f, 1f), P(0.1f, 0.12f) };
                    Arc(stroke, P(0.22f, 0.12f), 0.12f, 0.12f, 180f, 270f);
                    stroke.Add(P(0.32f, 0.01f));
                    glyph = new Glyph(0.34f, new List<List<Vector2>> { stroke });
                    return true;
                }
                case 'c':
                {
                    var stroke = new List<Vector2>();
                    Arc(stroke, P(0.26f, 0.25f), 0.25f, 0.25f, 45f, 315f);
                    glyph = new Glyph(0.52f, new List<List<Vector2>> { stroke });
                    return true;
                }
                case 'o':
                {
                    var stroke = new List<Vector2>();
                    Arc(stroke, P(0.26f, 0.25f), 0.25f, 0.25f, 90f, 450f);
                    glyph = new Glyph(0.52f, new List<List<Vector2>> { stroke });
                    return true;
                }
                case 'm':
                {
                    var stem = One(P(0f, 0.5f), P(0f, 0f));
                    var first = new List<Vector2>();
                    Arc(first, P(0.17f, 0.31f), 0.17f, 0.19f, 180f, 0f);
                    first.Add(P(0.34f, 0f));
                    var second = new List<Vector2>();
                    Arc(second, P(0.51f, 0.31f), 0.17f, 0.19f, 180f, 0f);
                    second.Add(P(0.68f, 0f));
                    stem.Add(first);
                    stem.Add(second);
                    glyph = new Glyph(0.68f, stem);
                    return true;
                }
                case 'i':
                    glyph = new Glyph(0.1f, new List<List<Vector2>> { new() { P(0.05f, 0.5f), P(0.05f, 0f) }, new() { P(0.05f, 0.74f), P(0.05f, 0.75f) } });
                    return true;
                case 'n':
                {
                    var stem = One(P(0f, 0.5f), P(0f, 0f));
                    var arch = new List<Vector2>();
                    Arc(arch, P(0.17f, 0.31f), 0.17f, 0.19f, 180f, 0f);
                    arch.Add(P(0.34f, 0f));
                    stem.Add(arch);
                    glyph = new Glyph(0.34f, stem);
                    return true;
                }
                case 'k':
                    glyph = new Glyph(0.34f, new List<List<Vector2>> { new() { P(0.02f, 1f), P(0.02f, 0f) }, new() { P(0.32f, 0.5f), P(0.02f, 0.2f), P(0.34f, 0f) } });
                    return true;
                case '!':
                    glyph = new Glyph(0.1f, new List<List<Vector2>> { new() { P(0.05f, 1f), P(0.05f, 0.3f) }, new() { P(0.05f, 0.04f), P(0.05f, 0.05f) } });
                    return true;
                default:
                    glyph = default;
                    return false;
            }
        }

        private static Vector2 P(float x, float y) => new(x, y);

        private static List<List<Vector2>> One(params Vector2[] points) => new() { new List<Vector2>(points) };

        /// <summary>Points along an ellipse from <paramref name="fromDegrees"/> to <paramref name="toDegrees"/> (counter-clockwise when the end is larger).</summary>
        private static void Arc(List<Vector2> into, Vector2 center, float radiusX, float radiusY, float fromDegrees, float toDegrees)
        {
            int steps = Mathf.Max(6, Mathf.CeilToInt(Mathf.Abs(toDegrees - fromDegrees) / 15f));
            for (int i = 0; i <= steps; i++)
            {
                float angle = Mathf.Lerp(fromDegrees, toDegrees, i / (float)steps) * Mathf.Deg2Rad;
                into.Add(center + new Vector2(Mathf.Cos(angle) * radiusX, Mathf.Sin(angle) * radiusY));
            }
        }
    }
}
