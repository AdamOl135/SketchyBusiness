using System;

namespace Scrubble.Drawing
{
    /// <summary>
    /// A slice of one stroke: the points captured during one batch interval (~50 ms).
    /// The first batch of a stroke has <see cref="IsStrokeStart"/>; the last has <see cref="IsStrokeEnd"/>
    /// (an end-only batch may carry no points).
    /// </summary>
    public sealed class StrokeBatch
    {
        /// <summary>Rough serialized size: header plus 4 bytes per point. Used for chunking.</summary>
        public const int HeaderBytes = 12;

        public readonly uint StrokeId;
        public readonly BrushStyle Style;
        public readonly bool IsStrokeStart;
        public readonly bool IsStrokeEnd;
        public readonly CanvasPoint[] Points;

        public StrokeBatch(uint strokeId, BrushStyle style, bool isStrokeStart, bool isStrokeEnd, CanvasPoint[] points)
        {
            StrokeId = strokeId;
            Style = style;
            IsStrokeStart = isStrokeStart;
            IsStrokeEnd = isStrokeEnd;
            Points = points ?? Array.Empty<CanvasPoint>();
        }

        public int ApproximateWireSize => HeaderBytes + Points.Length * 4;
    }
}
