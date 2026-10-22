using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// The paint bucket's region finder: a scanline flood fill over canvas pixels that marks every pixel connected to the seed whose
    /// colour is within a tolerance of the seed's, then grows the mask a little so the anti-aliased fringe of the strokes around
    /// the region is covered too (no halo). Pure CPU code on plain arrays, so it is the same on every machine and easy to test.
    /// </summary>
    public static class FloodFiller
    {
        /// <summary>
        /// Fills <paramref name="mask"/> (width x height, 0 or 1) with the region around the seed and returns the number of marked pixels.
        /// <paramref name="mask"/> must be cleared by the caller. Rows run from y = 0 upwards, like the canvas.
        /// </summary>
        public static int ComputeMask(Color32[] pixels, int width, int height, int seedX, int seedY, int tolerance, int growPixels, byte[] mask)
        {
            if (seedX < 0 || seedY < 0 || seedX >= width || seedY >= height)
                return 0;

            Color32 seed = pixels[seedY * width + seedX];
            var stack = new Stack<int>(256);
            stack.Push(seedY * width + seedX);
            int count = 0;

            while (stack.Count > 0)
            {
                int index = stack.Pop();
                int y = index / width;
                int x = index - y * width;
                int rowStart = y * width;
                if (mask[index] != 0 || !Matches(pixels[index], seed, tolerance))
                    continue;

                // Extend the span left and right along this row.
                int left = x;
                while (left > 0 && mask[rowStart + left - 1] == 0 && Matches(pixels[rowStart + left - 1], seed, tolerance))
                    left--;
                int right = x;
                while (right < width - 1 && mask[rowStart + right + 1] == 0 && Matches(pixels[rowStart + right + 1], seed, tolerance))
                    right++;

                for (int i = left; i <= right; i++)
                    mask[rowStart + i] = 1;
                count += right - left + 1;

                // Seed the rows above and below with the start of each run of matching pixels.
                for (int neighbour = -1; neighbour <= 1; neighbour += 2)
                {
                    int ny = y + neighbour;
                    if (ny < 0 || ny >= height)
                        continue;

                    bool inRun = false;
                    int nextRow = ny * width;
                    for (int i = left; i <= right; i++)
                    {
                        bool open = mask[nextRow + i] == 0 && Matches(pixels[nextRow + i], seed, tolerance);
                        if (open && !inRun)
                            stack.Push(nextRow + i);
                        inRun = open;
                    }
                }
            }

            return count == 0 ? 0 : Grow(mask, width, height, growPixels, count);
        }

        /// <summary>Marks the 4-neighbours of marked pixels, <paramref name="passes"/> times. Returns the new marked count.</summary>
        private static int Grow(byte[] mask, int width, int height, int passes, int count)
        {
            for (int pass = 0; pass < passes; pass++)
            {
                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        int index = y * width + x;
                        if (mask[index] != 1)
                            continue;
                        count += Mark(mask, index - 1, x > 0);
                        count += Mark(mask, index + 1, x < width - 1);
                        count += Mark(mask, index - width, y > 0);
                        count += Mark(mask, index + width, y < height - 1);
                    }
                }

                // Newly marked pixels carry 2 during the pass (so they do not grow again); fold them back to 1.
                for (int i = 0; i < mask.Length; i++)
                {
                    if (mask[i] == 2)
                        mask[i] = 1;
                }
            }
            return count;
        }

        private static int Mark(byte[] mask, int index, bool inside)
        {
            if (!inside || mask[index] != 0)
                return 0;
            mask[index] = 2;
            return 1;
        }

        private static bool Matches(Color32 pixel, Color32 seed, int tolerance) =>
            System.Math.Abs(pixel.r - seed.r) <= tolerance && System.Math.Abs(pixel.g - seed.g) <= tolerance && System.Math.Abs(pixel.b - seed.b) <= tolerance;
    }
}
