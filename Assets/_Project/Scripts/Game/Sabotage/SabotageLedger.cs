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
        /// <summary>Shake bombs picked up from the floor (kept across turns).</summary>
        public readonly int CarriedBombs;
        public readonly int Needles;
        public readonly int Serum;
        /// <summary>The serum has been drunk: big arms, may grab a player, until one throw or the end of the turn.</summary>
        public readonly bool SerumActive;
        /// <summary>Holding a player overhead right now.</summary>
        public readonly bool Carrying;
        /// <summary>0 = both eyes, 1 = left eye blacked out, 2 = right eye (a needle hit, until the turn ends).</summary>
        public readonly byte BlindEye;
        /// <summary>Neck bombs picked up from the floor.</summary>
        public readonly int NeckBombs;
        /// <summary>Confusion potions picked up from the floor.</summary>
        public readonly int Potions;
        /// <summary>Chops of fuel left in the chainsaw this player holds; 0 = no chainsaw.</summary>
        public readonly int Chainsaw;

        public SabotageAmmo(int tomatoes, int shakeBombs, int carried, double cooldownEndsAt, int poop = 0, int carriedPoop = 0,
            int batHitsLeft = 0, double batCooldownEndsAt = 0d, int carriedBombs = 0, int needles = 0, int serum = 0, bool serumActive = false,
            bool carrying = false, byte blindEye = 0, int neckBombs = 0, int potions = 0, int chainsaw = 0)
        {
            Chainsaw = chainsaw;
            NeckBombs = neckBombs;
            Potions = potions;
            CarriedBombs = carriedBombs;
            Needles = needles;
            Serum = serum;
            SerumActive = serumActive;
            Carrying = carrying;
            BlindEye = blindEye;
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
        public int TotalBombs => ShakeBombs + CarriedBombs;
        public bool HasBat => BatHitsLeft > 0;
        public bool HasChainsaw => Chainsaw > 0;

        /// <summary>
        /// The one kind of item in hand (there is a single slot), or null with empty hands. The bat counts; a drunk serum does not,
        /// since it is already used up.
        /// </summary>
        public PickupKind? HeldKind =>
            HasBat ? PickupKind.Bat
            : TotalTomatoes > 0 ? PickupKind.Tomato
            : TotalPoop > 0 ? PickupKind.Poop
            : TotalBombs > 0 ? PickupKind.ShakeBomb
            : Needles > 0 ? PickupKind.Needle
            : Serum > 0 ? PickupKind.Serum
            : NeckBombs > 0 ? PickupKind.NeckBomb
            : Potions > 0 ? PickupKind.Potion
            : Chainsaw > 0 ? PickupKind.Chainsaw
            : null;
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
            public int CarriedBombs;
            public int Needles;
            public int Serum;
            public int NeckBombs;
            public int Potions;
            public int Chainsaw;
            public bool SerumActive;
            public double CooldownEndsAt;
            public double BatCooldownEndsAt;
            public double ShakeImmuneUntil;
            public double BatImmuneUntil;
            public double NeckImmuneUntil;
            public double ConfusionImmuneUntil;
            public double ShrinkImmuneUntil;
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
                0, entry.BatCooldownEndsAt, entry.CarriedBombs, entry.Needles, entry.Serum, entry.SerumActive, false, 0, entry.NeckBombs, entry.Potions, entry.Chainsaw);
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
                entry.CarriedBombs = 0;
                entry.Needles = 0;
                entry.Serum = 0;
                entry.NeckBombs = 0;
                entry.Potions = 0;
                entry.Chainsaw = 0;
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
                SabotageKind.Tomato => entry.Tomatoes + entry.Carried > 0,
                SabotageKind.ShakeBomb => entry.ShakeBombs + entry.CarriedBombs > 0,
                SabotageKind.Poop => entry.Poop + entry.CarriedPoop > 0,
                SabotageKind.Needle => entry.Needles > 0,
                SabotageKind.NeckBomb => entry.NeckBombs > 0,
                SabotageKind.Potion => entry.Potions > 0,
                SabotageKind.Chainsaw => entry.Chainsaw > 0,
                _ => false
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
                    if (entry.ShakeBombs > 0)
                        entry.ShakeBombs--;
                    else
                        entry.CarriedBombs--;
                    break;
                case SabotageKind.Needle:
                    entry.Needles--;
                    break;
                case SabotageKind.NeckBomb:
                    entry.NeckBombs--;
                    break;
                case SabotageKind.Potion:
                    entry.Potions--;
                    break;
                case SabotageKind.Chainsaw:
                    break; // A chop only costs fuel when it hits (see SpendChainsawCharge).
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
            entry.CooldownEndsAt = now + (kind == SabotageKind.Chainsaw ? rules.ChainsawCooldownSeconds : rules.ThrowCooldownSeconds);
        }

        // ---------- Pickups ----------

        /// <summary>Whether one more pickup of <paramref name="kind"/> fits (the bat is handled by the referee).</summary>
        public bool CanTakePickup(PlayerId player, PickupKind kind)
        {
            Entry entry = Get(player);
            return kind switch
            {
                PickupKind.Poop => entry.CarriedPoop < rules.MaxCarriedPoop,
                PickupKind.ShakeBomb => entry.CarriedBombs < rules.MaxCarriedBombs,
                PickupKind.Needle => entry.Needles < rules.MaxCarriedNeedles,
                PickupKind.Serum => entry.Serum < rules.MaxSerum,
                PickupKind.NeckBomb => entry.NeckBombs < rules.MaxCarriedNeckBombs,
                PickupKind.Potion => entry.Potions < rules.MaxCarriedPotions,
                PickupKind.Chainsaw => entry.Chainsaw == 0,
                _ => entry.Carried < rules.MaxCarried
            };
        }

        /// <summary>Adds what one pickup gives (tomatoes come in <see cref="SabotageRules.TomatoPickupAmount"/>, up to the limit).</summary>
        public void TakePickup(PlayerId player, PickupKind kind)
        {
            Entry entry = Get(player);
            switch (kind)
            {
                case PickupKind.Poop:
                    entry.CarriedPoop = System.Math.Min(rules.MaxCarriedPoop, entry.CarriedPoop + 1);
                    break;
                case PickupKind.ShakeBomb:
                    entry.CarriedBombs = System.Math.Min(rules.MaxCarriedBombs, entry.CarriedBombs + 1);
                    break;
                case PickupKind.Needle:
                    entry.Needles = System.Math.Min(rules.MaxCarriedNeedles, entry.Needles + 1);
                    break;
                case PickupKind.Serum:
                    entry.Serum = System.Math.Min(rules.MaxSerum, entry.Serum + 1);
                    break;
                case PickupKind.NeckBomb:
                    entry.NeckBombs = System.Math.Min(rules.MaxCarriedNeckBombs, entry.NeckBombs + 1);
                    break;
                case PickupKind.Potion:
                    entry.Potions = System.Math.Min(rules.MaxCarriedPotions, entry.Potions + 1);
                    break;
                case PickupKind.Chainsaw:
                    entry.Chainsaw = rules.ChainsawCharges;
                    break;
                default:
                    entry.Carried = System.Math.Min(rules.MaxCarried, entry.Carried + System.Math.Max(1, rules.TomatoPickupAmount));
                    break;
            }
        }

        /// <summary>Puts away whatever the player carries (not the bat, which the referee holds). Returns whether there was anything.</summary>
        public bool DropCarried(PlayerId player)
        {
            Entry entry = Get(player);
            bool any = entry.Tomatoes + entry.Carried + entry.Poop + entry.CarriedPoop + entry.ShakeBombs + entry.CarriedBombs + entry.Needles + entry.Serum + entry.NeckBombs + entry.Potions + entry.Chainsaw > 0;
            entry.Tomatoes = entry.Carried = entry.Poop = entry.CarriedPoop = entry.ShakeBombs = entry.CarriedBombs = entry.Needles = entry.Serum = entry.NeckBombs = entry.Potions = entry.Chainsaw = 0;
            return any;
        }

        // ---------- Serum ----------

        public bool CanUseSerum(PlayerId player) => Get(player).Serum > 0 && !Get(player).SerumActive;

        /// <summary>Drinks the serum: it is spent and its strength lasts until <see cref="EndSerum"/> (one throw) or the end of the turn.</summary>
        public void UseSerum(PlayerId player)
        {
            Entry entry = Get(player);
            entry.Serum--;
            entry.SerumActive = true;
        }

        public bool IsSerumActive(PlayerId player) => Get(player).SerumActive;

        public void EndSerum(PlayerId player) => Get(player).SerumActive = false;

        /// <summary>Ends active serum on everyone (the turn is over or back in lobby). Returns the affected players.</summary>
        public List<PlayerId> ClearActiveSerums()
        {
            var had = new List<PlayerId>();
            foreach (KeyValuePair<PlayerId, Entry> pair in entries)
            {
                if (pair.Value.SerumActive)
                {
                    pair.Value.SerumActive = false;
                    had.Add(pair.Key);
                }
            }
            return had;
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

        // ---------- Neck ----------

        public bool IsNeckImmune(PlayerId player, double now) => now < Get(player).NeckImmuneUntil;

        /// <summary>A broken neck: no second one while it lasts and for the immunity window after it heals.</summary>
        public void RegisterNeckBreak(PlayerId player, double now) => Get(player).NeckImmuneUntil = now + rules.NeckBreakSeconds + rules.NeckImmunitySeconds;

        // ---------- Confusion ----------

        public bool IsConfusionImmune(PlayerId player, double now) => now < Get(player).ConfusionImmuneUntil;

        /// <summary>Reversed controls: no second potion while they last and for the immunity window after.</summary>
        public void RegisterConfusion(PlayerId player, double now) => Get(player).ConfusionImmuneUntil = now + rules.ConfusionSeconds + rules.ConfusionImmunitySeconds;

        // ---------- Chainsaw and shrinking ----------

        public bool HasChainsaw(PlayerId player) => Get(player).Chainsaw > 0;

        /// <summary>Whether anyone currently holds the single chainsaw.</summary>
        public bool AnyHasChainsaw()
        {
            foreach (Entry entry in entries.Values)
            {
                if (entry.Chainsaw > 0)
                    return true;
            }
            return false;
        }

        /// <summary>A chop hit: one charge of fuel is gone. Returns how many are left (0 = out of fuel, the chainsaw is gone).</summary>
        public int SpendChainsawCharge(PlayerId player)
        {
            Entry entry = Get(player);
            if (entry.Chainsaw > 0)
                entry.Chainsaw--;
            return entry.Chainsaw;
        }

        /// <summary>Takes every chainsaw away (the turn is over). Returns the players who had one.</summary>
        public List<PlayerId> TakeChainsawsAway()
        {
            var had = new List<PlayerId>();
            foreach (KeyValuePair<PlayerId, Entry> pair in entries)
            {
                if (pair.Value.Chainsaw > 0)
                {
                    pair.Value.Chainsaw = 0;
                    had.Add(pair.Key);
                }
            }
            return had;
        }

        public bool IsShrinkImmune(PlayerId player, double now) => now < Get(player).ShrinkImmuneUntil;

        /// <summary>A shrink: no second one while it lasts and for the immunity window after the player is back to size.</summary>
        public void RegisterShrink(PlayerId player, double now) => Get(player).ShrinkImmuneUntil = now + rules.ShrinkSeconds + rules.ShrinkImmunitySeconds;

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
            entry.SerumActive = false; // The serum wears off with the turn.
            entry.Tomatoes = rules.TomatoesPerTurn;
            entry.ShakeBombs = rules.ShakeBombsPerTurn;
            entry.Poop = rules.PoopPerTurn;
            entry.CooldownEndsAt = 0d;
            entry.BatCooldownEndsAt = 0d;
            entry.ShakeImmuneUntil = 0d;
            entry.BatImmuneUntil = 0d;
            entry.NeckImmuneUntil = 0d;
            entry.ConfusionImmuneUntil = 0d;
            entry.ShrinkImmuneUntil = 0d;
            entry.Chainsaw = 0; // A chainsaw only lives within a turn.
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
