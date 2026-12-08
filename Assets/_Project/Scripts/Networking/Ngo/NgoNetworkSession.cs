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
    /// On the host it also runs connection approval: protocol version, player limit, bans,
    /// duplicate identities, and name sanitizing.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [DisallowMultipleComponent]
    [RequireComponent(typeof(NetworkManager))]
    public sealed class NgoNetworkSession : NetworkSessionBehaviour
    {
        [SerializeField] private SessionConfig config;
        [SerializeField] private TransportConfiguratorBehaviour transportConfigurator;
        [SerializeField] private LocalIdentityProviderBehaviour identityProvider;

        private static readonly IReadOnlyList<SessionPlayer> NoPlayers = Array.Empty<SessionPlayer>();

        // Host only: approved-but-not-yet-connected players, the authoritative connected set, and session bans.
        private readonly Dictionary<ulong, SessionPlayer> pendingPlayers = new();
        private readonly Dictionary<ulong, SessionPlayer> serverPlayers = new();
        private readonly HashSet<PlayerId> bannedPlayers = new();

        private NetworkManager networkManager;
        private SessionPlayerRegistry registry;
        private SessionState state = SessionState.Offline;
        private SessionRole role = SessionRole.None;
        private SessionAdvertisement advertisement;
        private SessionEndInfo? lastEnd;
        private int playerLimit;
        private bool leaveRequested;
        private bool reachedConnected;

        public override event Action<SessionState> StateChanged;
        public override event Action PlayersChanged;
        public override event Action<SessionEndInfo> SessionEnded;
        public override event Action JoinCodeChanged;

        /// <summary>Host only: raised when a player finishes connecting. Consumed by <see cref="SessionPlayerRegistry"/>.</summary>
        internal event Action<SessionPlayer> ServerPlayerAdded;

        /// <summary>Host only: raised when a player disconnects.</summary>
        internal event Action<ulong> ServerPlayerRemoved;

        internal IEnumerable<SessionPlayer> ServerPlayers => serverPlayers.Values;

        public override SessionState State => state;
        public override SessionRole Role => role;
        public override PlayerId LocalPlayerId => identityProvider.PlayerId;
        public override ulong LocalClientId => state == SessionState.Offline ? 0 : networkManager.LocalClientId;
        public override string TransportName => transportConfigurator != null ? transportConfigurator.DisplayName : "None";
        public override IReadOnlyList<SessionPlayer> Players => registry != null ? registry.Players : NoPlayers;
        public override int PlayerLimit => playerLimit;
        public override SessionAdvertisement Advertisement => advertisement;
        public override SessionEndInfo? LastEnd => lastEnd;

        public override string JoinCode =>
            role == SessionRole.Host && state == SessionState.Connected ? transportConfigurator.GetHostJoinCode() : string.Empty;

        public override int RoundTripMs
        {
            get
            {
                if (state != SessionState.Connected || role != SessionRole.Client || networkManager == null)
                    return 0;
                NetworkTransport transport = networkManager.NetworkConfig?.NetworkTransport;
                if (transport == null)
                    return 0;
                return (int)Math.Min(transport.GetCurrentRtt(transport.ServerClientId), int.MaxValue);
            }
        }

        public override int GetRoundTripMs(PlayerId player)
        {
            if (state != SessionState.Connected || networkManager == null)
                return 0;
            if (player == LocalPlayerId)
                return RoundTripMs;
            if (!networkManager.IsServer || !TryGetPlayer(player, out SessionPlayer sessionPlayer))
                return 0;
            if (sessionPlayer.ClientId == NetworkManager.ServerClientId)
                return 0;
            NetworkTransport transport = networkManager.NetworkConfig?.NetworkTransport;
            if (transport == null)
                return 0;
            return (int)Math.Min(transport.GetCurrentRtt(sessionPlayer.ClientId), int.MaxValue);
        }

        private void Awake()
        {
            networkManager = GetComponent<NetworkManager>();
            playerLimit = config.MaxPlayers;
        }

        private void OnEnable()
        {
            networkManager.ConnectionApprovalCallback = HandleConnectionApproval;
            networkManager.OnConnectionEvent += HandleConnectionEvent;
            networkManager.OnServerStarted += HandleServerStarted;
            networkManager.OnClientStopped += HandleClientStopped;
            transportConfigurator.JoinCodeChanged += RaiseJoinCodeChanged;
        }

        private void OnDisable()
        {
            if (transportConfigurator != null)
                transportConfigurator.JoinCodeChanged -= RaiseJoinCodeChanged;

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

            if (identityProvider == null || !identityProvider.PlayerId.IsValid)
            {
                End(new SessionEndInfo(SessionEndReason.ConnectionFailed, DisconnectReasons.InvalidPayload));
                return false;
            }

            if (!transportConfigurator.TryConfigureHost(networkManager, out string errorKey))
            {
                End(new SessionEndInfo(SessionEndReason.ConnectionFailed, errorKey));
                return false;
            }

            PrepareStart(SessionRole.Host);
            if (networkManager.StartHost())
                return true;

            if (state != SessionState.Offline)
                FailStart();
            return false;
        }

        public override bool Join(string joinCodeOrAddress)
        {
            if (state != SessionState.Offline)
                return false;

            if (identityProvider == null || !identityProvider.PlayerId.IsValid)
            {
                End(new SessionEndInfo(SessionEndReason.ConnectionFailed, DisconnectReasons.InvalidPayload));
                return false;
            }

            if (!transportConfigurator.TryConfigureClient(networkManager, joinCodeOrAddress, out string errorKey))
            {
                End(new SessionEndInfo(SessionEndReason.ConnectionFailed, errorKey));
                return false;
            }

            PrepareStart(SessionRole.Client);
            if (networkManager.StartClient())
                return true;

            if (state != SessionState.Offline)
                FailStart();
            return false;
        }

        public override void Leave()
        {
            if (state == SessionState.Offline || state == SessionState.ShuttingDown)
                return;

            leaveRequested = true;
            SetState(SessionState.ShuttingDown);

            if (!networkManager.IsServer && !networkManager.IsClient)
            {
                pendingPlayers.Clear();
                serverPlayers.Clear();
                advertisement = default;
                playerLimit = config.MaxPlayers;
                role = SessionRole.None;
                SetState(SessionState.Offline);
                End(new SessionEndInfo(SessionEndReason.LocalShutdown, string.Empty));
                return;
            }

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

        public override void Kick(PlayerId player)
        {
            if (!networkManager.IsServer || player == LocalPlayerId)
                return;

            bannedPlayers.Add(player);
            foreach (KeyValuePair<ulong, SessionPlayer> entry in serverPlayers)
            {
                if (entry.Value.PlayerId == player)
                {
                    networkManager.DisconnectClient(entry.Key, DisconnectReasons.Kicked);
                    return;
                }
            }
            foreach (KeyValuePair<ulong, SessionPlayer> entry in pendingPlayers)
            {
                if (entry.Value.PlayerId == player)
                {
                    pendingPlayers.Remove(entry.Key);
                    networkManager.DisconnectClient(entry.Key, DisconnectReasons.Kicked);
                    return;
                }
            }
        }

        public override void SetPlayerLimit(int limit)
        {
            playerLimit = Mathf.Clamp(limit, 2, SessionConfig.HardPlayerCap);
        }

        public override void SetAdvertisement(SessionAdvertisement newAdvertisement)
        {
            advertisement = newAdvertisement;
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
            bannedPlayers.Clear();
            advertisement = default;
            playerLimit = config.MaxPlayers;

            string displayName = TextSanitizer.SanitizeDisplayName(identityProvider.DisplayName, config.MaxDisplayNameLength, "Player");
            var payload = new ConnectionPayload(config.ProtocolVersion, identityProvider.PlayerId, displayName);
            networkManager.NetworkConfig.ConnectionApproval = true;
            networkManager.NetworkConfig.ConnectionData = payload.ToBytes();

            role = newRole;
            SetState(SessionState.Connecting);
        }

        private void FailStart()
        {
            role = SessionRole.None;
            SetState(SessionState.Offline);
            End(new SessionEndInfo(SessionEndReason.ConnectionFailed, DisconnectReasons.StartFailed));
        }

        private void HandleConnectionApproval(NetworkManager.ConnectionApprovalRequest request, NetworkManager.ConnectionApprovalResponse response)
        {
            response.CreatePlayerObject = false;
            response.Pending = false;

            if (!ConnectionPayload.TryParse(request.Payload, config.MaxConnectionPayloadBytes, out ConnectionPayload payload) || !payload.PlayerId.IsValid)
            {
                Refuse(response, DisconnectReasons.InvalidPayload);
                return;
            }

            if (payload.ProtocolVersion != config.ProtocolVersion)
            {
                Refuse(response, DisconnectReasons.VersionMismatch);
                return;
            }

            if (bannedPlayers.Contains(payload.PlayerId))
            {
                Refuse(response, DisconnectReasons.Banned);
                return;
            }

            if (IsKnownPlayer(payload.PlayerId))
            {
                Refuse(response, DisconnectReasons.DuplicatePlayer);
                return;
            }

            bool isHostItself = request.ClientNetworkId == NetworkManager.ServerClientId;
            if (!isHostItself && serverPlayers.Count + pendingPlayers.Count >= playerLimit)
            {
                Refuse(response, DisconnectReasons.LobbyFull);
                return;
            }

            string fallbackName = $"Player {request.ClientNetworkId}";
            string displayName = TextSanitizer.SanitizeDisplayName(payload.DisplayName, config.MaxDisplayNameLength, fallbackName);
            pendingPlayers[request.ClientNetworkId] = new SessionPlayer(request.ClientNetworkId, payload.PlayerId, displayName);
            response.Approved = true;
        }

        private bool IsKnownPlayer(PlayerId player)
        {
            foreach (SessionPlayer existing in serverPlayers.Values)
            {
                if (existing.PlayerId == player)
                    return true;
            }
            foreach (SessionPlayer existing in pendingPlayers.Values)
            {
                if (existing.PlayerId == player)
                    return true;
            }
            return false;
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
            RaiseJoinCodeChanged();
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

            if (bannedPlayers.Contains(player.PlayerId))
            {
                networkManager.DisconnectClient(clientId, DisconnectReasons.Banned);
                return;
            }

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
            else if (!reachedConnected)
                info = new SessionEndInfo(SessionEndReason.ConnectionFailed, reasonKey);
            else if (wasHost)
                info = new SessionEndInfo(SessionEndReason.Disconnected, reasonKey);
            else if (DisconnectReasons.IsHostDecision(reasonKey))
                info = new SessionEndInfo(SessionEndReason.DisconnectedByHost, reasonKey);
            else
                info = new SessionEndInfo(SessionEndReason.HostLeft, string.Empty);

            pendingPlayers.Clear();
            serverPlayers.Clear();
            advertisement = default;
            playerLimit = config.MaxPlayers;
            role = SessionRole.None;
            SetState(SessionState.Offline);
            End(info);
        }

        private void End(SessionEndInfo info)
        {
            lastEnd = info;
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

        private void RaiseJoinCodeChanged() => JoinCodeChanged?.Invoke();
    }
}
