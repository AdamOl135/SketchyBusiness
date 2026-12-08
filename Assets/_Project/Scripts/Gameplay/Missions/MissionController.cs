using System;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>One player's mission in the replicated list.</summary>
    public struct MissionState : INetworkSerializable, IEquatable<MissionState>
    {
        public ulong PlayerValue;
        public MissionKind Kind;
        public byte Target;
        public byte Progress;
        public ushort Reward;

        public PlayerId Player => new(PlayerValue);
        public bool Done => Progress >= Target;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref PlayerValue);
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref Target);
            serializer.SerializeValue(ref Progress);
            serializer.SerializeValue(ref Reward);
        }

        public bool Equals(MissionState other) =>
            PlayerValue == other.PlayerValue && Kind == other.Kind && Target == other.Target && Progress == other.Progress && Reward == other.Reward;

        public override bool Equals(object obj) => obj is MissionState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(PlayerValue, Kind, Target, Progress, Reward);
    }

    /// <summary>
    /// Networked missions. A player who guesses the word is given one random mission for the rest of the turn (collect coins,
    /// hit players with poop or tomatoes, hit with the bat, knock a player into the water). The host counts the events the
    /// referee reports, pays the reward as bonus points and announces the finish; every peer sees the missions in a replicated list.
    /// </summary>
    public sealed class MissionController : NetworkBehaviour
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MissionConfig config;

        private NetworkList<MissionState> states;

        // Host only.
        private readonly MissionBoard board = new();
        private readonly Dictionary<PlayerId, (PlayerId attacker, double time)> lastAttacker = new();
        private readonly List<PlayerId> scratch = new();
        private MatchStateMachine machine;
        private SabotageReferee referee;
        private System.Random random;

        /// <summary>The list of missions changed (every peer).</summary>
        public event Action MissionsChanged;

        /// <summary>A player finished their mission (every peer): who, what and the points it paid.</summary>
        public event Action<PlayerId, MissionKind, int> Completed;

        /// <summary>The map has water to be knocked into (set by the host's bounds guard each check).</summary>
        public bool OverboardPossible { get; set; }

        public int Count => states.Count;
        public MissionState Get(int index) => states[index];

        public bool TryGetMission(PlayerId player, out MissionState mission)
        {
            for (int i = 0; i < states.Count; i++)
            {
                if (states[i].PlayerValue == player.Value)
                {
                    mission = states[i];
                    return true;
                }
            }
            mission = default;
            return false;
        }

        private void Awake()
        {
            states = new NetworkList<MissionState>();
        }

        public override void OnNetworkSpawn()
        {
            states.OnListChanged += HandleListChanged;
            if (IsServer)
                states.Clear();
            MissionsChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            states.OnListChanged -= HandleListChanged;
            Detach();
        }

        private void HandleListChanged(NetworkListEvent<MissionState> change) => MissionsChanged?.Invoke();

        // ---------- Host ----------

        private void Update()
        {
            if (!IsSpawned || !IsServer || referee != null)
                return;

            // The match and the referee appear a moment after the session starts.
            if (controller.Machine == null || sabotage.Referee == null)
                return;

            Attach(controller.Machine, sabotage.Referee);
        }

        private void Attach(MatchStateMachine matchMachine, SabotageReferee matchReferee)
        {
            machine = matchMachine;
            referee = matchReferee;
            random = new System.Random(Environment.TickCount ^ 0x4D15);
            machine.PlayerGuessed += HandlePlayerGuessed;
            machine.PhaseChanged += HandlePhaseChanged;
            machine.RosterChanged += HandleRosterChanged;
            referee.HitApplied += HandleHit;
            referee.CoinCollected += HandleCoin;
            referee.CarryChanged += HandleCarryChanged;
            board.Changed += HandleBoardChanged;
        }

        private void Detach()
        {
            if (machine != null)
            {
                machine.PlayerGuessed -= HandlePlayerGuessed;
                machine.PhaseChanged -= HandlePhaseChanged;
                machine.RosterChanged -= HandleRosterChanged;
            }
            if (referee != null)
            {
                referee.HitApplied -= HandleHit;
                referee.CoinCollected -= HandleCoin;
                referee.CarryChanged -= HandleCarryChanged;
            }
            board.Changed -= HandleBoardChanged;
            board.Clear();
            lastAttacker.Clear();
            machine = null;
            referee = null;
        }

        private bool Active => config != null && config.Enabled && sabotage.Enabled;

        private void HandlePlayerGuessed(PlayerId player, int points)
        {
            if (!Active || !config.TryPick(random, OverboardPossible, out MissionEntry entry))
                return;
            board.Assign(player, entry);
        }

        private void HandlePhaseChanged()
        {
            if (machine.Phase == MatchPhase.Drawing)
                return;
            board.Clear();
            lastAttacker.Clear();
        }

        /// <summary>Drops missions of players who left.</summary>
        private void HandleRosterChanged()
        {
            scratch.Clear();
            foreach (PlayerId player in board.Players)
            {
                if (!machine.IsPlayer(player))
                    scratch.Add(player);
            }
            foreach (PlayerId player in scratch)
                board.Remove(player);
        }

        private void HandleHit(PlayerId attacker, PlayerId victim, SabotageKind kind)
        {
            // Only knockback items (bat hits, and serum throws via HandleCarryChanged) earn overboard credit.
            if (kind == SabotageKind.Bat)
                lastAttacker[victim] = (attacker, NetworkManager.ServerTime.Time);
            if (MissionBoard.TryKindFor(kind, out MissionKind mission))
                Record(attacker, mission);
        }

        private void HandleCoin(PlayerId player)
        {
            if (!Active)
                return;
            if (config.CoinPoints > 0)
                machine.AwardBonus(player, config.CoinPoints);
            Record(player, MissionKind.CollectCoins);
        }

        /// <summary>A carried player was thrown: whoever threw them gets the credit if they land in the water.</summary>
        private void HandleCarryChanged(PlayerId carrier, PlayerId target, bool carrying, bool thrown)
        {
            if (!carrying && thrown)
                lastAttacker[target] = (carrier, NetworkManager.ServerTime.Time);
        }

        /// <summary>The host's bounds guard saw a player drop into the water.</summary>
        public void ReportOverboard(PlayerId victim)
        {
            if (!IsServer || referee == null || config == null || !lastAttacker.TryGetValue(victim, out var credit))
                return;

            lastAttacker.Remove(victim);
            if (credit.attacker == victim || NetworkManager.ServerTime.Time - credit.time > config.OverboardCreditSeconds)
                return;

            Record(credit.attacker, MissionKind.Overboard);
        }

        private void Record(PlayerId player, MissionKind kind)
        {
            if (!Active || !board.Record(player, kind, out Mission finished))
                return;

            if (!machine.AwardBonus(player, finished.Reward))
                return;

            CompletedRpc(player.Value, finished.Kind, (ushort)finished.Reward);

            // There is always a next mission: a different one, straight away.
            board.Remove(player);
            if (config.TryPick(random, OverboardPossible, out MissionEntry next, finished.Kind))
                board.Assign(player, next);
        }

        /// <summary>Keeps the replicated list in step with the board.</summary>
        private void HandleBoardChanged(PlayerId player)
        {
            int index = -1;
            for (int i = 0; i < states.Count; i++)
            {
                if (states[i].PlayerValue == player.Value)
                    index = i;
            }

            if (!board.TryGet(player, out Mission mission))
            {
                if (index >= 0)
                    states.RemoveAt(index);
                return;
            }

            var state = new MissionState
            {
                PlayerValue = player.Value,
                Kind = mission.Kind,
                Target = (byte)Mathf.Min(mission.Target, byte.MaxValue),
                Progress = (byte)Mathf.Min(mission.Progress, byte.MaxValue),
                Reward = (ushort)Mathf.Min(mission.Reward, ushort.MaxValue)
            };
            if (index >= 0)
                states[index] = state;
            else
                states.Add(state);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void CompletedRpc(ulong player, MissionKind kind, ushort reward) => Completed?.Invoke(new PlayerId(player), kind, reward);
    }
}
