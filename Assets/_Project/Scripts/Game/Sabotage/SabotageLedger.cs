using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>A player's remaining throws and bat, as shown on their HUD.</summary>
    public readonly struct SabotageAmmo
    {
        public readonly int Tomatoes;
        public readonly int ShakeBombs;
        /// <summary>Extra tomatoes picked up from the floor (kept across turns, used after the per-turn ones).</summary>
        public readonly int Carried;
        /// <summary>Clock time when the next throw is allowed.</summary>
        public readonly double CooldownEndsAt;
        public readonly int Poop;
        /// <summary>Extra poop picked up from the floor (used after the per-turn ones).</summary>
        public readonly int CarriedPoop;
        /// <summary>Hits left on the bat this player holds; 0 = no bat.</summary>
        public readonly int BatHitsLeft;
        /// <summary>Clock time when the next bat swing is allowed.</summary>
        public readonly double BatCooldownEndsAt;

        public SabotageAmmo(int tomatoes, int shakeBombs, int carried, double cooldownEndsAt, int poop = 0, int carriedPoop = 0,
            int batHitsLeft = 0, double batCooldownEndsAt = 0d)
        {
            Tomatoes = tomatoes;
            ShakeBombs = shakeBombs;
            Carried = carried;
            CooldownEndsAt = cooldownEndsAt;
            Poop = poop;
            CarriedPoop = carriedPoop;
            BatHitsLeft = batHitsLeft;
            BatCooldownEndsAt = batCooldownEndsAt;
        }

        public int TotalTomatoes => Tomatoes + Carried;
        public int TotalPoop => Poop + CarriedPoop;
        public bool HasBat => BatHitsLeft > 0;
    }

    /// <summary>
    /// Host-side bookkeeping for sabotage: per-turn ammo, carried pickups, the throw and swing cooldowns and the
    /// shake / bat immunity windows. Pure C# with explicit times, so it is unit-testable. Who may use what on whom is
    /// decided by <see cref="SabotageReferee"/>.
    /// </summary>
    public sealed class SabotageLedger
    {
        private sealed class Entry
        {
            public int Tomatoes;
            public int ShakeBombs;
            public int Poop;
            public int Carried;
            public int CarriedPoop;
            public double CooldownEndsAt;
            public double BatCooldownEndsAt;
            public double ShakeImmuneUntil;
            public double BatImmuneUntil;
        }

        private readonly Dictionary<PlayerId, Entry> entries = new();
        private readonly SabotageRules rules;

        public SabotageLedger(SabotageRules rules)
        {
            this.rules = rules;
        }

        public SabotageRules Rules => rules;

        /// <summary>Throw ammo and cooldowns (the bat fields come from <see cref="SabotageReferee.AmmoOf"/>).</summary>
        public SabotageAmmo AmmoOf(PlayerId player)
        {
            Entry entry = Get(player);
            return new SabotageAmmo(entry.Tomatoes, entry.ShakeBombs, entry.Carried, entry.CooldownEndsAt, entry.Poop, entry.CarriedPoop,
                0, entry.BatCooldownEndsAt);
        }

        /// <summary>New turn: everyone's per-turn throws refill; cooldowns and immunity end. Carried items stay.</summary>
        public void BeginTurn()
        {
            foreach (Entry entry in entries.Values)
                Refill(entry);
        }

        /// <summary>New match: carried items are dropped too.</summary>
        public void ResetMatch()
        {
            foreach (Entry entry in entries.Values)
            {
                entry.Carried = 0;
                entry.CarriedPoop = 0;
            }
            BeginTurn();
        }

        public void Remove(PlayerId player) => entries.Remove(player);

        public SabotageDenial CanThrow(PlayerId player, SabotageKind kind, double now)
        {
            Entry entry = Get(player);
            if (now < entry.CooldownEndsAt)
                return SabotageDenial.Cooldown;

            bool hasAmmo = kind switch
            {
                SabotageKind.ShakeBomb => entry.ShakeBombs > 0,
                SabotageKind.Poop => entry.Poop + entry.CarriedPoop > 0,
                _ => entry.Tomatoes + entry.Carried > 0
            };
            return hasAmmo ? SabotageDenial.None : SabotageDenial.NoAmmo;
        }

        /// <summary>Spends one throw (per-turn ammo before carried) and starts the throw cooldown.</summary>
        public void Consume(PlayerId player, SabotageKind kind, double now)
        {
            Entry entry = Get(player);
            switch (kind)
            {
                case SabotageKind.ShakeBomb:
                    entry.ShakeBombs--;
                    break;
                case SabotageKind.Poop:
                    if (entry.Poop > 0)
                        entry.Poop--;
                    else
                        entry.CarriedPoop--;
                    break;
                default:
                    if (entry.Tomatoes > 0)
                        entry.Tomatoes--;
                    else
                        entry.Carried--;
                    break;
            }
            entry.CooldownEndsAt = now + rules.ThrowCooldownSeconds;
        }

        public bool CanCarryMore(PlayerId player) => Get(player).Carried < rules.MaxCarried;

        public void AddCarried(PlayerId player)
        {
            Entry entry = Get(player);
            if (entry.Carried < rules.MaxCarried)
                entry.Carried++;
        }

        public bool CanCarryMorePoop(PlayerId player) => Get(player).CarriedPoop < rules.MaxCarriedPoop;

        public void AddCarriedPoop(PlayerId player)
        {
            Entry entry = Get(player);
            if (entry.CarriedPoop < rules.MaxCarriedPoop)
                entry.CarriedPoop++;
        }

        public bool IsShakeImmune(PlayerId player, double now) => now < Get(player).ShakeImmuneUntil;

        /// <summary>Records a shake: immune while it lasts and for the immunity window after it.</summary>
        public void RegisterShake(PlayerId player, double now, double shakeSeconds)
        {
            Get(player).ShakeImmuneUntil = now + shakeSeconds + rules.ShakeImmunitySeconds;
        }

        // ---------- Bat ----------

        public bool CanSwing(PlayerId player, double now) => now >= Get(player).BatCooldownEndsAt;

        public void ConsumeSwing(PlayerId player, double now) => Get(player).BatCooldownEndsAt = now + rules.BatCooldownSeconds;

        public bool IsBatImmune(PlayerId player, double now) => now < Get(player).BatImmuneUntil;

        /// <summary>A bat hit: the victim is out of control for the tumble, then immune to the bat for a while longer.</summary>
        public void RegisterBatHit(PlayerId player, double now)
        {
            Get(player).BatImmuneUntil = now + rules.TumbleSeconds + rules.BatImmunityExtraSeconds;
        }

        private void Refill(Entry entry)
        {
            entry.Tomatoes = rules.TomatoesPerTurn;
            entry.ShakeBombs = rules.ShakeBombsPerTurn;
            entry.Poop = rules.PoopPerTurn;
            entry.CooldownEndsAt = 0d;
            entry.BatCooldownEndsAt = 0d;
            entry.ShakeImmuneUntil = 0d;
            entry.BatImmuneUntil = 0d;
        }

        private Entry Get(PlayerId player)
        {
            if (!entries.TryGetValue(player, out Entry entry))
            {
                // Players first seen mid-turn (late joiners) start with a full per-turn allowance.
                entry = new Entry();
                Refill(entry);
                entries.Add(player, entry);
            }
            return entry;
        }
    }
}
