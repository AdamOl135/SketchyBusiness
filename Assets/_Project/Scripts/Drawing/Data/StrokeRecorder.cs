using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// Turns raw pointer samples into network-ready <see cref="StrokeBatch"/>es: drops points that barely
    /// moved, quantizes them, and emits a batch every interval (or early when full).
    /// Time is passed in, so this is plain C# and unit-testable.
    /// </summary>
    public sealed class StrokeRecorder
    {
        private readonly Vector2 canvasSize;
        private readonly float batchInterval;
        private readonly float minDistanceSqr;
        private readonly int maxPointsPerBatch;
        private readonly List<CanvasPoint> pending = new();

        private uint nextStrokeId = 1;
        private BrushStyle style;
        private bool startPending;
        private float lastFlushTime;
        private Vector2 lastAcceptedPixels;

        public StrokeRecorder(Vector2 canvasSizePixels, float batchIntervalSeconds, float minPointDistancePixels, int maxPointsPerBatch)
        {
            canvasSize = canvasSizePixels;
            batchInterval = batchIntervalSeconds;
            minDistanceSqr = minPointDistancePixels * minPointDistancePixels;
            this.maxPointsPerBatch = Mathf.Max(1, maxPointsPerBatch);
        }

        public event Action<StrokeBatch> BatchReady;

        public bool IsRecording { get; private set; }
        public uint CurrentStrokeId { get; private set; }

        /// <summary>Starts a new stroke. The first point is always kept and returned (quantized).</summary>
        public CanvasPoint Begin(BrushStyle brushStyle, Vector2 normalizedPoint, float time)
        {
            if (IsRecording)
                End(time);

            CurrentStrokeId = nextStrokeId;
            nextStrokeId = nextStrokeId == uint.MaxValue ? 1 : nextStrokeId + 1;
            style = brushStyle;
            IsRecording = true;
            startPending = true;
            lastFlushTime = time;
            pending.Clear();

            CanvasPoint point = CanvasPoint.FromNormalized(normalizedPoint);
            pending.Add(point);
            lastAcceptedPixels = point.ToPixels(canvasSize);
            return point;
        }

        /// <summary>Adds a sample. Returns false (and records nothing) if it is too close to the previous point.</summary>
        public bool TryAddPoint(Vector2 normalizedPoint, float time, out CanvasPoint accepted)
        {
            accepted = default;
            if (!IsRecording)
                return false;

            CanvasPoint point = CanvasPoint.FromNormalized(normalizedPoint);
            Vector2 pixels = point.ToPixels(canvasSize);
            if ((pixels - lastAcceptedPixels).sqrMagnitude < minDistanceSqr)
                return false;

            pending.Add(point);
            lastAcceptedPixels = pixels;
            accepted = point;

            if (pending.Count >= maxPointsPerBatch)
                Flush(time, false);
            return true;
        }

        /// <summary>Call every frame; sends the pending points once the batch interval has passed.</summary>
        public void Tick(float time)
        {
            if (IsRecording && pending.Count > 0 && time - lastFlushTime >= batchInterval)
                Flush(time, false);
        }

        /// <summary>Finishes the stroke and sends the final batch (with the end flag).</summary>
        public void End(float time)
        {
            if (!IsRecording)
                return;

            Flush(time, true);
            IsRecording = false;
        }

        private void Flush(float time, bool isEnd)
        {
            var batch = new StrokeBatch(CurrentStrokeId, style, startPending, isEnd, pending.ToArray());
            pending.Clear();
            startPending = false;
            lastFlushTime = time;
            BatchReady?.Invoke(batch);
        }
    }
}
