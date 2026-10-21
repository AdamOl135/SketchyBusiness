using System;
using System.Collections.Generic;
using Scrubble.Core;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// <see cref="INetworkSession"/> on top of Netcode for GameObjects. The transport is supplied by a
    /// <see cref="TransportConfiguratorBehaviour"/>, so this class stays the same for direct IP and Steam.
    /// On the host it also runs connection approval: protocol version, lobby size, and name sanitizing.
    /// </summary>
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkManager))]
    public sealed class NgoNetworkSession : NetworkSessionBehaviour
    {
        [SerializeField] private SessionConfig config;
        [SerializeField] private TransportConfiguratorBehaviour transportConfigurator;
        [SerializeField] private LocalIdentityProviderBehaviour identityProvider;

        private static readonly IReadOnlyList<SessionPlayer> NoPlayers = Array.Empty<SessionPlayer>();

        // Host only: approved-but-not-yet-connected players, and the authoritative connected set.
        private readonly Dictionary<ulong, SessionPlayer> pendingPlayers = new();
        private readonly Dictionary<ulong, SessionPlayer> serverPlayers = new();

        private NetworkManager networkManager;
        private SessionPlayerRegistry registry;
        private SessionState state = SessionState.Offline;
        private SessionRole role = SessionRole.None;
        private bool leaveRequested;
        private bool reachedConnected;

        public override event Action<SessionState> StateChanged;
        public override event Action PlayersChanged;
        public override event Action<SessionEndInfo> SessionEnded;

        /// <summary>Host only: raised when a player finishes connecting. Consumed by <see cref="SessionPlayerRegistry"/>.</summary>
        internal event Action<SessionPlayer> ServerPlayerAdded;

        /// <summary>Host only: raised when a player disconnects.</summary>
        internal event Action<ulong> ServerPlayerRemoved;

        internal IEnumerable<SessionPlayer> ServerPlayers => serverPlayers.Values;

        public override SessionState State => state;
        public override SessionRole Role => role;
        public override ulong LocalClientId => state == SessionState.Offline ? 0 : networkManager.LocalClientId;
        public override string TransportName => transportConfigurator != null ? transportConfigurator.DisplayName : "None";
        public override IReadOnlyList<SessionPlayer> Players => registry != null ? registry.Players : NoPlayers;

        public override int RoundTripMs
        {
            get
            {
                if (state != SessionState.Connected || role != SessionRole.Client)
                    return 0;
                return (int)networkManager.NetworkConfig.NetworkTransport.GetCurrentRtt(NetworkManager.ServerClientId);
            }
        }

        private void Awake()
        {
            networkManager = GetComponent<NetworkManager>();
        }

        private void OnEnable()
        {
            networkManager.ConnectionApprovalCallback = HandleConnectionApproval;
            networkManager.OnConnectionEvent += HandleConnectionEvent;
            networkManager.OnServerStarted += HandleServerStarted;
            networkManager.OnClientStopped += HandleClientStopped;
        }

        private void OnDisable()
        {
            if (networkManager == null)
                return;

            if (networkManager.ConnectionApprovalCallback == HandleConnectionApproval)
                networkManager.ConnectionApprovalCallback = null;
            networkManager.OnConnectionEvent -= HandleConnectionEvent;
            networkManager.OnServerStarted -= HandleServerStarted;
            networkManager.OnClientStopped -= HandleClientStopped;
        }

        private void OnApplicationQuit()
        {
            // Quitting is the local player's choice: leave properly so a quitting host tells clients why.
            Leave();
        }

        public override bool Host()
        {
            if (state != SessionState.Offline)
                return false;

            if (!transportConfigurator.TryConfigureHost(networkManager, out string errorKey))
            {
                SessionEnded?.Invoke(new SessionEndInfo(SessionEndReason.ConnectionFailed, errorKey));
                return false;
            }

            PrepareStart(SessionRole.Host);
            if (networkManager.StartHost())
                return true;

            FailStart();
            return false;
        }

        public override bool Join(string address)
        {
            if (state != SessionState.Offline)
                return false;

            if (!transportConfigurator.TryConfigureClient(networkManager, address, out string errorKey))
            {
                SessionEnded?.Invoke(new SessionEndInfo(SessionEndReason.ConnectionFailed, errorKey));
                return false;
            }

            PrepareStart(SessionRole.Client);
            if (networkManager.StartClient())
                return true;

            FailStart();
            return false;
        }

        public override void Leave()
        {
            if (state == SessionState.Offline || state == SessionState.ShuttingDown)
                return;

            leaveRequested = true;
            SetState(SessionState.ShuttingDown);

            if (networkManager.IsServer)
            {
                // Tell clients why they are being dropped; the queue is flushed before shutdown completes.
                var clientIds = new List<ulong>(networkManager.ConnectedClientsIds);
                foreach (ulong clientId in clientIds)
                {
                    if (clientId != NetworkManager.ServerClientId)
                        networkManager.DisconnectClient(clientId, DisconnectReasons.HostClosed);
                }
            }

            networkManager.Shutdown();
        }

        public override void Kick(ulong clientId)
        {
            if (!networkManager.IsServer || clientId == NetworkManager.ServerClientId)
                return;

            networkManager.DisconnectClient(clientId, DisconnectReasons.Kicked);
        }

        public override bool TryGetPlayer(ulong clientId, out SessionPlayer player)
        {
            foreach (SessionPlayer candidate in Players)
            {
                if (candidate.ClientId == clientId)
                {
                    player = candidate;
                    return true;
                }
            }

            player = default;
            return false;
        }

        internal void BindRegistry(SessionPlayerRegistry playerRegistry)
        {
            if (registry != null)
                registry.Changed -= RaisePlayersChanged;

            registry = playerRegistry;
            registry.Changed += RaisePlayersChanged;
            RaisePlayersChanged();
        }

        internal void UnbindRegistry(SessionPlayerRegistry playerRegistry)
        {
            if (registry != playerRegistry)
                return;

            registry.Changed -= RaisePlayersChanged;
            registry = null;
            RaisePlayersChanged();
        }

        private void PrepareStart(SessionRole newRole)
        {
            leaveRequested = false;
            reachedConnected = false;
            pendingPlayers.Clear();
            serverPlayers.Clear();

            var payload = new ConnectionPayload(config.ProtocolVersion, identityProvider.PlayerId, identityProvider.DisplayName);
            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.ConnectionData = payload.ToBytes();

            role = newRole;
            SetState(SessionState.Connecting);
        }

        private void FailStart()
        {
            role = SessionRole.None;
            SetState(SessionState.Offline);
            SessionEnded?.Invoke(new SessionEndInfo(SessionEndReason.ConnectionFailed, DisconnectReasons.StartFailed));
        }

        private void HandleConnectionApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            response.Pending = false;

            if (!ConnectionPayload.TryParse(request.Payload, config.MaxConnectionPayloadBytes, out ConnectionPayload payload))
            {
                Refuse(response, DisconnectReasons.InvalidPayload);
                return;
            }

            if (payload.ProtocolVersion != config.ProtocolVersion)
            {
                Refuse(response, DisconnectReasons.VersionMismatch);
                return;
            }

            bool isHostItself = request.ClientNetworkId == NetworkManager.ServerClientId;
            if (!isHostItself && serverPlayers.Count + pendingPlayers.Count >= config.MaxPlayers)
            {
                Refuse(response, DisconnectReasons.LobbyFull);
                return;
            }

            string fallbackName = $"Player {request.ClientNetworkId}";
            string displayName = TextSanitizer.SanitizeDisplayName(payload.DisplayName, config.MaxDisplayNameLength, fallbackName);
            pendingPlayers[request.ClientNetworkId] = new SessionPlayer(request.ClientNetworkId, payload.PlayerId, displayName);
            response.Approved = true;
        }

        private static void Refuse(NetworkManager.ConnectionApprovalResponse response, string reasonKey)
        {
            response.Approved = false;
            response.Reason = reasonKey;
        }

        private void HandleServerStarted()
        {
            if (role != SessionRole.Host)
                return;

            // The host's own connection may or may not raise a ClientConnected event; promote it here either way.
            PromotePending(NetworkManager.ServerClientId);
            reachedConnected = true;
            SetState(SessionState.Connected);
        }

        private void HandleConnectionEvent(NetworkManager manager, ConnectionEventData data)
        {
            switch (data.EventType)
            {
                case ConnectionEvent.ClientConnected:
                    if (manager.IsServer)
                        PromotePending(data.ClientId);
                    if (role == SessionRole.Client && data.ClientId == manager.LocalClientId)
                    {
                        reachedConnected = true;
                        SetState(SessionState.Connected);
                    }
                    break;

                case ConnectionEvent.ClientDisconnected:
                    if (manager.IsServer)
                    {
                        pendingPlayers.Remove(data.ClientId);
                        if (serverPlayers.Remove(data.ClientId))
                        {
                            Debug.Log($"[Session] Player left (client {data.ClientId}).");
                            ServerPlayerRemoved?.Invoke(data.ClientId);
                        }
                    }
                    break;
            }
        }

        private void PromotePending(ulong clientId)
        {
            if (!pendingPlayers.Remove(clientId, out SessionPlayer player))
                return;

            serverPlayers[clientId] = player;
            Debug.Log($"[Session] Player joined: {player.DisplayName} (client {clientId}).");
            ServerPlayerAdded?.Invoke(player);
        }

        private void HandleClientStopped(bool wasHost)
        {
            if (state == SessionState.Offline)
                return;

            string reasonKey = networkManager.DisconnectReason;
            SessionEndInfo info;
            if (leaveRequested)
                info = new SessionEndInfo(SessionEndReason.LocalShutdown, string.Empty);
            else if (!reachedConnected || wasHost)
                info = new SessionEndInfo(SessionEndReason.ConnectionFailed, reasonKey);
            else if (DisconnectReasons.IsHostDecision(reasonKey))
                info = new SessionEndInfo(SessionEndReason.DisconnectedByHost, reasonKey);
            else
                info = new SessionEndInfo(SessionEndReason.HostLeft, string.Empty);

            pendingPlayers.Clear();
            serverPlayers.Clear();
            role = SessionRole.None;
            SetState(SessionState.Offline);
            Debug.Log($"[Session] Ended: {info.Reason} {info.ReasonKey}");
            SessionEnded?.Invoke(info);
        }

        private void SetState(SessionState newState)
        {
            if (state == newState)
                return;

            state = newState;
            Debug.Log($"[Session] {role}: {state}");
            StateChanged?.Invoke(state);
        }

        private void RaisePlayersChanged() => PlayersChanged?.Invoke();
    }
}
