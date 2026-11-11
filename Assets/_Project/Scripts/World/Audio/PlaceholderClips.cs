using UnityEngine;

namespace Scrubble.World
{
    public enum Sfx
    {
        Throw,
        TomatoPlop,
        ShakeBoom,
        PickUp,
        UiClick,
        CorrectGuess,
        CloseGuess,
        TurnStart,
        TimerTick,
        GameOver,
        BatSwing,
        BatHit,
        BatBreak,
        PoopSplat,
        Cough,
        PoopHit,
        Footstep,
        TomatoHit,
        /// <summary>A neck breaks: two sharp cracks (played for the victim, and in the air around them).</summary>
        NeckCrack,
        /// <summary>A glass flask smashing into a wet splash.</summary>
        PotionSplash,
        /// <summary>A chainsaw revving as it is swung.</summary>
        ChainsawRev,
        /// <summary>The chainsaw biting into someone: a harsher, dropping growl.</summary>
        ChainsawCut,
        /// <summary>A player shrinks or grows back: a quick cartoon "pip" sliding down or up.</summary>
        ShrinkPop
    }

    /// <summary>
    /// Fallback sound effects synthesized in code, used for any <see cref="Sfx"/> without a real clip assigned on the
    /// <see cref="SfxPlayer"/>. Each clip is generated once and cached.
    /// </summary>
    public static class PlaceholderClips
    {
        private const int SampleRate = 44100;
        private static readonly AudioClip[] cache = new AudioClip[System.Enum.GetValues(typeof(Sfx)).Length];

        /// <summary>Interface sounds use the UI volume; everything else the effects volume.</summary>
        public static bool IsInterface(Sfx sfx) => sfx == Sfx.UiClick;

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
            Sfx.UiClick => Build("UiClick", 0.05f, Click),
            Sfx.CorrectGuess => Build("CorrectGuess", 0.5f, (t, d, n) => Notes(t, 0.16f, 880f, 1318.5f)),
            Sfx.CloseGuess => Build("CloseGuess", 0.24f, (t, d, n) => Notes(t, 0.1f, 659.3f, 659.3f)),
            Sfx.TurnStart => Build("TurnStart", 0.5f, (t, d, n) => Notes(t, 0.12f, 523.3f, 659.3f, 784f)),
            Sfx.TimerTick => Build("TimerTick", 0.04f, Tick),
            Sfx.BatSwing => Build("BatSwing", 0.3f, Whoosh),
            Sfx.BatHit => Build("BatHit", 0.35f, Thump),
            Sfx.BatBreak => Build("BatBreak", 0.45f, Crack),
            Sfx.PoopSplat => Build("PoopSplat", 0.4f, Squelch),
            Sfx.Cough => Build("Cough", 0.5f, Cough),
            Sfx.PoopHit => Build("PoopHit", 0.4f, Squelch),
            Sfx.TomatoHit => Build("TomatoHit", 0.32f, Plop),
            Sfx.NeckCrack => Build("NeckCrack", 0.5f, (t, d, n) => Crack(t, d, n) + Crack(Mathf.Max(0f, t - 0.16f), d, n) * (t > 0.16f ? 0.8f : 0f)),
            Sfx.PotionSplash => Build("PotionSplash", 0.5f, (t, d, n) => (Mathf.Sin(2f * Mathf.PI * 2400f * t) * Mathf.Exp(-t * 55f) * 0.4f + Noise(n) * Mathf.Exp(-t * 14f) * 0.5f) * (t < 0.004f ? t / 0.004f : 1f)),
            Sfx.ChainsawRev => Build("ChainsawRev", 0.6f, Rev),
            Sfx.ChainsawCut => Build("ChainsawCut", 0.55f, CutGrowl),
            Sfx.ShrinkPop => Build("ShrinkPop", 0.35f, (t, d, n) => Mathf.Sin(2f * Mathf.PI * (Mathf.Lerp(1100f, 320f, Mathf.Clamp01(t / 0.3f)) * t)) * Mathf.Exp(-t * 7f) * 0.45f),
            Sfx.Footstep => Build("Footstep", 0.09f, (t, d, n) => (Noise(n) * 0.35f + Mathf.Sin(2f * Mathf.PI * 95f * t) * 0.5f) * Mathf.Exp(-t * 45f)),
            _ => Build("GameOver", 1.1f, (t, d, n) => Notes(t, 0.18f, 523.3f, 659.3f, 784f, 1046.5f))
        };

