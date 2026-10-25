using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Drawing;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>The handwriting used by the title screen: the stroke font and the pen that writes it at a steady speed.</summary>
    public class StrokeWriterTests
    {
        private static List<List<Vector2>> TwoLines() => new()
        {
            new List<Vector2> { new(0f, 0f), new(10f, 0f) },
            new List<Vector2> { new(0f, 5f), new(0f, 15f) }
        };

        [Test]
        public void TheTotalLengthIsTheStrokesPlusThePenLifts()
        {
            var writer = new StrokeWriter(TwoLines(), spacing: 1f, penLiftLength: 3f);
            Assert.AreEqual(10f + 3f + 10f, writer.TotalLength, 1e-4f);
        }

        [Test]
        public void PointsComeEvenlySpacedAndOnlyOnce()
        {
            var writer = new StrokeWriter(TwoLines(), spacing: 2f, penLiftLength: 0f);
            var points = new List<Vector2>();
            writer.Advance(4f, points);
            CollectionAssert.AreEqual(new[] { new Vector2(0f, 0f), new Vector2(2f, 0f), new Vector2(4f, 0f) }, points);

            points.Clear();
            writer.Advance(4f, points);
            Assert.IsEmpty(points, "Nothing new without moving on.");

            writer.Advance(6f, points);
            CollectionAssert.AreEqual(new[] { new Vector2(6f, 0f) }, points);
        }

        [Test]
        public void SmallStepsGiveTheSamePointsAsOneBigStep()
        {
            var one = new List<Vector2>();
            new StrokeWriter(TwoLines(), 1.5f, 2f).Advance(1000f, one);

            var writer = new StrokeWriter(TwoLines(), 1.5f, 2f);
            var steps = new List<Vector2>();
            for (float d = 0f; d <= writer.TotalLength + 1f; d += 0.37f)
                writer.Advance(d, steps);

            CollectionAssert.AreEqual(one, steps);
        }

        [Test]
        public void ThePenLiftDrawsNothingAndTheSecondStrokeStartsAfterIt()
        {
            var writer = new StrokeWriter(TwoLines(), 5f, 4f);
            var points = new List<Vector2>();
            writer.Advance(12f, points); // Past the first stroke (10) and into the lift (4).
            Assert.AreEqual(new Vector2(10f, 0f), points[points.Count - 1], "The first stroke's end is inked.");
            Assert.IsFalse(writer.Finished);

            points.Clear();
            writer.Advance(14.5f, points); // The second stroke starts at 14.
            Assert.AreEqual(new Vector2(0f, 5f), points[0]);
        }

        [Test]
        public void ItFinishesAndCanBeRestarted()
        {
            var writer = new StrokeWriter(TwoLines(), 1f, 1f);
            var points = new List<Vector2>();
            writer.Advance(writer.TotalLength + 50f, points);
            Assert.IsTrue(writer.Finished);
            Assert.AreEqual(new Vector2(0f, 15f), points[points.Count - 1], "The very end is inked.");

            writer.Reset();
            Assert.IsFalse(writer.Finished);
            points.Clear();
            writer.Advance(1f, points);
            Assert.AreEqual(new Vector2(0f, 0f), points[0], "Writing starts over from the first point.");
        }

        [Test]
        public void WelcomeIsLaidOutWithinTheWidthAndCentred()
        {
            var center = new Vector2(640f, 480f);
            List<List<Vector2>> strokes = StrokeFont.Layout("Welcome!", center, 1000f);
            Assert.GreaterOrEqual(strokes.Count, 9, "W, e, l, c, o, m, e and the two parts of the exclamation mark.");

            float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
            foreach (List<Vector2> stroke in strokes)
            {
                foreach (Vector2 point in stroke)
                {
                    minX = Mathf.Min(minX, point.x);
                    maxX = Mathf.Max(maxX, point.x);
                    minY = Mathf.Min(minY, point.y);
                    maxY = Mathf.Max(maxY, point.y);
                }
            }
            // The layout is by advance widths, so the inked width is a little under the asked width (side gaps of the first and last letters).
            Assert.AreEqual(1000f, maxX - minX, 25f);
            Assert.AreEqual(center.x, (minX + maxX) * 0.5f, 25f);
            Assert.AreEqual(center.y, (minY + maxY) * 0.5f, 25f);
            Assert.Less(maxY - minY, 400f, "Letters, not a poster: about a fifth of the width high.");
        }

        [Test]
        public void LettersAreWrittenLeftToRightAndUnknownCharactersAreSkipped()
        {
            List<List<Vector2>> strokes = StrokeFont.Layout("W?e", Vector2.zero, 100f);
            Assert.Less(strokes[0][0].x, strokes[strokes.Count - 1][0].x);
            Assert.IsEmpty(StrokeFont.Layout("???", Vector2.zero, 100f));
        }
    }
}
