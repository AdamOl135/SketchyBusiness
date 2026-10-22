using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// Placeholder splat and vignette textures generated in code (white with alpha, tinted by the Image), so the
    /// effects work before the art pass supplies real sprites.
    /// </summary>
    public static class SplatSprites
    {
        /// <summary>A lumpy blob with droplets around it and a couple of drips running down.</summary>
        public static Sprite CreateSplat(int seed, int size = 256)
        {
            var random = new System.Random(seed);
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Splat" + seed };
            var pixels = new Color32[size * size];

            // Blob outline: a circle wobbled by a few random harmonics.
            const int harmonics = 5;
            var amplitude = new float[harmonics];
            var phase = new float[harmonics];
            for (int h = 0; h < harmonics; h++)
            {
                amplitude[h] = (float)random.NextDouble() * 0.12f / (h + 1);
                phase[h] = (float)random.NextDouble() * Mathf.PI * 2f;
            }

            int dropletCount = 6 + random.Next(6);
            var droplets = new Vector3[dropletCount];
            for (int d = 0; d < dropletCount; d++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = 0.34f + (float)random.NextDouble() * 0.12f;
                droplets[d] = new Vector3(0.5f + Mathf.Cos(angle) * distance, 0.5f + Mathf.Sin(angle) * distance,
                    0.015f + (float)random.NextDouble() * 0.035f);
            }

            int dripCount = 1 + random.Next(3);
            var drips = new Vector3[dripCount];
            for (int d = 0; d < dripCount; d++)
                drips[d] = new Vector3(0.38f + (float)random.NextDouble() * 0.24f, 0.08f + (float)random.NextDouble() * 0.18f, 0.02f + (float)random.NextDouble() * 0.015f);

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float u = (x + 0.5f) / size;
                    float v = (y + 0.5f) / size;
                    float dx = u - 0.5f;
                    float dy = v - 0.5f;
                    float radius = 0.27f;
                    float angle = Mathf.Atan2(dy, dx);
                    for (int h = 0; h < harmonics; h++)
                        radius += amplitude[h] * Mathf.Sin(angle * (h + 2) + phase[h]);

                    float distance = Mathf.Sqrt(dx * dx + dy * dy);
                    float alpha = Edge(radius - distance);

                    foreach (Vector3 droplet in droplets)
                        alpha = Mathf.Max(alpha, Edge(droplet.z - Vector2.Distance(new Vector2(u, v), new Vector2(droplet.x, droplet.y))));

                    // Drips: thin streaks from the blob down to a rounded tip.
                    foreach (Vector3 drip in drips)
                    {
                        if (v < drip.y || v > 0.5f)
                            continue;
                        float streak = Edge(drip.z - Mathf.Abs(u - drip.x));
                        float tip = Edge(drip.z * 1.4f - Vector2.Distance(new Vector2(u, v), new Vector2(drip.x, drip.y)));
                        alpha = Mathf.Max(alpha, Mathf.Max(streak, tip));
                    }

                    // Slightly see-through in the middle, like a wet smear.
                    float centre = Mathf.Clamp01(distance / 0.3f);
                    alpha *= Mathf.Lerp(0.8f, 1f, centre);
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }

            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>An eyelid: solid black that feathers to transparent along its lower edge (flip it for the bottom lid).</summary>
        public static Sprite CreateLid(int height = 64)
        {
            var texture = new Texture2D(4, height, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Lid" };
            var pixels = new Color32[4 * height];
            for (int y = 0; y < height; y++)
            {
                // y = 0 is the outer (screen) edge: solid; the inner edge feathers out over the last third.
                float t = y / (height - 1f);
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.66f, 1f, t));
                for (int x = 0; x < 4; x++)
                    pixels[y * 4 + x] = new Color32(0, 0, 0, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, 4, height), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>A soft edge for a half-screen mask: solid at the left (x = 0), fading to clear at the right.</summary>
        public static Sprite CreateHalfEdge(int width = 64)
        {
            var texture = new Texture2D(width, 4, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Half Edge" };
            var pixels = new Color32[width * 4];
            for (int x = 0; x < width; x++)
            {
                float alpha = 1f - Mathf.SmoothStep(0f, 1f, x / (width - 1f));
                for (int y = 0; y < 4; y++)
                    pixels[y * width + x] = new Color32(0, 0, 0, (byte)(alpha * 255f));
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, width, 4), new Vector2(0.5f, 0.5f), 100f, 0, SpriteMeshType.FullRect);
        }

        /// <summary>Transparent centre fading to opaque edges.</summary>
        public static Sprite CreateVignette(int size = 128)
        {
            var texture = new Texture2D(size, size, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, name = "Vignette" };
            var pixels = new Color32[size * size];
            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x + 0.5f) / size - 0.5f;
                    float dy = (y + 0.5f) / size - 0.5f;
                    float distance = Mathf.Sqrt(dx * dx + dy * dy) / 0.7071f;
                    float alpha = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.45f, 1f, distance));
                    pixels[y * size + x] = new Color32(255, 255, 255, (byte)(alpha * 255f));
                }
            }
            texture.SetPixels32(pixels);
            texture.Apply(false, true);
            return Sprite.Create(texture, new Rect(0, 0, size, size), new Vector2(0.5f, 0.5f));
        }

        /// <summary>Anti-aliased edge: 1 inside, 0 outside, soft over about a pixel and a half.</summary>
        private static float Edge(float signedDistance) => Mathf.Clamp01(signedDistance * 160f + 0.5f);
    }
}
