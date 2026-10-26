using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.Drawing;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>
    /// Why the drawer keeps every mouse position of a frame: the same fast circle drawn from a few points (one per frame at a low frame
    /// rate) strays far from the circle, drawn from many points (what the mouse reports between frames) it follows it.
    /// </summary>
    public class FastStrokeTests
    {
        private static float MaxDeviation(int pointsPerCircle)
        {
            const float radius = 200f;
            var centre = new Vector2(400f, 300f);
            Vector2 At(int i) => centre + new Vector2(Mathf.Cos(i * 2f * Mathf.PI / pointsPerCircle), Mathf.Sin(i * 2f * Mathf.PI / pointsPerCircle)) * radius;

            var path = new StrokePath();
            var stamps = new List<Vector2>();
            path.Begin(At(0), 1f, true, 3f, stamps);
            for (int i = 1; i <= pointsPerCircle; i++)
                path.Add(At(i), stamps);
            path.End(stamps);

            float worst = 0f;
            foreach (Vector2 stamp in stamps)
                worst = Mathf.Max(worst, Mathf.Abs(Vector2.Distance(stamp, centre) - radius));
            return worst;
        }

        [Test]
        public void ManyPointsKeepAFastCircleRound()
        {
            Assert.Less(MaxDeviation(80), 1.5f, "A circle from 80 points stays within 1.5 px of the ideal one.");
        }

        [Test]
        public void FewPointsDistortAFastCircleMuchMore()
        {
            Assert.Greater(MaxDeviation(10), MaxDeviation(80) * 3f);
        }
    }
}
