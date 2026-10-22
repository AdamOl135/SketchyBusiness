using System.Collections.Generic;

namespace Scrubble.Game
{
    /// <summary>
    /// The splats on a victim's screen, as amounts from 1 (fresh) to 0 (gone). Each splat drips away on its own
    /// (tomato: about 10 s, poop: a bit slower); every wipe press takes a fixed chunk off all of them, so mashing the
    /// wipe button clears the screen faster. The UI draws one image per splat from these amounts.
    /// </summary>
    public sealed class SplatModel
    {
        public struct Splat
        {
            public int Id;
            /// <summary>1 = fresh, 0 = gone.</summary>
            public float Amount;
            /// <summary>What it is, so the UI can colour it (0 = tomato, 1 = poop).</summary>
            public int Kind;
            /// <summary>Amount lost per second by dripping.</summary>
            public float DripPerSecond;
        }

        private readonly List<Splat> splats = new();
        private readonly float defaultDripSeconds;
        private readonly float wipePerPress;
        private readonly int maxSplats;
        private int nextId;

        public SplatModel(float dripSeconds, float wipePerPress, int maxSplats)
        {
            defaultDripSeconds = dripSeconds > 0f ? dripSeconds : 1f;
            this.wipePerPress = wipePerPress;
            this.maxSplats = maxSplats > 0 ? maxSplats : 1;
        }

        public IReadOnlyList<Splat> Splats => splats;
        public bool IsEmpty => splats.Count == 0;

        /// <summary>Total of all amounts (roughly "how many fresh splats' worth" are on screen).</summary>
        public float Coverage
        {
            get
            {
                float total = 0f;
                foreach (Splat splat in splats)
                    total += splat.Amount;
                return total;
            }
        }

        /// <summary>Adds a fresh splat and returns its id. Past the cap, the oldest one is dropped.</summary>
        public int Add(int kind = 0, float dripSeconds = 0f)
        {
            if (splats.Count >= maxSplats)
                splats.RemoveAt(0);
            float seconds = dripSeconds > 0f ? dripSeconds : defaultDripSeconds;
            splats.Add(new Splat { Id = ++nextId, Amount = 1f, Kind = kind, DripPerSecond = 1f / seconds });
            return nextId;
        }

        public void Tick(float deltaSeconds)
        {
            for (int i = splats.Count - 1; i >= 0; i--)
                Reduce(i, deltaSeconds * splats[i].DripPerSecond);
        }

        public void Wipe()
        {
            for (int i = splats.Count - 1; i >= 0; i--)
                Reduce(i, wipePerPress);
        }

        public void Clear() => splats.Clear();

        private void Reduce(int index, float amount)
        {
            Splat splat = splats[index];
            splat.Amount -= amount;
            if (splat.Amount <= 0.001f) // Float leftovers from repeated wipes count as gone.
                splats.RemoveAt(index);
            else
                splats[index] = splat;
        }
    }
}
