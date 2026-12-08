using System;
using System.Collections.Generic;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>
    /// The host's sabotage rules on top of the match: who may throw or swing (saboteurs, with ammo, off cooldown),
    /// whether a hit counts (only on players still guessing; shakes and bat hits respect immunity), pickups, the one
    /// bat in the match and the throw log. Pure C#, driven by the network layer with explicit times, so every rule is
    /// unit-testable.
    /// </summary>
    public sealed class SabotageReferee
    {
        private readonly MatchStateMachine machine;
        private readonly Random random;
        private MatchPhase lastPhase;
        private int nextThrowId;
        private int turn;
        private int droppedBatHits;
        private readonly Dictionary<PlayerId, byte> blind = new();
        private readonly Dictionary<PlayerId, PlayerId> carries = new();
        private readonly Dictionary<PlayerId, double> neck = new();
        private readonly Dictionary<PlayerId, double> confusion = new();
        private readonly Dictionary<PlayerId, double> shrink = new();
        private readonly Dictionary<PlayerId, double> legsCut = new();

        public SabotageReferee(MatchStateMachine machine, SabotageRules rules, int seed)
        {
            this.machine = machine;
            random = new Random(seed);
            Ledger = new SabotageLedger(rules);
            Log = new SabotageLog();
            lastPhase = machine.Phase;
        }

        /// <summary>A player's ammo, cooldown or bat changed (the network layer tells that player).</summary>
        public event Action<PlayerId> AmmoChanged;

        /// <summary>A player started carrying another (true) or put them down / threw them (false): carrier, target, thrown.</summary>
        public event Action<PlayerId, PlayerId, bool, bool> CarryChanged;

        /// <summary>The bat has a new holder or none (<see cref="BatHolder"/>).</summary>
        public event Action BatChanged;

        /// <summary>An effect landed on a player: attacker, victim and what it was (tomato, poop, shake bomb, bat or needle).</summary>
        public event Action<PlayerId, PlayerId, SabotageKind> HitApplied;

        /// <summary>A player picked up a coin (they need to have guessed the word).</summary>
        public event Action<PlayerId> CoinCollected;

        /// <summary>A neck broke or healed (the player); the network layer keeps its replicated list in step.</summary>
        public event Action<PlayerId> NeckChanged;

        /// <summary>A player's controls were reversed or are back to normal (the player).</summary>
        public event Action<PlayerId> ConfusionChanged;

        /// <summary>A player was shrunk or grew back to size (the player); the network layer keeps its replicated list in step.</summary>
        public event Action<PlayerId> ShrinkChanged;

        /// <summary>The bat left its holder's hands, and why (the network layer puts it back on the map).</summary>
        public event Action<BatLoss, PlayerId> BatLost;

        public SabotageLedger Ledger { get; }
        public SabotageLog Log { get; }
        public bool Enabled => machine.Settings.Sabotage != SabotageMode.Off;

        /// <summary>Who holds the bat (invalid = it lies on the map).</summary>
        public PlayerId BatHolder { get; private set; }

        public int BatHitsLeft { get; private set; }

        public bool BatIsHeld => BatHolder.IsValid;

        /// <summary>Throw and bat state for one player, as sent to them.</summary>
        public SabotageAmmo AmmoOf(PlayerId player)
        {
            SabotageAmmo ammo = Ledger.AmmoOf(player);
            int bat = player == BatHolder ? BatHitsLeft : 0;
            return new SabotageAmmo(ammo.Tomatoes, ammo.ShakeBombs, ammo.Carried, ammo.CooldownEndsAt, ammo.Poop, ammo.CarriedPoop, bat,
                ammo.BatCooldownEndsAt, ammo.CarriedBombs, ammo.Needles, ammo.Serum, ammo.SerumActive, carries.ContainsKey(player), BlindEyeOf(player), ammo.NeckBombs, ammo.Potions, ammo.Chainsaw);
        }

        /// <summary>Call after every phase change: a match start resets carried items and the log, each turn refills ammo.</summary>
        public void HandlePhaseChanged()
        {
            MatchPhase phase = machine.Phase;
            if (phase == lastPhase)
                return;

            if (lastPhase == MatchPhase.Lobby)
            {
                Ledger.ResetMatch();
                Log.Clear();
                turn = 0;
            }
            if (phase == MatchPhase.Drawing)
            {
                turn++;
                Ledger.BeginTurn();
            }

            // The bat and the needle's blindness only live within a turn: they end with it, and anyone still carried is put down.
            if (lastPhase == MatchPhase.Drawing || phase == MatchPhase.Lobby)
            {
                ReturnBat();
                EndTurnEffects();
            }
            lastPhase = phase;

            foreach (PlayerId player in machine.Players)
                AmmoChanged?.Invoke(player);
        }

        public void RemovePlayer(PlayerId player)
        {
            if (carries.ContainsKey(player))
                Release(player, thrown: false, out _);
            foreach (KeyValuePair<PlayerId, PlayerId> pair in new List<KeyValuePair<PlayerId, PlayerId>>(carries))
            {
                if (pair.Value == player)
                    Release(pair.Key, thrown: false, out _);
            }
            blind.Remove(player);
            if (neck.Remove(player))
                NeckChanged?.Invoke(player);
            if (confusion.Remove(player))
                ConfusionChanged?.Invoke(player);
            bool shrinkRemoved = shrink.Remove(player);
            bool legsRemoved = legsCut.Remove(player);
            if (shrinkRemoved || legsRemoved)
                ShrinkChanged?.Invoke(player);
            bool hadSerum = Ledger.IsSerumActive(player);
            bool hadChainsaw = Ledger.HasChainsaw(player);
            Ledger.Remove(player);
            if (hadSerum || hadChainsaw)
                AmmoChanged?.Invoke(player);
            if (player == BatHolder)
                LoseBat(BatLoss.Returned);
        }

        public SabotageDenial TryThrow(PlayerId thrower, SabotageKind kind, double now, out int throwId)
        {
            throwId = 0;
            if (!Enabled)
                return SabotageDenial.Disabled;
            if (!machine.IsSaboteur(thrower))
                return SabotageDenial.NotSaboteur;
            if (IsCarrying(thrower))
                return SabotageDenial.HandsFull;
            if (kind is not (SabotageKind.Tomato or SabotageKind.ShakeBomb or SabotageKind.Poop or SabotageKind.NeckBomb or SabotageKind.Potion))
                return SabotageDenial.NoAmmo; // Only throwable kinds may be launched.

            SabotageDenial denial = Ledger.CanThrow(thrower, kind, now);
            if (denial != SabotageDenial.None)
                return denial;

            Ledger.Consume(thrower, kind, now);
            throwId = ++nextThrowId;
            Log.RecordThrow(throwId, turn, now, thrower, kind);
            AmmoChanged?.Invoke(thrower);
            return SabotageDenial.None;
        }

        /// <summary>
        /// A throw landed on <paramref name="target"/>. Returns true if the effect applies: the thrower is still a
        /// saboteur, the target is still guessing, and (for shakes) not immune. <paramref name="shakeSeconds"/> is
        /// the shake length the host picked.
        /// </summary>
        public bool ResolveHit(int throwId, PlayerId target, double now, out float shakeSeconds)
        {
            shakeSeconds = 0f;
            if (!Log.TryGet(throwId, out SabotageLogEntry entry))
                return false;
            if (entry.Kind == SabotageKind.Potion)
                return ResolvePotion(throwId, entry, target, now);

            bool applied = Enabled && target.IsValid && machine.CanSabotage(entry.Thrower, target);
            if (applied && entry.Kind == SabotageKind.ShakeBomb)
            {
                if (Ledger.IsShakeImmune(target, now))
                {
                    applied = false;
                }
                else
                {
                    SabotageRules rules = Ledger.Rules;
                    shakeSeconds = rules.MinShakeSeconds + (float)random.NextDouble() * (rules.MaxShakeSeconds - rules.MinShakeSeconds);
                    Ledger.RegisterShake(target, now, shakeSeconds);
                }
            }

            Log.RecordHit(throwId, target, applied);
            if (applied)
                HitApplied?.Invoke(entry.Thrower, target, entry.Kind);
            return applied;
        }

        // ---------- Confusion potion ----------

        public bool IsConfused(PlayerId player, double now) => confusion.TryGetValue(player, out double until) && now < until;

        /// <summary>Server time at which the player's controls are back to normal (0 = not confused).</summary>
        public double ConfusedUntil(PlayerId player) => confusion.TryGetValue(player, out double until) ? until : 0d;

        /// <summary>
        /// A potion hit <paramref name="target"/>: any other player in the match who is still guessing, or the drawer (the one effect that works on
        /// the drawer), unless already confused or still immune from the last potion.
        /// </summary>
        private bool ResolvePotion(int throwId, SabotageLogEntry entry, PlayerId target, double now)
        {
            bool reachable = target.IsValid && target != entry.Thrower && machine.IsPlayer(target) &&
                             (machine.IsGuesser(target) || (machine.Phase == MatchPhase.Drawing && target == machine.Drawer));
            bool applied = Enabled && machine.IsSaboteur(entry.Thrower) && reachable && !IsConfused(target, now) && !Ledger.IsConfusionImmune(target, now);
            if (applied)
            {
                confusion[target] = now + Ledger.Rules.ConfusionSeconds;
                Ledger.RegisterConfusion(target, now);
                ConfusionChanged?.Invoke(target);
            }

            Log.RecordHit(throwId, target, applied);
            if (applied)
                HitApplied?.Invoke(entry.Thrower, target, SabotageKind.Potion);
            return applied;
        }

        /// <summary>Gives the controls back to those whose time is up (the host calls this every frame).</summary>
        public void HealConfusion(double now)
        {
            if (confusion.Count == 0)
                return;

            List<PlayerId> done = null;
            foreach (KeyValuePair<PlayerId, double> pair in confusion)
            {
                if (now >= pair.Value)
                    (done ??= new List<PlayerId>()).Add(pair.Key);
            }
            if (done == null)
                return;

            foreach (PlayerId player in done)
            {
                confusion.Remove(player);
                ConfusionChanged?.Invoke(player);
            }
        }

        // ---------- Chainsaw ----------

        public bool IsShrunk(PlayerId player, double now) => shrink.TryGetValue(player, out double until) && now < until;

        /// <summary>Server time at which the player is back to size (0 = not shrunk).</summary>
        public double ShrunkUntil(PlayerId player) => shrink.TryGetValue(player, out double until) ? until : 0d;

        public bool IsLegsCut(PlayerId player, double now) => legsCut.TryGetValue(player, out double until) && now < until;

        /// <summary>Server time at which the player's legs regrow and movement returns (0 = legs intact).</summary>
        public double LegsCutUntil(PlayerId player) => legsCut.TryGetValue(player, out double until) ? until : 0d;

        /// <summary>Starts a chop (it costs the cooldown, hit or miss; fuel is spent only on a hit).</summary>
        public SabotageDenial TryChop(PlayerId chopper, double now, out int chopId)
        {
            chopId = 0;
            if (!Enabled)
                return SabotageDenial.Disabled;
            if (!machine.IsSaboteur(chopper))
                return SabotageDenial.NotSaboteur;
            if (IsCarrying(chopper))
                return SabotageDenial.HandsFull;

            SabotageDenial denial = Ledger.CanThrow(chopper, SabotageKind.Chainsaw, now);
            if (denial != SabotageDenial.None)
                return denial;

            Ledger.Consume(chopper, SabotageKind.Chainsaw, now);
            chopId = ++nextThrowId;
            Log.RecordThrow(chopId, turn, now, chopper, SabotageKind.Chainsaw);
            AmmoChanged?.Invoke(chopper);
            return SabotageDenial.None;
        }

        /// <summary>
        /// A chop reached <paramref name="target"/> (invalid = nobody). It counts on a player still guessing who is not already small and not
        /// still immune from the last shrink: they stay small for the rule's time (<paramref name="until"/> is when they grow back). Each hit
        /// uses a charge; the last one leaves the chainsaw <paramref name="outOfFuel"/>.
        /// </summary>
        public bool ResolveChop(int chopId, PlayerId target, double now, out bool outOfFuel, out double until)
        {
            outOfFuel = false;
            until = 0d;
            if (!Log.TryGet(chopId, out SabotageLogEntry entry))
                return false;

            bool applied = Enabled && target.IsValid && Ledger.HasChainsaw(entry.Thrower) && machine.CanSabotage(entry.Thrower, target) &&
                           !IsShrunk(target, now) && !IsLegsCut(target, now) && !Ledger.IsShrinkImmune(target, now);
            if (applied)
            {
                until = now + Ledger.Rules.ShrinkSeconds;
                shrink[target] = until;
                if (Ledger.Rules.LegsCutSeconds > 0d)
                    legsCut[target] = now + Ledger.Rules.LegsCutSeconds;
                Ledger.RegisterShrink(target, now);
                outOfFuel = Ledger.SpendChainsawCharge(entry.Thrower) <= 0;
                ShrinkChanged?.Invoke(target);
                AmmoChanged?.Invoke(entry.Thrower);
            }

            Log.RecordHit(chopId, target, applied);
            if (applied)
                HitApplied?.Invoke(entry.Thrower, target, SabotageKind.Chainsaw);
            return applied;
        }

        /// <summary>Gives the small players their legs and size back when their timers are up (the host calls this every frame).</summary>
        public void HealShrink(double now)
        {
            if (shrink.Count == 0 && legsCut.Count == 0)
                return;

            HashSet<PlayerId> changed = null;
            List<PlayerId> doneShrink = null;
            foreach (KeyValuePair<PlayerId, double> pair in shrink)
            {
                if (now >= pair.Value)
                    (doneShrink ??= new List<PlayerId>()).Add(pair.Key);
            }
            if (doneShrink != null)
            {
                foreach (PlayerId player in doneShrink)
                {
                    shrink.Remove(player);
                    (changed ??= new HashSet<PlayerId>()).Add(player);
                }
            }

            List<PlayerId> doneLegs = null;
            foreach (KeyValuePair<PlayerId, double> pair in legsCut)
            {
                if (now >= pair.Value)
                    (doneLegs ??= new List<PlayerId>()).Add(pair.Key);
            }
            if (doneLegs != null)
            {
                foreach (PlayerId player in doneLegs)
                {
                    legsCut.Remove(player);
                    (changed ??= new HashSet<PlayerId>()).Add(player);
                }
            }

            if (changed == null)
                return;
            foreach (PlayerId player in changed)
                ShrinkChanged?.Invoke(player);
        }

        // ---------- Needle ----------

        /// <summary>Which eye of <paramref name="player"/> is blacked out (0 = neither).</summary>
        public byte BlindEyeOf(PlayerId player) => blind.TryGetValue(player, out byte eye) ? eye : (byte)0;

        /// <summary>Starts an injection (it costs the needle and the throw cooldown, hit or miss).</summary>
        public SabotageDenial TryInject(PlayerId injector, double now, out int injectId)
        {
            injectId = 0;
            if (!Enabled)
                return SabotageDenial.Disabled;
            if (!machine.IsSaboteur(injector))
                return SabotageDenial.NotSaboteur;
            if (IsCarrying(injector))
                return SabotageDenial.HandsFull;

            SabotageDenial denial = Ledger.CanThrow(injector, SabotageKind.Needle, now);
            if (denial != SabotageDenial.None)
                return denial;

            Ledger.Consume(injector, SabotageKind.Needle, now);
            injectId = ++nextThrowId;
            Log.RecordThrow(injectId, turn, now, injector, SabotageKind.Needle);
            AmmoChanged?.Invoke(injector);
            return SabotageDenial.None;
        }

        /// <summary>
        /// The needle reached <paramref name="target"/> (invalid = nobody). It counts on a player still guessing who is not
        /// already blind; one random eye goes dark until the turn ends. <paramref name="eye"/> is 1 (left) or 2 (right).
        /// </summary>
        public bool ResolveInject(int injectId, PlayerId target, out byte eye)
        {
            eye = 0;
            if (!Log.TryGet(injectId, out SabotageLogEntry entry))
                return false;

            bool applied = Enabled && target.IsValid && machine.CanSabotage(entry.Thrower, target) && !blind.ContainsKey(target);
            if (applied)
            {
                eye = (byte)(random.Next(2) + 1);
                blind[target] = eye;
                AmmoChanged?.Invoke(target);
            }

            Log.RecordHit(injectId, target, applied);
            if (applied)
                HitApplied?.Invoke(entry.Thrower, target, SabotageKind.Needle);
            return applied;
        }

        // ---------- Serum and carrying ----------

        /// <summary>Drinks the serum (saboteurs only, on themselves).</summary>
        public SabotageDenial TryUseSerum(PlayerId player)
        {
            if (!Enabled)
                return SabotageDenial.Disabled;
            if (!machine.IsSaboteur(player))
                return SabotageDenial.NotSaboteur;
            if (!Ledger.CanUseSerum(player))
                return Ledger.IsSerumActive(player) ? SabotageDenial.HandsFull : SabotageDenial.NoAmmo;

            Ledger.UseSerum(player);
            AmmoChanged?.Invoke(player);
            return SabotageDenial.None;
        }

        public bool IsCarrying(PlayerId player) => carries.ContainsKey(player);

        public bool IsCarried(PlayerId player) => carries.ContainsValue(player);

        /// <summary>Who <paramref name="carrier"/> holds (invalid = nobody).</summary>
        public PlayerId CarriedBy(PlayerId carrier) => carries.TryGetValue(carrier, out PlayerId target) ? target : default;

        /// <summary>Lifts <paramref name="target"/> overhead: needs the serum active, free hands, and a player still guessing who is not already held.</summary>
        public SabotageDenial TryGrab(PlayerId carrier, PlayerId target)
        {
            if (!Enabled)
                return SabotageDenial.Disabled;
            if (!machine.IsSaboteur(carrier) || !Ledger.IsSerumActive(carrier))
                return SabotageDenial.NotSaboteur;
            if (carries.ContainsKey(carrier) || IsCarried(carrier) || AmmoOf(carrier).HeldKind.HasValue
                || carrier == target || IsCarried(target) || carries.ContainsKey(target) || !machine.CanSabotage(carrier, target))
                return SabotageDenial.HandsFull;

            carries[carrier] = target;
            CarryChanged?.Invoke(carrier, target, true, false);
            AmmoChanged?.Invoke(carrier);
            return SabotageDenial.None;
        }

        /// <summary>Puts down a player who is currently being carried (for example, when they guess the word).</summary>
        public bool ReleaseIfCarried(PlayerId target)
        {
            foreach (KeyValuePair<PlayerId, PlayerId> pair in carries)
            {
                if (pair.Value == target)
                    return Release(pair.Key, thrown: false, out _);
            }
            return false;
        }

        /// <summary>Puts the held player down (<paramref name="thrown"/> false) or throws them (true: the serum is used up).</summary>
        public bool Release(PlayerId carrier, bool thrown, out PlayerId target)
        {
            target = default;
            if (!carries.TryGetValue(carrier, out target))
                return false;

            if (thrown && !machine.CanSabotage(carrier, target))
                thrown = false; // If the victim guessed mid-carry, put them down instead of throwing a fellow saboteur.

            carries.Remove(carrier);
            if (thrown)
                Ledger.EndSerum(carrier);
            CarryChanged?.Invoke(carrier, target, false, thrown);
            AmmoChanged?.Invoke(carrier);
            return true;
        }

        // ---------- Neck bomb ----------

        public bool IsNeckBroken(PlayerId player, double now) => neck.TryGetValue(player, out double until) && now < until;

        /// <summary>Server time at which the player's neck heals (0 = not broken).</summary>
        public double NeckBrokenUntil(PlayerId player) => neck.TryGetValue(player, out double until) ? until : 0d;

        /// <summary>
        /// The blast of a neck bomb reached <paramref name="victim"/> (one call per player in range). It counts on a player still guessing whose neck is
        /// not broken and not still immune. The neck then stays broken for the rule's time (<paramref name="until"/> is when it heals).
        /// </summary>
        public bool ResolveBlast(int throwId, PlayerId victim, double now, out double until)
        {
            until = 0d;
            if (!Log.TryGet(throwId, out SabotageLogEntry entry))
                return false;

            bool applied = Enabled && victim.IsValid && machine.CanSabotage(entry.Thrower, victim) && !IsNeckBroken(victim, now) &&
                           !Ledger.IsNeckImmune(victim, now);
            if (applied)
            {
                until = now + Ledger.Rules.NeckBreakSeconds;
                neck[victim] = until;
                Ledger.RegisterNeckBreak(victim, now);
                NeckChanged?.Invoke(victim);
            }

            Log.RecordExtraHit(throwId, victim, applied);
            if (applied)
                HitApplied?.Invoke(entry.Thrower, victim, SabotageKind.NeckBomb);
            return applied;
        }

        /// <summary>Heals the necks whose time is up (the host calls this every frame).</summary>
        public void HealNecks(double now)
        {
            if (neck.Count == 0)
                return;

            List<PlayerId> healed = null;
            foreach (KeyValuePair<PlayerId, double> pair in neck)
            {
                if (now >= pair.Value)
                    (healed ??= new List<PlayerId>()).Add(pair.Key);
            }
            if (healed == null)
                return;

            foreach (PlayerId player in healed)
            {
                neck.Remove(player);
                NeckChanged?.Invoke(player);
            }
        }

        private void EndTurnEffects()
        {
            foreach (KeyValuePair<PlayerId, PlayerId> pair in new List<KeyValuePair<PlayerId, PlayerId>>(carries))
                Release(pair.Key, thrown: false, out _);

            if (confusion.Count > 0)
            {
                var cleared = new List<PlayerId>(confusion.Keys);
                confusion.Clear();
                foreach (PlayerId player in cleared)
                    ConfusionChanged?.Invoke(player);
            }

            if (neck.Count > 0)
            {
                var mended = new List<PlayerId>(neck.Keys);
                neck.Clear();
                foreach (PlayerId player in mended)
                    NeckChanged?.Invoke(player);
            }

            if (shrink.Count > 0 || legsCut.Count > 0)
            {
                var grown = new HashSet<PlayerId>(shrink.Keys);
                foreach (PlayerId player in legsCut.Keys)
                    grown.Add(player);
                shrink.Clear();
                legsCut.Clear();
                foreach (PlayerId player in grown)
                    ShrinkChanged?.Invoke(player);
            }

            // Active serum wears off with the turn (even if the player never threw anyone).
            foreach (PlayerId player in Ledger.ClearActiveSerums())
                AmmoChanged?.Invoke(player);

            // The chainsaw is used up with the turn.
            foreach (PlayerId player in Ledger.TakeChainsawsAway())
                AmmoChanged?.Invoke(player);

            if (blind.Count == 0)
                return;
            var healed = new List<PlayerId>(blind.Keys);
            blind.Clear();
            foreach (PlayerId player in healed)
                AmmoChanged?.Invoke(player);
        }

        // ---------- Bat ----------

        /// <summary>Starts a swing (it costs nothing but the cooldown; durability is spent only on a hit).</summary>
        public SabotageDenial TrySwing(PlayerId swinger, double now, out int swingId)
        {
            swingId = 0;
            if (!Enabled)
                return SabotageDenial.Disabled;
            if (!machine.IsSaboteur(swinger))
                return SabotageDenial.NotSaboteur;
            if (IsCarrying(swinger))
                return SabotageDenial.HandsFull;
            if (swinger != BatHolder)
                return SabotageDenial.NoBat;
            if (!Ledger.CanSwing(swinger, now))
                return SabotageDenial.Cooldown;

            Ledger.ConsumeSwing(swinger, now);
            swingId = ++nextThrowId;
            Log.RecordThrow(swingId, turn, now, swinger, SabotageKind.Bat);
            AmmoChanged?.Invoke(swinger);
            return SabotageDenial.None;
        }

        /// <summary>
        /// A swing reached <paramref name="target"/> (invalid = it hit nothing). A hit counts if the swinger is still a
        /// saboteur holding the bat, the target is still guessing and not bat-immune. Each hit wears the bat down;
        /// the last one breaks it.
        /// </summary>
        public bool ResolveBatHit(int swingId, PlayerId target, double now, out bool broke)
        {
            broke = false;
            if (!Log.TryGet(swingId, out SabotageLogEntry entry))
                return false;

            bool applied = Enabled && target.IsValid && entry.Thrower == BatHolder && machine.CanSabotage(entry.Thrower, target) &&
                           !Ledger.IsBatImmune(target, now);
            if (applied)
            {
                Ledger.RegisterBatHit(target, now);
                BatHitsLeft--;
                if (BatHitsLeft <= 0)
                {
                    broke = true;
                    LoseBat(BatLoss.Broken);
                }
                else
                {
                    AmmoChanged?.Invoke(entry.Thrower);
                }
            }

            Log.RecordHit(swingId, target, applied);
            if (applied)
                HitApplied?.Invoke(entry.Thrower, target, SabotageKind.Bat);
            return applied;
        }

        /// <summary>
        /// Why <paramref name="player"/> may not pick anything up right now, or None: pickups are for players who have already guessed the
        /// word (the drawer never), and there is a single slot, so the hands must be empty or already hold this kind.
        /// </summary>
        private SabotageDenial PickupDenial(PlayerId player, PickupKind kind)
        {
            if (!PickupsActive || !machine.IsPlayer(player))
                return SabotageDenial.Disabled;
            if (machine.Phase == MatchPhase.Drawing && player == machine.Drawer)
                return SabotageDenial.IsDrawer;
            if (!machine.IsSaboteur(player))
                return SabotageDenial.NotSaboteur;
            if (kind == PickupKind.Coin)
                return SabotageDenial.None; // Coins are not items: they never take the slot.
            if (IsCarrying(player))
                return SabotageDenial.HandsFull;
            PickupKind? held = AmmoOf(player).HeldKind;
            return held.HasValue && held.Value != kind ? SabotageDenial.HandsFull : SabotageDenial.None;
        }

        /// <summary>Picks up the bat (the only one): a saboteur with empty hands, while no one else holds it.</summary>
        public SabotageDenial TryPickUpBat(PlayerId player)
        {
            SabotageDenial denial = PickupDenial(player, PickupKind.Bat);
            if (denial != SabotageDenial.None)
                return denial;
            if (BatIsHeld)
                return SabotageDenial.HandsFull;

            BatHolder = player;
            BatHitsLeft = droppedBatHits > 0 ? droppedBatHits : Ledger.Rules.BatHits;
            droppedBatHits = 0;
            BatChanged?.Invoke();
            AmmoChanged?.Invoke(player);
            return SabotageDenial.None;
        }

        /// <summary>Puts away what the player holds: the bat is put down where they stand, anything else is discarded (its spot refills later).</summary>
        public bool TryDropHeld(PlayerId player)
        {
            if (TryDropBat(player))
                return true;
            if (!Ledger.DropCarried(player))
                return false;
            AmmoChanged?.Invoke(player);
            return true;
        }

        /// <summary>The holder puts the bat down where they stand.</summary>
        public bool TryDropBat(PlayerId player)
        {
            if (!BatIsHeld || player != BatHolder)
                return false;
            LoseBat(BatLoss.Dropped);
            return true;
        }

        private void ReturnBat()
        {
            if (BatIsHeld)
                LoseBat(BatLoss.Returned);
        }

        private void LoseBat(BatLoss how)
        {
            PlayerId holder = BatHolder;
            droppedBatHits = how == BatLoss.Dropped ? BatHitsLeft : 0;
            BatHolder = default;
            BatHitsLeft = 0;
            BatChanged?.Invoke();
            AmmoChanged?.Invoke(holder);
            BatLost?.Invoke(how, holder);
        }

        // ---------- Pickups ----------

        /// <summary>Pickups are out during a match only (carried items reset when the next match starts).</summary>
        public bool PickupsActive => Enabled && machine.Phase != MatchPhase.Lobby;

        /// <summary>
        /// A player who has guessed the word may pick one kind of item up during a match, up to its carry limit (a single slot).
        /// The bat has its own method (<see cref="TryPickUpBat"/>).
        /// </summary>
        public SabotageDenial TryPickUp(PlayerId player, PickupKind kind = PickupKind.Tomato)
        {
            if (kind == PickupKind.Bat)
                return TryPickUpBat(player);
            SabotageDenial denial = PickupDenial(player, kind);
            if (denial != SabotageDenial.None)
                return denial;

            if (kind == PickupKind.Coin)
            {
                CoinCollected?.Invoke(player);
                return SabotageDenial.None;
            }

            if (kind == PickupKind.Chainsaw && Ledger.AnyHasChainsaw())
                return SabotageDenial.HandsFull;
            if (!Ledger.CanTakePickup(player, kind))
                return SabotageDenial.HandsFull;
            Ledger.TakePickup(player, kind);

            AmmoChanged?.Invoke(player);
            return SabotageDenial.None;
        }
    }
}
