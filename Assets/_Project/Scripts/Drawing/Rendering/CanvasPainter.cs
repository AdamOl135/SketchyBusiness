using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Paints strokes onto the <see cref="CanvasSurface"/> artwork layer. Used identically for the drawer's
    /// local echo (point by point) and for strokes received from the network (batch by batch), so both
    /// produce the same pixels.
    /// </summary>
    public sealed class CanvasPainter : MonoBehaviour
    {
        [SerializeField] private CanvasSurface surface;
        [SerializeField] private DrawingConfig config;
        [SerializeField] private ColorPalette palette;

        private readonly Dictionary<uint, ActiveStroke> activeStrokes = new();
        private readonly List<Vector2> stamps = new(256);

        /// <summary>Strokes started since the last clear (debug display).</summary>
        public int StrokesSinceClear { get; private set; }

        public void BeginStroke(uint strokeId, BrushStyle style, CanvasPoint point)
        {
            stamps.Clear();
            BeginInternal(strokeId, style, point);
            Flush(style);
        }

        public void AddPoint(uint strokeId, CanvasPoint point)
        {
            if (!activeStrokes.TryGetValue(strokeId, out ActiveStroke stroke))
                return;

            stamps.Clear();
            stroke.Path.Add(ToPixels(point), stamps);
            Flush(stroke.Style);
        }

        public void EndStroke(uint strokeId)
        {
            if (!activeStrokes.Remove(strokeId, out ActiveStroke stroke))
                return;

            stamps.Clear();
            stroke.Path.End(stamps);
            Flush(stroke.Style);
        }

        /// <summary>Paints a whole batch with a single flush.</summary>
        public void ApplyBatch(StrokeBatch batch)
        {
            stamps.Clear();
            int start = 0;

            if (batch.IsStrokeStart && batch.Points.Length > 0)
            {
                BeginInternal(batch.StrokeId, batch.Style, batch.Points[0]);
                start = 1;
            }

            if (activeStrokes.TryGetValue(batch.StrokeId, out ActiveStroke stroke))
            {
                for (int i = start; i < batch.Points.Length; i++)
                    stroke.Path.Add(ToPixels(batch.Points[i]), stamps);

                if (batch.IsStrokeEnd)
                {
                    stroke.Path.End(stamps);
                    activeStrokes.Remove(batch.StrokeId);
                }
            }

            Flush(batch.Style);
        }

        /// <summary>The paint bucket: pours a palette colour into the region around a canvas point (the same on every machine).</summary>
        public void ApplyFill(CanvasPoint point, byte colorIndex)
        {
            Vector2 pixels = point.ToPixels(surface.Size);
            surface.FloodFill(pixels, palette.GetColor(colorIndex), config.FillTolerance, config.FillGrowPixels);
            StrokesSinceClear++;
        }

        public void ClearCanvas()
        {
            activeStrokes.Clear();
            surface.ClearArtwork();
            StrokesSinceClear = 0;
        }

        private void BeginInternal(uint strokeId, BrushStyle style, CanvasPoint point)
        {
            if (!activeStrokes.TryGetValue(strokeId, out ActiveStroke stroke))
            {
                stroke = new ActiveStroke();
                activeStrokes.Add(strokeId, stroke);
            }

            stroke.Style = style;
            float spacing = config.GetBrushDiameter(style.SizeIndex) * config.StampSpacing;
            stroke.Path.Begin(ToPixels(point), spacing, config.Smoothing, config.SmoothingStepPixels, stamps);
            StrokesSinceClear++;
        }

        private void Flush(BrushStyle style)
        {
            if (stamps.Count == 0)
                return;

            Color color = style.Tool == DrawTool.Eraser ? config.BackgroundColor : palette.GetColor(style.ColorIndex);
            surface.DrawStamps(stamps, config.GetBrushDiameter(style.SizeIndex), color);
            stamps.Clear();
        }

        private Vector2 ToPixels(CanvasPoint point) => point.ToPixels(surface.Size);

        private sealed class ActiveStroke
        {
            public readonly StrokePath Path = new();
            public BrushStyle Style;
        }
    }
}
