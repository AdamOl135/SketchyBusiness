using NUnit.Framework;
using Scrubble.Drawing;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>The paint bucket: region finding, the grown edge, and the fill commands in the history.</summary>
    public sealed class PaintBucketTests
    {
        private const int Width = 20;
        private const int Height = 10;

        private static Color32[] White()
        {
            var pixels = new Color32[Width * Height];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = new Color32(255, 255, 255, 255);
            return pixels;
        }

        /// <summary>A black vertical wall at column x.</summary>
        private static void Wall(Color32[] pixels, int x)
        {
            for (int y = 0; y < Height; y++)
                pixels[y * Width + x] = new Color32(0, 0, 0, 255);
        }

        [Test]
        public void Fill_OnEmptyCanvas_CoversEverything()
        {
            var mask = new byte[Width * Height];
            int count = FloodFiller.ComputeMask(White(), Width, Height, 3, 4, 40, 0, mask);
            Assert.AreEqual(Width * Height, count);
        }

        [Test]
        public void Fill_StopsAtAWall_AndOnlyFillsItsSide()
        {
            Color32[] pixels = White();
            Wall(pixels, 10);
            var mask = new byte[Width * Height];

            int count = FloodFiller.ComputeMask(pixels, Width, Height, 2, 5, 40, 0, mask);

            Assert.AreEqual(10 * Height, count, "Columns 0-9 only.");
            Assert.AreEqual(1, mask[5 * Width + 9]);
            Assert.AreEqual(0, mask[5 * Width + 10], "The wall itself is not filled.");
            Assert.AreEqual(0, mask[5 * Width + 15], "The far side is not reached.");
        }

        [Test]
        public void Fill_WithAGapInTheWall_LeaksThroughIt()
        {
            Color32[] pixels = White();
            Wall(pixels, 10);
            pixels[3 * Width + 10] = new Color32(255, 255, 255, 255);
            var mask = new byte[Width * Height];

            int count = FloodFiller.ComputeMask(pixels, Width, Height, 2, 5, 40, 0, mask);

            Assert.AreEqual(Width * Height - Height + 1, count);
        }

        [Test]
        public void Fill_TolerantOfNearColours_ButNotOfDistinctOnes()
        {
            Color32[] pixels = White();
            pixels[0] = new Color32(235, 235, 235, 255); // Within tolerance (antialiasing fringe).
            pixels[1] = new Color32(120, 120, 120, 255); // Clearly different.
            var mask = new byte[Width * Height];

            FloodFiller.ComputeMask(pixels, Width, Height, 5, 5, 40, 0, mask);

            Assert.AreEqual(1, mask[0]);
            Assert.AreEqual(0, mask[1]);
        }

        [Test]
        public void Fill_GrowsUnderTheWall_ByTheRequestedPixels()
        {
            Color32[] pixels = White();
            Wall(pixels, 10);
            var mask = new byte[Width * Height];

            FloodFiller.ComputeMask(pixels, Width, Height, 2, 5, 40, 2, mask);

            Assert.AreEqual(1, mask[5 * Width + 10], "One pixel under the wall.");
            Assert.AreEqual(1, mask[5 * Width + 11], "Two pixels under the wall.");
            Assert.AreEqual(0, mask[5 * Width + 12], "No further.");
        }

        [Test]
        public void Fill_SeedOutsideTheCanvas_DoesNothing()
        {
            var mask = new byte[Width * Height];
            Assert.AreEqual(0, FloodFiller.ComputeMask(White(), Width, Height, -1, 0, 40, 0, mask));
            Assert.AreEqual(0, FloodFiller.ComputeMask(White(), Width, Height, 0, Height, 40, 0, mask));
        }

        [Test]
        public void History_KeepsFills_CapsThemAndClearResetsThem()
        {
            var history = new StrokeHistory(1000);
            for (int i = 0; i < StrokeHistory.MaxFills; i++)
                Assert.IsTrue(history.TryApply(DrawCommand.Fill(new CanvasPoint(100, 200), 3)));

            Assert.IsFalse(history.TryApply(DrawCommand.Fill(new CanvasPoint(1, 1), 0)), "Past the cap.");
            Assert.AreEqual(StrokeHistory.MaxFills, history.FillCount);

            history.TryApply(DrawCommand.Clear());
            Assert.AreEqual(0, history.CommandCount);
            Assert.IsTrue(history.TryApply(DrawCommand.Fill(new CanvasPoint(1, 1), 0)));
        }

        [Test]
        public void FillCommand_CarriesItsPointAndColour()
        {
            DrawCommand command = DrawCommand.Fill(new CanvasPoint(1234, 4321), 7);
            Assert.AreEqual(DrawCommandType.Fill, command.Type);
            Assert.AreEqual(1234, command.FillPoint.X);
            Assert.AreEqual(4321, command.FillPoint.Y);
            Assert.AreEqual(7, command.FillColorIndex);
        }
    }
}
