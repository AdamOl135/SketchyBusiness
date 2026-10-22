using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>One stink cloud: where, when it started and when it ends (server time).</summary>
    public struct StinkCloud
    {
        public int Id;
        public Vector3 Position;
        public double StartTime;
        public double EndTime;
        /// <summary>Cut short because too many clouds exist (it still fades out until <see cref="EndTime"/>).</summary>
        public bool Fading;
    }

    /// <summary>
    /// The host's list of live stink clouds. A cloud lasts <c>durationSeconds</c>; at most <c>maxClouds</c> stay at
    /// full strength, so a new one past the limit makes the oldest fade out early (<c>earlyFadeSeconds</c>).
    /// Pure logic with explicit times, so it is unit-testable.
    /// </summary>
    public sealed class StinkCloudSet
    {
        private readonly List<StinkCloud> clouds = new();
        private readonly int maxClouds;
        private readonly double durationSeconds;
        private readonly double earlyFadeSeconds;
        private int nextId;

        public StinkCloudSet(int maxClouds, double durationSeconds, double earlyFadeSeconds)
        {
            this.maxClouds = maxClouds > 0 ? maxClouds : 1;
            this.durationSeconds = durationSeconds;
            this.earlyFadeSeconds = earlyFadeSeconds;
        }

        public IReadOnlyList<StinkCloud> Clouds => clouds;

        /// <summary>Starts a cloud. Returns the ids of clouds that were cut short by it (their end time changed).</summary>
        public StinkCloud Add(Vector3 position, double now, List<int> cutShort = null)
        {
            int full = 0;
            foreach (StinkCloud existing in clouds)
            {
                if (!existing.Fading && existing.EndTime > now)
                    full++;
            }

            // Past the limit, the oldest full-strength clouds fade out early to make room.
            for (int i = 0; i < clouds.Count && full >= maxClouds; i++)
            {
                StinkCloud old = clouds[i];
                if (old.Fading || old.EndTime <= now)
                    continue;

                old.Fading = true;
                old.EndTime = System.Math.Min(old.EndTime, now + earlyFadeSeconds);
                clouds[i] = old;
                cutShort?.Add(old.Id);
                full--;
            }

            var cloud = new StinkCloud { Id = ++nextId, Position = position, StartTime = now, EndTime = now + durationSeconds };
            clouds.Add(cloud);
            return cloud;
        }

        /// <summary>Removes clouds that have ended; returns their ids.</summary>
        public List<int> Prune(double now)
        {
            var removed = new List<int>();
            for (int i = clouds.Count - 1; i >= 0; i--)
            {
                if (clouds[i].EndTime > now)
                    continue;
                removed.Add(clouds[i].Id);
                clouds.RemoveAt(i);
            }
            return removed;
        }

        public bool TryGet(int id, out StinkCloud cloud)
        {
            foreach (StinkCloud candidate in clouds)
            {
                if (candidate.Id == id)
                {
                    cloud = candidate;
                    return true;
                }
            }
            cloud = default;
            return false;
        }

        public void Clear() => clouds.Clear();
    }

    /// <summary>The shared maths for stink clouds: how strong one is over time, and how thick the air is at a point.</summary>
    public static class StinkCloudMath
    {
        /// <summary>0 → 1 over <paramref name="fadeIn"/>, flat, then 1 → 0 over the last <paramref name="fadeOut"/> seconds.</summary>
        public static float Intensity(double start, double end, double now, float fadeIn, float fadeOut)
        {
            if (now < start || now >= end)
                return 0f;

            float inPart = fadeIn > 0f ? Mathf.Clamp01((float)(now - start) / fadeIn) : 1f;
            float outPart = fadeOut > 0f ? Mathf.Clamp01((float)(end - now) / fadeOut) : 1f;
            return Mathf.Min(inPart, outPart);
        }

        /// <summary>
        /// 1 deep inside the cloud (a cylinder standing on the ground at <paramref name="cloud"/>), falling to 0 at its
        /// edge. Used for the green tint and the thickened view of someone standing in it.
        /// </summary>
        public static float Density(Vector3 point, Vector3 cloud, float radius, float height)
        {
            if (radius <= 0f || height <= 0f)
                return 0f;

            float vertical = point.y - cloud.y;
            if (vertical < -0.5f || vertical > height)
                return 0f;

            var offset = new Vector2(point.x - cloud.x, point.z - cloud.z);
            float horizontal = 1f - Mathf.Clamp01(offset.magnitude / radius);
            float top = 1f - Mathf.Clamp01((vertical - height * 0.6f) / (height * 0.4f));
            return Mathf.SmoothStep(0f, 1f, horizontal) * top;
        }
    }
}
