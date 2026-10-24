using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>One throw: who threw what, and whom it hit (if anyone).</summary>
    public struct SabotageLogEntry
    {
        public int ThrowId;
        /// <summary>Turns since the match started (1 = first turn).</summary>
        public int Turn;
        public double Time;
        public PlayerId Thrower;
        public SabotageKind Kind;
        /// <summary>The player it landed on; invalid when it missed.</summary>
        public PlayerId Target;
        /// <summary>The effect was actually applied (a valid, non-immune target).</summary>
        public bool Applied;
    }

    /// <summary>
    /// Host-only record of every throw this match. Not shown to players yet; kept so a later feature
    /// (e.g. revealing who threw at you) can use it.
    /// </summary>
    public sealed class SabotageLog
    {
        private readonly List<SabotageLogEntry> entries = new();

        public IReadOnlyList<SabotageLogEntry> Entries => entries;

        public void Clear() => entries.Clear();

        public void RecordThrow(int throwId, int turn, double time, PlayerId thrower, SabotageKind kind)
        {
            entries.Add(new SabotageLogEntry { ThrowId = throwId, Turn = turn, Time = time, Thrower = thrower, Kind = kind });
        }

        public void RecordHit(int throwId, PlayerId target, bool applied)
        {
            int index = IndexOf(throwId);
            if (index < 0)
                return;

            SabotageLogEntry entry = entries[index];
            entry.Target = target;
            entry.Applied = applied;
            entries[index] = entry;
        }

        /// <summary>A blast can reach several players: every one after the first gets its own entry for the same throw.</summary>
        public void RecordExtraHit(int throwId, PlayerId target, bool applied)
        {
            int index = IndexOf(throwId);
            if (index < 0)
                return;

            SabotageLogEntry entry = entries[index];
            if (!entry.Target.IsValid)
            {
                RecordHit(throwId, target, applied);
                return;
            }

            entry.Target = target;
            entry.Applied = applied;
            entries.Add(entry);
        }

        public bool TryGet(int throwId, out SabotageLogEntry entry)
        {
            int index = IndexOf(throwId);
            entry = index >= 0 ? entries[index] : default;
            return index >= 0;
        }

        /// <summary>Everyone who landed an effect on <paramref name="target"/> this match, oldest first.</summary>
        public List<PlayerId> AttackersOf(PlayerId target)
        {
            var attackers = new List<PlayerId>();
            foreach (SabotageLogEntry entry in entries)
            {
                if (entry.Applied && entry.Target == target)
                    attackers.Add(entry.Thrower);
            }
            return attackers;
        }

        private int IndexOf(int throwId)
        {
            for (int i = entries.Count - 1; i >= 0; i--)
            {
                if (entries[i].ThrowId == throwId)
                    return i;
            }
            return -1;
        }
    }
}
