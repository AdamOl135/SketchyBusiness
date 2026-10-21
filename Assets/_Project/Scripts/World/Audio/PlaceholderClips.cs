using UnityEngine;

namespace Scrubble.World
{
    public enum Sfx
    {
        Throw,
        TomatoPlop,
        ShakeBoom,
        PickUp,
        Wipe
    }

    /// <summary>
    /// Placeholder sound effects synthesized in code (no audio files yet). The audio pass replaces these with real
    /// clips assigned in the inspector; until then each clip is generated once and cached.
    /// </summary>
    public static class PlaceholderClips
    {
        private const int SampleRate = 44100;
        private static readonly AudioClip[] cache = new AudioClip[5];

        public static AudioClip Get(Sfx sfx)
        {
            int index = (int)sfx;
            if (cache[index] == null)
                cache[index] = Create(sfx);
            return cache[index];
        }

        private static AudioClip Create(Sfx sfx) => sfx switch
        {
            Sfx.Throw => Build("Throw", 0.22f, Whoosh),
            Sfx.TomatoPlop => Build("TomatoPlop", 0.32f, Plop),
            Sfx.ShakeBoom => Build("ShakeBoom", 0.6f, Boom),
            Sfx.PickUp => Build("PickUp", 0.18f, Blip),
            _ => Build("Wipe", 0.16f, Squish)
        };

        private delegate float Generator(float time, float duration, System.Random noise);

        private static AudioClip Build(string name, float duration, Generator generator)
        {
            int length = Mathf.CeilToInt(duration * SampleRate);
            var samples = new float[length];
            var noise = new System.Random(name.GetHashCode());
            for (int i = 0; i < length; i++)
                samples[i] = Mathf.Clamp(generator(i / (float)SampleRate, duration, noise), -1f, 1f);

            var clip = AudioClip.Create("Placeholder_" + name, length, 1, SampleRate, false);
            clip.SetData(samples, 0);
            return clip;
        }

        private static float Noise(System.Random noise) => (float)noise.NextDouble() * 2f - 1f;

        /// <summary>Wet "plop": a quick downward pitch sweep plus a short noise splash.</summary>
        private static float Plop(float t, float duration, System.Random noise)
        {
            float frequency = Mathf.Lerp(420f, 90f, Mathf.Clamp01(t / 0.12f));
            float tone = Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 18f);
            float splash = Noise(noise) * Mathf.Exp(-t * 35f) * 0.5f;
            return (tone + splash) * 0.9f;
        }

        private static float Whoosh(float t, float duration, System.Random noise)
        {
            float envelope = Mathf.Sin(Mathf.PI * t / duration);
            return Noise(noise) * envelope * 0.25f;
        }

        private static float Boom(float t, float duration, System.Random noise)
        {
            float frequency = Mathf.Lerp(110f, 40f, t / duration);
            float tone = Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 6f);
            float rumble = Noise(noise) * Mathf.Exp(-t * 10f) * 0.35f;
            return tone + rumble;
        }

        private static float Blip(float t, float duration, System.Random noise)
        {
            float frequency = t < duration * 0.5f ? 660f : 990f;
            return Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 8f) * 0.4f;
        }

        private static float Squish(float t, float duration, System.Random noise)
        {
            float envelope = Mathf.Sin(Mathf.PI * t / duration);
            return Noise(noise) * envelope * Mathf.Abs(Mathf.Sin(2f * Mathf.PI * 30f * t)) * 0.35f;
        }
    }
}
