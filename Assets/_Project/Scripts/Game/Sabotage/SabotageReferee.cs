using System;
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

        /// <summary>The bat has a new holder or none (<see cref="BatHolder"/>).</summary>
        public event Action BatChanged;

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
                ammo.BatCooldownEndsAt);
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

            // The bat only lives within a turn: whoever still holds it when the turn ends loses it.
            if (lastPhase == MatchPhase.Drawing || phase == MatchPhase.Lobby)
                ReturnBat();
            lastPhase = phase;

            foreach (PlayerId player in machine.Players)
                AmmoChanged?.Invoke(player);
        }

        public void RemovePlayer(PlayerId player)
        {
            Ledger.Remove(player);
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
            if (kind == SabotageKind.Bat)
                return SabotageDenial.NoAmmo; // The bat is swung, not thrown.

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
            return applied;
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
            return applied;
        }

        /// <summary>Picks up the bat (the only one): anyone but the drawer, while no one else holds it.</summary>
        public SabotageDenial TryPickUpBat(PlayerId player)
        {
            if (!PickupsActive || !machine.IsPlayer(player))
                return SabotageDenial.Disabled;
            if (machine.Phase == MatchPhase.Drawing && player == machine.Drawer)
                return SabotageDenial.IsDrawer;
            if (BatIsHeld)
                return SabotageDenial.HandsFull;

            BatHolder = player;
            BatHitsLeft = Ledger.Rules.BatHits;
            BatChanged?.Invoke();
            AmmoChanged?.Invoke(player);
            return SabotageDenial.None;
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
        /// Anyone but the drawer (while drawing) may pick up extra tomatoes or poop during a match, up to the carry
        /// limits. The bat has its own method (<see cref="TryPickUpBat"/>).
        /// </summary>
        public SabotageDenial TryPickUp(PlayerId player, PickupKind kind = PickupKind.Tomato)
        {
            if (kind == PickupKind.Bat)
                return TryPickUpBat(player);
            if (!PickupsActive || !machine.IsPlayer(player))
                return SabotageDenial.Disabled;
            if (machine.Phase == MatchPhase.Drawing && player == machine.Drawer)
                return SabotageDenial.IsDrawer;

            if (kind == PickupKind.Poop)
            {
                if (!Ledger.CanCarryMorePoop(player))
                    return SabotageDenial.HandsFull;
                Ledger.AddCarriedPoop(player);
            }
            else
            {
                if (!Ledger.CanCarryMore(player))
                    return SabotageDenial.HandsFull;
                Ledger.AddCarried(player);
            }

            AmmoChanged?.Invoke(player);
            return SabotageDenial.None;
        }
    }
}
