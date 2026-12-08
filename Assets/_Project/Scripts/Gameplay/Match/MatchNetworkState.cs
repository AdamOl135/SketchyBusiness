using System;
using Scrubble.Core;
using Scrubble.Game;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// The match state every client may know, mirrored from the host's <see cref="MatchStateMachine"/>.
    /// The secret word is deliberately absent. Timers are a single "phase ends at server time" value,
    /// so clients count down locally and late joiners see the right time.
    /// </summary>
    public sealed class MatchNetworkState : NetworkBehaviour
    {
        // Declared before phase so map swaps, drawer, turnSerial and drawerName apply before phase change callbacks fire.
        private readonly NetworkVariable<int> activeMap = new();
        private readonly NetworkVariable<double> phaseEndsAt = new();
        private readonly NetworkVariable<int> roundIndex = new();
        private readonly NetworkVariable<int> turnSerial = new();
        private readonly NetworkVariable<ulong> drawer = new();
        private readonly NetworkVariable<FixedString64Bytes> drawerName = new();
        private readonly NetworkVariable<FixedString128Bytes> hintMask = new();
        private readonly NetworkVariable<FixedString128Bytes> lastWord = new();
        private readonly NetworkVariable<TurnEndReason> lastTurnEndReason = new();
        private readonly NetworkVariable<LobbyReturnReason> lobbyReturnReason = new();
        private readonly NetworkVariable<NetMatchSettings> settings = new();
        private readonly NetworkVariable<int> customWordCount = new();
        private readonly NetworkVariable<MatchPhase> phase = new(MatchPhase.Lobby);

        /// <summary>Raised on every peer when any mirrored value changes.</summary>
        public event Action Changed;

        public MatchPhase Phase => phase.Value;
        public double PhaseEndsAt => phaseEndsAt.Value;
        public int RoundIndex => roundIndex.Value;
        /// <summary>Increments with every turn; tags word choices and secret words so stale ones are ignored.</summary>
        public int TurnSerial => turnSerial.Value;
        public PlayerId Drawer => new(drawer.Value);
        /// <summary>Snapshot of the drawer's display name so results still show it if the drawer leaves mid-turn.</summary>
        public string DrawerName => drawerName.Value.ToString();
        public string HintMask => hintMask.Value.ToString();
        public string LastWord => lastWord.Value.ToString();
        public TurnEndReason LastTurnEndReason => lastTurnEndReason.Value;
        public LobbyReturnReason LobbyReturnReason => lobbyReturnReason.Value;
        public MatchSettings Settings => settings.Value.ToSettings();
        public int CustomWordCount => customWordCount.Value;
        /// <summary>Index of the map every peer has loaded (the host resolves Random).</summary>
        public int ActiveMap => activeMap.Value;
        public bool IsActive => IsSpawned;

        public float RemainingSeconds =>
            IsSpawned && phaseEndsAt.Value > 0 ? (float)Math.Max(0, phaseEndsAt.Value - NetworkManager.ServerTime.Time) : 0f;

        public override void OnNetworkSpawn()
        {
            activeMap.OnValueChanged += OnIntChanged;
            phaseEndsAt.OnValueChanged += OnDoubleChanged;
            roundIndex.OnValueChanged += OnIntChanged;
            turnSerial.OnValueChanged += OnIntChanged;
            drawer.OnValueChanged += OnUlongChanged;
            drawerName.OnValueChanged += OnShortStringChanged;
            hintMask.OnValueChanged += OnStringChanged;
            lastWord.OnValueChanged += OnStringChanged;
            lastTurnEndReason.OnValueChanged += OnTurnEndChanged;
            lobbyReturnReason.OnValueChanged += OnLobbyReturnChanged;
            settings.OnValueChanged += OnSettingsChanged;
            customWordCount.OnValueChanged += OnIntChanged;
            phase.OnValueChanged += OnPhaseChanged;
            Changed?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            activeMap.OnValueChanged -= OnIntChanged;
            phaseEndsAt.OnValueChanged -= OnDoubleChanged;
            roundIndex.OnValueChanged -= OnIntChanged;
            turnSerial.OnValueChanged -= OnIntChanged;
            drawer.OnValueChanged -= OnUlongChanged;
            drawerName.OnValueChanged -= OnShortStringChanged;
            hintMask.OnValueChanged -= OnStringChanged;
            lastWord.OnValueChanged -= OnStringChanged;
            lastTurnEndReason.OnValueChanged -= OnTurnEndChanged;
            lobbyReturnReason.OnValueChanged -= OnLobbyReturnChanged;
            settings.OnValueChanged -= OnSettingsChanged;
            customWordCount.OnValueChanged -= OnIntChanged;
            phase.OnValueChanged -= OnPhaseChanged;
        }

        /// <summary>Host only: copy the machine's public state (supporting fields before phase so listeners see consistent state).</summary>
        internal void ServerPublish(MatchStateMachine machine, int serial, int customWords, int map, string currentDrawerName = null)
        {
            activeMap.Value = map;
            phaseEndsAt.Value = machine.PhaseEndsAt;
            roundIndex.Value = machine.RoundIndex;
            turnSerial.Value = serial;
            drawer.Value = machine.Drawer.Value;
            drawerName.Value = ToFixed64(currentDrawerName);
            hintMask.Value = ToFixed(machine.HintMask);
            lastWord.Value = ToFixed(machine.Phase == MatchPhase.TurnResults ? machine.LastWord : string.Empty);
            lastTurnEndReason.Value = machine.LastTurnEndReason;
            lobbyReturnReason.Value = machine.LastLobbyReturnReason;
            settings.Value = NetMatchSettings.From(machine.Settings);
            customWordCount.Value = customWords;
            phase.Value = machine.Phase;
        }

        private static FixedString64Bytes ToFixed64(string text)
        {
            var value = new FixedString64Bytes();
            value.CopyFromTruncated(text ?? string.Empty);
            return value;
        }

        private static FixedString128Bytes ToFixed(string text)
        {
            var value = new FixedString128Bytes();
            value.CopyFromTruncated(text ?? string.Empty);
            return value;
        }

        private void OnPhaseChanged(MatchPhase previous, MatchPhase current)
        {
            Debug.Log($"[Match] {previous} -> {current} (round {roundIndex.Value + 1}, turn {turnSerial.Value})");
            Changed?.Invoke();
        }
        private void OnDoubleChanged(double previous, double current) => Changed?.Invoke();
        private void OnIntChanged(int previous, int current) => Changed?.Invoke();
        private void OnUlongChanged(ulong previous, ulong current) => Changed?.Invoke();
        private void OnShortStringChanged(FixedString64Bytes previous, FixedString64Bytes current) => Changed?.Invoke();
        private void OnStringChanged(FixedString128Bytes previous, FixedString128Bytes current) => Changed?.Invoke();
        private void OnTurnEndChanged(TurnEndReason previous, TurnEndReason current) => Changed?.Invoke();
        private void OnLobbyReturnChanged(LobbyReturnReason previous, LobbyReturnReason current) => Changed?.Invoke();
        private void OnSettingsChanged(NetMatchSettings previous, NetMatchSettings current) => Changed?.Invoke();
    }
}
