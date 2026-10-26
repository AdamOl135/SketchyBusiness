using System;
using System.Collections.Generic;

namespace Scrubble.Game
{
    /// <summary>
    /// When items appear on the map and when they go: nothing until <see cref="Start"/> (the first correct guess of a turn), then a burst of items back to back (one per step), then one new item
    /// every interval, picked at random among the free slots by weight. Items nobody takes vanish after the lifetime, and at the cap the
    /// oldest makes room. Pure maths on slot numbers with explicit times; the network layer decides where an item goes and shows it.
    /// </summary>
    public sealed class PickupTrickle
    {
        private readonly float[] weights;
        private readonly double[] spawnedAt;
        private readonly bool[] onMap;
        private readonly bool[] lasting;
        private readonly bool[] blocked;
        private readonly double interval;
        private readonly double lifetime;
        private readonly int cap;
        private readonly Random random;
        private readonly int startBurst;
        private int burstRemaining;
        private double nextSpawn;

        public PickupTrickle(IReadOnlyList<float> slotWeights, double intervalSeconds, double lifetimeSeconds, int cap, Random random, int startBurst = 1)
        {
            int count = slotWeights.Count;
            weights = new float[count];
            for (int i = 0; i < count; i++)
                weights[i] = slotWeights[i];
            spawnedAt = new double[count];
            onMap = new bool[count];
            lasting = new bool[count];
            blocked = new bool[count];
            interval = intervalSeconds;
            lifetime = lifetimeSeconds;
            this.cap = cap;
            this.random = random;
            this.startBurst = Math.Max(1, startBurst);
        }

        /// <summary>The trickle is running (someone has guessed this turn).</summary>
        public bool Active { get; private set; }

        public int OnMapCount
        {
            get
            {
                int count = 0;
                foreach (bool on in onMap)
                    count += on ? 1 : 0;
                return count;
            }
        }

        public bool IsOnMap(int slot) => onMap[slot];

        /// <summary>Time at which the item in the slot disappears (0 = it stays: nothing there, or put down by a player).</summary>
        public double ExpiresAt(int slot) => onMap[slot] && !lasting[slot] ? spawnedAt[slot] + lifetime : 0d;

        /// <summary>Starts the flow: the burst of first items comes at once (one per step), then one every interval.</summary>
        public void Start(double now)
        {
            if (Active)
                return;
            Active = true;
            burstRemaining = startBurst;
            nextSpawn = now;
        }

        /// <summary>Ends the flow and takes everything off the map (a turn ended or began).</summary>
        public void Stop()
        {
            Active = false;
            Array.Clear(onMap, 0, onMap.Length);
            Array.Clear(lasting, 0, lasting.Length);
        }

        /// <summary>A player took the item, or placing it failed: the slot is free again.</summary>
        public void Free(int slot)
        {
            onMap[slot] = false;
            lasting[slot] = false;
        }

        /// <summary>An item a player put down (the bat): on the map, and it stays until taken or the turn ends.</summary>
        public void PlaceLasting(int slot)
        {
            onMap[slot] = true;
            lasting[slot] = true;
        }

        /// <summary>A slot that must not be filled right now (the bat while someone holds it).</summary>
        public void SetBlocked(int slot, bool value) => blocked[slot] = value;

        /// <summary>
        /// Advances time. Slots whose item vanished (timed out, or the oldest evicted at the cap) are added to <paramref name="vanished"/>.
        /// Returns the slot that gets a new item now, or -1 (the caller places it and calls <see cref="Free"/> if that fails).
        /// </summary>
        public int Step(double now, List<int> vanished)
        {
            if (!Active)
                return -1;

            for (int i = 0; i < onMap.Length; i++)
            {
                if (onMap[i] && !lasting[i] && now - spawnedAt[i] >= lifetime)
                {
                    Free(i);
                    vanished.Add(i);
                }
            }

            if (now < nextSpawn)
                return -1;

            // During the start burst the next item follows on the very next step; after it, one per interval.
            if (burstRemaining > 0)
                burstRemaining--;
            nextSpawn = burstRemaining > 0 ? now : now + interval;

            if (OnMapCount >= cap)
            {
                int oldest = -1;
                for (int i = 0; i < onMap.Length; i++)
                {
                    if (onMap[i] && !lasting[i] && (oldest < 0 || spawnedAt[i] < spawnedAt[oldest]))
                        oldest = i;
                }
                if (oldest < 0)
                    return -1;
                Free(oldest);
                vanished.Add(oldest);
            }

            float total = 0f;
            for (int i = 0; i < weights.Length; i++)
                total += IsCandidate(i) ? weights[i] : 0f;
            if (total <= 0f)
                return -1;

            float pick = (float)random.NextDouble() * total;
            int chosen = -1;
            for (int i = 0; i < weights.Length; i++)
            {
                if (!IsCandidate(i))
                    continue;
                chosen = i;
                pick -= weights[i];
                if (pick <= 0f)
                    break;
            }

            onMap[chosen] = true;
            lasting[chosen] = false;
            spawnedAt[chosen] = now;
            return chosen;
        }

        private bool IsCandidate(int slot) => !onMap[slot] && !blocked[slot] && weights[slot] > 0f;
    }
}
