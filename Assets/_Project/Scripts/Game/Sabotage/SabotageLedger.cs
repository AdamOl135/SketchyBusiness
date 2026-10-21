using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>A player's remaining throws, as shown on their HUD.</summary>
    public readonly struct SabotageAmmo
    {
        public readonly int Tomatoes;
        public readonly int ShakeBombs;
        /// <summary>Extra tomatoes picked up from the floor (kept across turns, used after the per-turn ones).</summary>
        public readonly int Carried;
        /// <summary>Clock time when the next throw is allowed.</summary>
        public readonly double CooldownEndsAt;

        public SabotageAmmo(int tomatoes, int shakeBombs, int carried, double cooldownEndsAt)
        {
            Tomatoes = tomatoes;
            ShakeBombs = shakeBombs;
            Carried = carried;
            CooldownEndsAt = cooldownEndsAt;
        }

        public int TotalTomatoes => Tomatoes + Carried;
    }

    /// <summary>
    /// Host-side bookkeeping for sabotage: per-turn ammo, carried pickups, the throw cooldown and shake immunity.
    /// Pure C# with explicit times, so it is unit-testable. Who may throw at whom is decided by <see cref="SabotageReferee"/>.
    /// </summary>
    public sealed class SabotageLedger
    {
        private sealed class Entry
        {
            public int Tomatoes;
            public int ShakeBombs;
            public int Carried;
            public double CooldownEndsAt;
            public double ShakeImmuneUntil;
        }

        private readonly Dictionary<PlayerId, Entry> entries = new();
        private readonly SabotageRules rules;

        public SabotageLedger(SabotageRules rules)
        {
            this.rules = rules;
        }

        public SabotageRules Rules => rules;

        public SabotageAmmo AmmoOf(PlayerId player)
        {
            Entry entry = Get(player);
            return new SabotageAmmo(entry.Tomatoes, entry.ShakeBombs, entry.Carried, entry.CooldownEndsAt);
        }

        /// <summary>New turn: everyone's per-turn throws refill; cooldowns and immunity end. Carried items stay.</summary>
        public void BeginTurn()
        {
            foreach (Entry entry in entries.Values)
            {
                entry.Tomatoes = rules.TomatoesPerTurn;
                entry.ShakeBombs = rules.ShakeBombsPerTurn;
                entry.CooldownEndsAt = 0d;
                entry.ShakeImmuneUntil = 0d;
            }
        }

        /// <summary>New match: carried items are dropped too.</summary>
        public void ResetMatch()
        {
            foreach (Entry entry in entries.Values)
                entry.Carried = 0;
            BeginTurn();
        }

        public void Remove(PlayerId player) => entries.Remove(player);

        public SabotageDenial CanThrow(PlayerId player, SabotageKind kind, double now)
        {
            Entry entry = Get(player);
            if (now < entry.CooldownEndsAt)
                return SabotageDenial.Cooldown;

            bool hasAmmo = kind == SabotageKind.ShakeBomb ? entry.ShakeBombs > 0 : entry.Tomatoes + entry.Carried > 0;
            return hasAmmo ? SabotageDenial.None : SabotageDenial.NoAmmo;
        }

        /// <summary>Spends one throw (per-turn tomatoes before carried ones) and starts the cooldown.</summary>
        public void Consume(PlayerId player, SabotageKind kind, double now)
        {
            Entry entry = Get(player);
            if (kind == SabotageKind.ShakeBomb)
                entry.ShakeBombs--;
            else if (entry.Tomatoes > 0)
                entry.Tomatoes--;
            else
                entry.Carried--;
            entry.CooldownEndsAt = now + rules.ThrowCooldownSeconds;
        }

        public bool CanCarryMore(PlayerId player) => Get(player).Carried < rules.MaxCarried;

        public void AddCarried(PlayerId player)
        {
            Entry entry = Get(player);
            if (entry.Carried < rules.MaxCarried)
                entry.Carried++;
        }

        public bool IsShakeImmune(PlayerId player, double now) => now < Get(player).ShakeImmuneUntil;

        /// <summary>Records a shake: immune while it lasts and for the immunity window after it.</summary>
        public void RegisterShake(PlayerId player, double now, double shakeSeconds)
        {
            Get(player).ShakeImmuneUntil = now + shakeSeconds + rules.ShakeImmunitySeconds;
        }

        private Entry Get(PlayerId player)
        {
            if (!entries.TryGetValue(player, out Entry entry))
            {
                // Players first seen mid-turn (late joiners) start with a full per-turn allowance.
                entry = new Entry { Tomatoes = rules.TomatoesPerTurn, ShakeBombs = rules.ShakeBombsPerTurn };
                entries.Add(player, entry);
            }
            return entry;
        }
    }
}
