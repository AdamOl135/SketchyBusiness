using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Converts a stream of stroke points (canvas pixels) into evenly spaced brush stamp positions,
    /// so fast strokes have no gaps. With smoothing on, segments follow a Catmull-Rom curve; a segment
    /// is emitted once the point after it is known. Deterministic, so every client paints identical pixels.
    /// </summary>
    public sealed class StrokePath
    {
        private const int MaxCurveSteps = 64;

        private readonly List<Vector2> window = new(4);
        private float spacing;
        private bool smoothing;
        private float smoothingStep;
        private float distanceToNextStamp;
        private Vector2 lastPoint;

        public void Begin(Vector2 point, float stampSpacingPixels, bool smooth, float smoothingStepPixels, List<Vector2> stamps)
        {
            spacing = Mathf.Max(0.5f, stampSpacingPixels);
            smoothing = smooth;
            smoothingStep = Mathf.Max(0.5f, smoothingStepPixels);
            distanceToNextStamp = spacing;
            lastPoint = point;

            window.Clear();
            window.Add(point);
            stamps.Add(point);
        }

        public void Add(Vector2 point, List<Vector2> stamps)
        {
            if (!smoothing)
            {
                EmitLine(lastPoint, point, stamps);
                lastPoint = point;
                return;
            }

            window.Add(point);
            if (window.Count > 4)
                window.RemoveAt(0);

            int n = window.Count;
            if (n < 3)
                return;

            // Draw the segment that ends at the second-to-last point, now that its outgoing tangent is known.
            Vector2 p1 = window[n - 3];
            Vector2 p0 = n >= 4 ? window[n - 4] : p1;
            EmitCurve(p0, p1, window[n - 2], window[n - 1], stamps);
        }

        public void End(List<Vector2> stamps)
        {
            if (smoothing && window.Count >= 2)
            {
                int n = window.Count;
                Vector2 p1 = window[n - 2];
                Vector2 p2 = window[n - 1];
                Vector2 p0 = n >= 3 ? window[n - 3] : p1;
                EmitCurve(p0, p1, p2, p2, stamps);
            }

            window.Clear();
        }

        private void EmitCurve(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, List<Vector2> stamps)
        {
            float length = Vector2.Distance(p1, p2);
            int steps = Mathf.Clamp(Mathf.CeilToInt(length / smoothingStep), 1, MaxCurveSteps);

            Vector2 previous = p1;
            for (int i = 1; i <= steps; i++)
            {
                Vector2 next = CatmullRom(p0, p1, p2, p3, i / (float)steps);
                EmitLine(previous, next, stamps);
                previous = next;
            }
        }

        private void EmitLine(Vector2 from, Vector2 to, List<Vector2> stamps)
        {
            Vector2 delta = to - from;
            float length = delta.magnitude;
            if (length <= Mathf.Epsilon)
                return;

            Vector2 direction = delta / length;
            float travelled = 0f;
            while (distanceToNextStamp <= length - travelled)
            {
                travelled += distanceToNextStamp;
                stamps.Add(from + direction * travelled);
                distanceToNextStamp = spacing;
            }

            distanceToNextStamp -= length - travelled;
        }

        private static Vector2 CatmullRom(Vector2 p0, Vector2 p1, Vector2 p2, Vector2 p3, float t)
        {
            float t2 = t * t;
            float t3 = t2 * t;
            return 0.5f * (2f * p1
                           + (p2 - p0) * t
                           + (2f * p0 - 5f * p1 + 4f * p2 - p3) * t2
                           + (3f * p1 - p0 - 3f * p2 + p3) * t3);
        }
    }
}
