using System;
using Scrubble.Core;

namespace Scrubble.Game
{
    /// <summary>
    /// The host's sabotage rules on top of the match: who may throw (saboteurs, with ammo, off cooldown), whether a hit
    /// counts (only on players still guessing; shakes respect immunity), pickups, and the throw log. Pure C#, driven
    /// by the network layer with explicit times, so every rule is unit-testable.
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

        /// <summary>A player's ammo or cooldown changed (the network layer tells that player).</summary>
        public event Action<PlayerId> AmmoChanged;

        public SabotageLedger Ledger { get; }
        public SabotageLog Log { get; }
        public bool Enabled => machine.Settings.Sabotage != SabotageMode.Off;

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
            lastPhase = phase;

            foreach (PlayerId player in machine.Players)
                AmmoChanged?.Invoke(player);
        }

        public void RemovePlayer(PlayerId player) => Ledger.Remove(player);

        public SabotageDenial TryThrow(PlayerId thrower, SabotageKind kind, double now, out int throwId)
        {
            throwId = 0;
            if (!Enabled)
                return SabotageDenial.Disabled;
            if (!machine.IsSaboteur(thrower))
                return SabotageDenial.NotSaboteur;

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

        /// <summary>Pickups are out during a match only (carried items reset when the next match starts).</summary>
        public bool PickupsActive => Enabled && machine.Phase != MatchPhase.Lobby;

        /// <summary>Anyone but the drawer (while drawing) may pick up extra tomatoes during a match, up to the carry limit.</summary>
        public SabotageDenial TryPickUp(PlayerId player)
        {
            if (!PickupsActive || !machine.IsPlayer(player))
                return SabotageDenial.Disabled;
            if (machine.Phase == MatchPhase.Drawing && player == machine.Drawer)
                return SabotageDenial.IsDrawer;
            if (!Ledger.CanCarryMore(player))
                return SabotageDenial.HandsFull;

            Ledger.AddCarried(player);
            AmmoChanged?.Invoke(player);
            return SabotageDenial.None;
        }
    }
}
