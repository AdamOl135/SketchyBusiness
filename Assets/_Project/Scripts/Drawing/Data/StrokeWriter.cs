using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Writes a set of strokes at a steady pen speed: ask for everything written so far (a distance along the strokes) and get the new brush
    /// positions since the last ask, spaced evenly. Between strokes the pen "travels" for a while without drawing, so the writing pauses
    /// slightly between letters. Pure maths, unit-tested.
    /// </summary>
    public sealed class StrokeWriter
    {
        private readonly List<List<Vector2>> strokes;
        private readonly float[] startOffsets;
        private readonly float[] lengths;
        private readonly float spacing;
        private float previous;

        public StrokeWriter(IReadOnlyList<List<Vector2>> strokes, float spacing, float penLiftLength)
        {
            this.strokes = new List<List<Vector2>>(strokes);
            this.spacing = Mathf.Max(0.01f, spacing);
            startOffsets = new float[this.strokes.Count];
            lengths = new float[this.strokes.Count];

            float offset = 0f;
            for (int i = 0; i < this.strokes.Count; i++)
            {
                lengths[i] = PathLength(this.strokes[i]);
                startOffsets[i] = offset;
                offset += lengths[i] + penLiftLength;
            }
            TotalLength = Mathf.Max(0f, offset - penLiftLength);
            Reset();
        }

        /// <summary>The distance at which everything has been written (drawing plus the pen lifts between strokes).</summary>
        public float TotalLength { get; }

        public bool Finished => previous >= TotalLength;

        public void Reset() => previous = -1f;

        /// <summary>Adds the brush positions between the last call's distance and <paramref name="distance"/> (the total written so far).</summary>
        public void Advance(float distance, List<Vector2> points)
        {
            distance = Mathf.Min(distance, TotalLength);
            if (distance <= previous)
                return;

            for (int i = 0; i < strokes.Count; i++)
            {
                float from = previous - startOffsets[i];
                float to = distance - startOffsets[i];
                if (to < 0f || from > lengths[i])
                    continue;

                float end = Mathf.Min(to, lengths[i]);
                // Positions at every multiple of the spacing within (from, end]; the very first call includes the start (0).
                float next = from < 0f ? 0f : (Mathf.Floor(from / spacing) + 1f) * spacing;
                for (float d = next; d <= end + 1e-4f; d += spacing)
                    points.Add(PointAt(strokes[i], Mathf.Min(d, lengths[i])));

                // Make sure the end of a finished stroke is inked even when it is not on a multiple of the spacing.
                if (to >= lengths[i] && from < lengths[i])
                    points.Add(strokes[i][strokes[i].Count - 1]);
            }
            previous = distance;
        }

        private static float PathLength(List<Vector2> path)
        {
            float length = 0f;
            for (int i = 1; i < path.Count; i++)
                length += Vector2.Distance(path[i - 1], path[i]);
            return length;
        }

        private static Vector2 PointAt(List<Vector2> path, float distance)
        {
            for (int i = 1; i < path.Count; i++)
            {
                float segment = Vector2.Distance(path[i - 1], path[i]);
                if (distance <= segment || i == path.Count - 1)
                    return segment <= 1e-6f ? path[i] : Vector2.Lerp(path[i - 1], path[i], Mathf.Clamp01(distance / segment));
                distance -= segment;
            }
            return path[0];
        }
    }
}