        /// <summary>A small two-stroke engine: a buzzing sawtooth that revs up and chatters (a fast tremolo), with a little rasp.</summary>
        private static float Rev(float t, float duration, System.Random noise)
        {
            float frequency = Mathf.Lerp(70f, 135f, Mathf.Clamp01(t / 0.45f));
            float phase = t * frequency;
            float saw = (phase - Mathf.Floor(phase)) * 2f - 1f;
            float chatter = 0.65f + 0.35f * Mathf.Sin(2f * Mathf.PI * 38f * t);
            float envelope = Mathf.Clamp01(t / 0.05f) * Mathf.Clamp01((duration - t) / 0.12f);
            return (saw * 0.45f + Noise(noise) * 0.12f) * chatter * envelope;
        }

        /// <summary>The saw biting: the engine bogs down (pitch falls) under a burst of grinding noise.</summary>
        private static float CutGrowl(float t, float duration, System.Random noise)
        {
            float frequency = Mathf.Lerp(120f, 55f, Mathf.Clamp01(t / 0.4f));
            float phase = t * frequency;
            float saw = (phase - Mathf.Floor(phase)) * 2f - 1f;
            float envelope = Mathf.Clamp01(t / 0.01f) * Mathf.Exp(-t * 3.2f);
            return (saw * 0.55f + Noise(noise) * 0.45f * Mathf.Exp(-t * 6f)) * envelope;
        }

        private static float Thump(float t, float duration, System.Random noise)
        {
            float frequency = Mathf.Lerp(120f, 45f, Mathf.Clamp01(t / 0.15f));
            return (Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 14f) + Noise(noise) * Mathf.Exp(-t * 50f) * 0.4f) * 0.9f;
        }

        private static float Crack(float t, float duration, System.Random noise) =>
            (Noise(noise) * Mathf.Exp(-t * 18f) * 0.8f + Mathf.Sin(2f * Mathf.PI * 70f * t) * Mathf.Exp(-t * 9f) * 0.5f) * (t < 0.01f ? t / 0.01f : 1f);

        private static float Squelch(float t, float duration, System.Random noise)
        {
            float frequency = Mathf.Lerp(260f, 70f, Mathf.Clamp01(t / 0.25f)) * (1f + 0.25f * Mathf.Sin(t * 60f));
            return (Mathf.Sin(2f * Mathf.PI * frequency * t) * Mathf.Exp(-t * 9f) * 0.7f + Noise(noise) * Mathf.Exp(-t * 20f) * 0.35f);
        }

        /// <summary>Two throaty bursts of filtered-ish noise.</summary>
        private static float Cough(float t, float duration, System.Random noise)
        {
            float burst = Mathf.Max(Burst(t, 0.0f, 0.13f), Burst(t, 0.2f, 0.14f) * 0.8f);
            float rasp = Mathf.Sin(2f * Mathf.PI * 140f * t) * 0.5f + Noise(noise) * 0.6f;
            return rasp * burst * 0.7f;
        }

        private static float Burst(float t, float start, float length)
        {
            float local = (t - start) / length;
            return local < 0f || local > 1f ? 0f : Mathf.Sin(local * Mathf.PI);
        }

        /// <summary>A short melody: each note lasts <paramref name="noteSeconds"/>, the last one rings out.</summary>
        private static float Notes(float t, float noteSeconds, params float[] frequencies)
        {
            int index = Mathf.Min((int)(t / noteSeconds), frequencies.Length - 1);
            float local = t - index * noteSeconds;
            float decay = index == frequencies.Length - 1 ? 5f : 14f;
            float tone = Mathf.Sin(2f * Mathf.PI * frequencies[index] * local) + 0.3f * Mathf.Sin(4f * Mathf.PI * frequencies[index] * local);
            return tone * Mathf.Exp(-local * decay) * 0.3f;
        }

        private static float Click(float t, float duration, System.Random noise) =>
            Mathf.Sin(2f * Mathf.PI * 1800f * t) * Mathf.Exp(-t * 120f) * 0.35f + Noise(noise) * Mathf.Exp(-t * 400f) * 0.15f;

        private static float Tick(float t, float duration, System.Random noise) =>
            Mathf.Sin(2f * Mathf.PI * 1200f * t) * Mathf.Exp(-t * 90f) * 0.35f;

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
