using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Drawing;
using UnityEngine;

namespace Scrubble.Tests
{
    public class CanvasPointTests
    {
        [Test]
        public void RoundTrip_StaysWithinQuantizationError()
        {
            var original = new Vector2(0.123456f, 0.987654f);
            Vector2 restored = CanvasPoint.FromNormalized(original).ToNormalized();
            Assert.That(Mathf.Abs(restored.x - original.x), Is.LessThan(1f / 65535f));
            Assert.That(Mathf.Abs(restored.y - original.y), Is.LessThan(1f / 65535f));
        }

        [Test]
        public void OutOfRange_IsClamped()
        {
            CanvasPoint point = CanvasPoint.FromNormalized(new Vector2(-0.5f, 1.5f));
            Assert.AreEqual(0, point.X);
            Assert.AreEqual(ushort.MaxValue, point.Y);
        }
    }

    public class StrokeRecorderTests
    {
        private static readonly Vector2 CanvasSize = new(1000f, 1000f);
        private static readonly BrushStyle Style = new(DrawTool.Pen, 3, 1);

        private List<StrokeBatch> batches;
        private StrokeRecorder recorder;

        [SetUp]
        public void SetUp()
        {
            batches = new List<StrokeBatch>();
            recorder = new StrokeRecorder(CanvasSize, 0.05f, 2f, 8);
            recorder.BatchReady += batches.Add;
        }

        [Test]
        public void TinyMoves_AreDropped()
        {
            recorder.Begin(Style, new Vector2(0.5f, 0.5f), 0f);
            Assert.IsFalse(recorder.TryAddPoint(new Vector2(0.5005f, 0.5f), 0.01f, out _)); // 0.5 px
            Assert.IsTrue(recorder.TryAddPoint(new Vector2(0.51f, 0.5f), 0.02f, out _));    // 10 px
        }

        [Test]
        public void Batches_FlushOnInterval_WithStartAndEndFlags()
        {
            recorder.Begin(Style, new Vector2(0.1f, 0.1f), 0f);
            recorder.TryAddPoint(new Vector2(0.2f, 0.1f), 0.01f, out _);
            recorder.Tick(0.02f);
            Assert.AreEqual(0, batches.Count, "Must wait for the batch interval.");

            recorder.Tick(0.06f);
            Assert.AreEqual(1, batches.Count);
            Assert.IsTrue(batches[0].IsStrokeStart);
            Assert.IsFalse(batches[0].IsStrokeEnd);
            Assert.AreEqual(2, batches[0].Points.Length);

            recorder.TryAddPoint(new Vector2(0.3f, 0.1f), 0.07f, out _);
            recorder.End(0.08f);
            Assert.AreEqual(2, batches.Count);
            Assert.IsFalse(batches[1].IsStrokeStart);
            Assert.IsTrue(batches[1].IsStrokeEnd);
            Assert.AreEqual(batches[0].StrokeId, batches[1].StrokeId);
        }

        [Test]
        public void FullBatch_FlushesEarly()
        {
            recorder.Begin(Style, new Vector2(0f, 0f), 0f);
            for (int i = 1; i < 8; i++)
                recorder.TryAddPoint(new Vector2(i * 0.01f, 0f), 0f, out _);

            Assert.AreEqual(1, batches.Count);
            Assert.AreEqual(8, batches[0].Points.Length);
        }

        [Test]
        public void EachStroke_GetsNewId()
        {
            recorder.Begin(Style, Vector2.zero, 0f);
            recorder.End(0f);
            recorder.Begin(Style, Vector2.one, 1f);
            recorder.End(1f);
            Assert.AreNotEqual(batches[0].StrokeId, batches[1].StrokeId);
        }
    }

    public class StrokePathTests
    {
        [Test]
        public void Begin_StampsTheFirstPoint()
        {
            var stamps = new List<Vector2>();
            new StrokePath().Begin(new Vector2(5f, 5f), 2f, false, 3f, stamps);
            Assert.AreEqual(1, stamps.Count);
            Assert.AreEqual(new Vector2(5f, 5f), stamps[0]);
        }

        [TestCase(false)]
        [TestCase(true)]
        public void LongSegments_HaveNoGapsLargerThanSpacing(bool smoothing)
        {
            const float spacing = 2f;
            var stamps = new List<Vector2>();
            var path = new StrokePath();
            path.Begin(new Vector2(0f, 0f), spacing, smoothing, 3f, stamps);
            path.Add(new Vector2(100f, 0f), stamps);
            path.Add(new Vector2(100f, 100f), stamps);
            path.Add(new Vector2(0f, 100f), stamps);
            path.End(stamps);

            Assert.That(stamps.Count, Is.GreaterThan(100));
            for (int i = 1; i < stamps.Count; i++)
                Assert.That(Vector2.Distance(stamps[i - 1], stamps[i]), Is.LessThanOrEqualTo(spacing + 0.01f));

            Assert.That(Vector2.Distance(stamps[stamps.Count - 1], new Vector2(0f, 100f)), Is.LessThanOrEqualTo(spacing));
        }
    }

    public class StrokeHistoryTests
    {
        private static StrokeBatch Batch(bool start, int points) =>
            new(1, new BrushStyle(DrawTool.Pen, 0, 0), start, false, new CanvasPoint[points]);

        [Test]
        public void Clear_CompactsHistory()
        {
            var history = new StrokeHistory(1000);
            history.TryApply(DrawCommand.Stroke(Batch(true, 10)));
            history.TryApply(DrawCommand.Stroke(Batch(false, 10)));
            Assert.AreEqual(2, history.CommandCount);
            Assert.AreEqual(1, history.StrokeCount);

            history.TryApply(DrawCommand.Clear());
            Assert.AreEqual(0, history.CommandCount);
            Assert.AreEqual(0, history.PointCount);
        }

        [Test]
        public void PointBudget_RefusesOverflow()
        {
            var history = new StrokeHistory(15);
            Assert.IsTrue(history.TryApply(DrawCommand.Stroke(Batch(true, 10))));
            Assert.IsFalse(history.TryApply(DrawCommand.Stroke(Batch(false, 10))));
            Assert.AreEqual(10, history.PointCount);
        }
    }
}
