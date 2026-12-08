using System;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Networking;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// Host-side driver of the match. Owns the <see cref="MatchStateMachine"/>, feeds it players and
    /// requests, and mirrors its results to clients (state, roster, chat, secret words, drawer role,
    /// canvas clears). The game rules themselves live in Scrubble.Game; this class only translates between
    /// them and the network (PlayerId ↔ connection).
    /// </summary>
    public sealed class MatchController : NetworkBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private MatchChat chat;
        [SerializeField] private WordDelivery words;
        [SerializeField] private DrawerRole drawerRole;
        [SerializeField] private DrawingNetworkSync drawingSync;
        [SerializeField] private MatchRulesConfig rules;
        [SerializeField] private WordLibrary library;
        [Tooltip("Accessories players may wear (the host rejects unknown ones).")]
        [SerializeField] private AccessoryCatalog accessories;
        [Tooltip("The maps the host can pick from.")]
        [SerializeField] private MapCatalog maps;

        [Tooltip("Launch flag that makes a joining client ready up automatically (testing).")]
        [SerializeField] private string autoReadyFlag = "-ready";
        [Tooltip("Development aid: a host launched with this flag starts the match as soon as everyone is ready (for performance runs).")]
        [SerializeField] private string autoStartFlag = "-autostart";

        // Host only.
        private readonly Dictionary<PlayerId, string> knownNames = new();
        private readonly Dictionary<PlayerId, ushort> pings = new();
        private readonly Dictionary<PlayerId, PlayerAppearance> appearances = new();
        private readonly List<RosterEntry> rosterScratch = new();
        private readonly List<ulong> targetScratch = new();
        private readonly List<PlayerId> playerScratch = new();
        private MatchStateMachine machine;
        private WordPicker picker;
        private ChatProcessor chatProcessor;
        private string customWordsRaw = string.Empty;
        private int turnSerial;
        private float nextPingTime;
        private bool autoReadyPending;
        private bool autoStartPending;
        private bool appearancePending;
        private PlayerAppearance lastSentAppearance;

        private NetworkSessionBehaviour session;

        public string CustomWordsRaw => customWordsRaw;

        /// <summary>Host only: the authoritative match (null on clients and before spawning).</summary>
        internal MatchStateMachine Machine => machine;

        public override void OnNetworkSpawn()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;

            if (IsServer)
            {
                autoStartPending = CommandLineArgs.Has(autoStartFlag);
                ServerInitialize();
            }
            else if (CommandLineArgs.Has(autoReadyFlag))
            {
                autoReadyPending = true;
                roster.Changed += TryAutoReady;
                TryAutoReady();
            }

            // Our look: sent once we appear in the roster, and again whenever it is changed (Customize panel) or when returning to Lobby.
            appearancePending = true;
            roster.Changed += TrySendAppearance;
            state.Changed += HandleStateChangedForAppearance;
            PlayerSettingsStore.Changed += HandleLocalSettingsChanged;
            TrySendAppearance();
        }

        public override void OnNetworkDespawn()
        {
            roster.Changed -= TryAutoReady;
            autoReadyPending = false;
            roster.Changed -= TrySendAppearance;
            state.Changed -= HandleStateChangedForAppearance;
            PlayerSettingsStore.Changed -= HandleLocalSettingsChanged;
            appearancePending = false;
            appearances.Clear();

            if (machine == null)
                return;

            if (session != null)
                session.PlayersChanged -= SyncPlayers;
            UnsubscribeMachine();
            machine = null;
        }

        private void Update()
        {
            if (machine == null)
                return;

            machine.Tick();

            if (autoStartPending && machine.CanStart() == StartError.None)
            {
                autoStartPending = false;
                machine.TryStart();
            }

            if (Time.unscaledTime >= nextPingTime)
            {
                nextPingTime = Time.unscaledTime + rules.PingRefreshSeconds;
                RefreshPings();
            }
        }

        /// <summary>
        /// The host only learns about a client after the client finishes loading the scene, so requests sent
        /// from OnNetworkSpawn would be dropped. Wait until we appear in the roster before readying up.
        /// </summary>
        private void TryAutoReady()
        {
            if (!autoReadyPending || session == null || !roster.TryGet(session.LocalPlayerId, out _))
                return;

            autoReadyPending = false;
            roster.Changed -= TryAutoReady;
            RequestSetReady(true);
        }

        private void TrySendAppearance()
        {
            if (!appearancePending || session == null || !roster.TryGet(session.LocalPlayerId, out _))
                return;

            appearancePending = false;
            roster.Changed -= TrySendAppearance;
            SendAppearance(WithLaunchOverrides(PlayerSettingsStore.Current.Appearance));
        }

        /// <summary>Testing: -color RRGGBB and -accessory N override the saved look (like -name), builds and Editor alike.</summary>
        private static PlayerAppearance WithLaunchOverrides(PlayerAppearance appearance)
        {
            if (CommandLineArgs.TryGetValue("-color", out string hex) && PlayerAppearance.TryParseHex(hex, out uint rgb))
            {
                appearance.ColorRgb = rgb;
                appearance.HasColor = true;
            }
            if (CommandLineArgs.TryGetValue("-accessory", out string text) && byte.TryParse(text, out byte accessory))
                appearance.Accessory = accessory;
            return appearance;
        }

        private void HandleLocalSettingsChanged()
        {
            PlayerAppearance appearance = PlayerSettingsStore.Current.Appearance;
            if (!appearancePending && !appearance.Equals(lastSentAppearance))
                SendAppearance(appearance);
        }

        private void HandleStateChangedForAppearance()
        {
            if (appearancePending || session == null || !state.IsActive || state.Phase != MatchPhase.Lobby)
                return;
            PlayerAppearance desired = WithLaunchOverrides(PlayerSettingsStore.Current.Appearance);
            if (roster.TryGet(session.LocalPlayerId, out RosterEntry entry) && !entry.Appearance.Equals(desired))
                SendAppearance(desired);
        }

        private void SendAppearance(PlayerAppearance appearance)
        {
            lastSentAppearance = appearance;
            SetAppearanceRpc(appearance.ColorRgb, appearance.HasColor, appearance.Accessory);
        }

        // ---------- Client requests (any peer) ----------

        public void RequestSetReady(bool ready)
        {
            if (IsSpawned)
                SetReadyRpc(ready);
        }

        [Rpc(SendTo.Server)]
        private void SetReadyRpc(bool ready, RpcParams rpcParams = default)
        {
            if (machine != null && TryGetPlayerId(rpcParams.Receive.SenderClientId, out PlayerId player))
                machine.SetReady(player, ready);
        }

        /// <summary>
        /// A player's look. The first one is always taken (sent right after joining); changes after that only in the
        /// lobby, so nobody flickers colours mid-round. Unknown accessories are dropped.
        /// </summary>
        [Rpc(SendTo.Server)]
        private void SetAppearanceRpc(uint colorRgb, bool hasColor, byte accessory, RpcParams rpcParams = default)
        {
            if (machine == null || !TryGetPlayerId(rpcParams.Receive.SenderClientId, out PlayerId player))
                return;

            bool first = !appearances.ContainsKey(player);
            if (!first && machine.Phase != MatchPhase.Lobby)
                return;

            var appearance = new PlayerAppearance
            {
                ColorRgb = colorRgb & 0xFFFFFF,
                HasColor = hasColor,
                Accessory = accessories != null && accessories.IsValid(accessory) ? accessory : (byte)0
            };
            appearances[player] = appearance;
            PublishRoster();
        }

        // ---------- Host-only commands (called by the host's own UI) ----------

        public StartError GetStartBlocker() => machine?.CanStart() ?? StartError.NotInLobby;

        public StartError StartMatch() => machine?.TryStart() ?? StartError.NotInLobby;

        public void StepSetting(MatchSettingField field, int direction)
        {
            if (machine != null)
                ApplySettings(rules.Step(machine.Settings, field, direction));
        }

        public void SetCustomWordsOnly(bool customOnly)
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.CustomWordsOnly = customOnly;
            ApplySettings(settings);
        }

        public void SetChatFilterEnabled(bool enabled)
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.ChatFilterEnabled = enabled;
            ApplySettings(settings);
        }

        public void SetViewMode(ViewMode mode)
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.View = mode;
            ApplySettings(settings);
        }

        public void SetMap(int choice)
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.Map = MapChoice.Clamp(choice, maps.Count);
            ApplySettings(settings);
        }

        public void SetSabotageMode(SabotageMode mode)
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.Sabotage = mode;
            ApplySettings(settings);
        }

        public void CycleViewMode()
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.View = ViewModes.Next(settings.View);
            ApplySettings(settings);
        }

        public void CycleMap()
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.Map = MapChoice.Next(settings.Map, maps.Count);
            ApplySettings(settings);
        }

        public void CycleSabotageMode()
        {
            if (machine == null)
                return;
            MatchSettings settings = machine.Settings;
            settings.Sabotage = SabotageModes.Next(settings.Sabotage);
            ApplySettings(settings);
        }

        /// <summary>Parses, stores and applies the host's custom word list. Returns the number of valid words.</summary>
        public int SetCustomWords(string raw)
        {
            if (machine == null || machine.Phase != MatchPhase.Lobby)
                return picker?.CustomWordCount ?? 0;

            customWordsRaw = raw ?? string.Empty;
            picker.SetCustomWords(WordRules.ParseCustomWords(customWordsRaw, rules.MaxCustomWords));
            HostPreferencesStore.Save(machine.Settings, customWordsRaw);
            PublishState();
            return picker.CustomWordCount;
        }

        public void ReturnToLobby()
        {
            if (machine != null && machine.Phase != MatchPhase.Lobby)
                machine.ReturnToLobby(LobbyReturnReason.HostRequested);
        }

        public void Kick(PlayerId player)
        {
            if (machine != null)
                session.Kick(player);
        }

        // ---------- Called by MatchChat / WordDelivery RPC handlers on the host ----------

        internal void ServerChooseWord(ulong senderClientId, int index)
        {
            if (machine != null && TryGetPlayerId(senderClientId, out PlayerId player))
                machine.TryChooseWord(player, index);
        }

        internal void ServerHandleChat(ulong senderClientId, string text)
        {
            if (machine == null || !TryGetPlayerId(senderClientId, out PlayerId sender))
                return;

            ChatOutcome outcome = chatProcessor.Process(sender, text, NetworkManager.ServerTime.Time);
            switch (outcome.Kind)
            {
                case ChatOutcomeKind.RateLimited:
                    Deliver(new ChatLine(ChatLineKind.RateLimited, sender, string.Empty), ChatAudience.SenderOnly, sender);
                    break;

                case ChatOutcomeKind.BlockedLeak:
                    Deliver(new ChatLine(ChatLineKind.LeakBlocked, sender, string.Empty), ChatAudience.SenderOnly, sender);
                    break;

                case ChatOutcomeKind.Message:
                    ChatLineKind kind = outcome.Audience == ChatAudience.SolvedAndDrawer ? ChatLineKind.SolvedMessage : ChatLineKind.Message;
                    Deliver(new ChatLine(kind, sender, outcome.Text), outcome.Audience, sender);
                    if (outcome.IsCloseGuess)
                        Deliver(new ChatLine(ChatLineKind.CloseGuess, sender, string.Empty), ChatAudience.SenderOnly, sender);
                    break;

                // CorrectGuess: the machine's PlayerGuessed event already announced it. Dropped: ignore.
            }
        }

        // ---------- Host setup ----------

        private void ServerInitialize()
        {
            MatchSettings settings = rules.CreateDefaults();
            if (HostPreferencesStore.TryLoad(out MatchSettings saved, out string savedWords))
            {
                settings = rules.Clamp(saved);
                customWordsRaw = savedWords;
            }

            int seed = Environment.TickCount;
            WordPack pack = library.GetPack(settings.LanguageCode);
            picker = new WordPicker(pack != null ? pack.Words : null, new System.Random(seed ^ 0x5EED));
            picker.SetCustomWords(WordRules.ParseCustomWords(customWordsRaw, rules.MaxCustomWords));

            machine = new MatchStateMachine(session.LocalPlayerId, settings, picker, () => NetworkManager.ServerTime.Time, seed, rules.Scoring);
            var limiter = new ChatRateLimiter(rules.RateLimitMessages, rules.RateLimitWindowSeconds);
            chatProcessor = new ChatProcessor(machine, ChatFilter.FromListText(library.GetAllFilterText()), limiter, rules.MaxChatLength);

            SubscribeMachine();
            session.PlayersChanged += SyncPlayers;
            session.SetPlayerLimit(settings.MaxPlayers);
            turnSerial = 0;

            SyncPlayers();
            PublishState();
            UpdateAdvertisement();
        }

        private void SubscribeMachine()
        {
            machine.PhaseChanged += HandlePhaseChanged;
            machine.RosterChanged += PublishRoster;
            machine.SettingsChanged += HandleSettingsChanged;
            machine.HintChanged += PublishState;
            machine.WordChoicesOffered += HandleWordChoicesOffered;
            machine.WordRevealed += HandleWordRevealed;
            machine.PlayerGuessed += HandlePlayerGuessed;
            machine.TurnEnded += HandleTurnEnded;
            machine.CanvasClearRequested += drawingSync.ServerClearCanvas;
        }

        private void UnsubscribeMachine()
        {
            machine.PhaseChanged -= HandlePhaseChanged;
            machine.RosterChanged -= PublishRoster;
            machine.SettingsChanged -= HandleSettingsChanged;
            machine.HintChanged -= PublishState;
            machine.WordChoicesOffered -= HandleWordChoicesOffered;
            machine.WordRevealed -= HandleWordRevealed;
            machine.PlayerGuessed -= HandlePlayerGuessed;
            machine.TurnEnded -= HandleTurnEnded;
            machine.CanvasClearRequested -= drawingSync.ServerClearCanvas;
        }

        private void ApplySettings(MatchSettings settings)
        {
            machine.TrySetSettings(rules.Clamp(settings));
        }

        // ---------- Players ----------

        private void SyncPlayers()
        {
            if (machine == null)
                return;

            playerScratch.Clear();
            playerScratch.AddRange(machine.Players);
            foreach (PlayerId existing in playerScratch)
            {
                if (session.TryGetPlayer(existing, out _))
                    continue;

                knownNames.TryGetValue(existing, out string name);
                machine.RemovePlayer(existing);
                pings.Remove(existing);
                appearances.Remove(existing);
                Deliver(new ChatLine(ChatLineKind.PlayerLeft, existing, name), ChatAudience.Everyone, existing);
            }

            foreach (SessionPlayer player in session.Players)
            {
                knownNames[player.PlayerId] = player.DisplayName;
                if (machine.IsPlayer(player.PlayerId))
                    continue;

                machine.AddPlayer(player.PlayerId);
                Deliver(new ChatLine(ChatLineKind.PlayerJoined, player.PlayerId, player.DisplayName), ChatAudience.Everyone, player.PlayerId);
            }
        }

        private void RefreshPings()
        {
            foreach (SessionPlayer player in session.Players)
            {
                int rtt = session.GetRoundTripMs(player.PlayerId);
                pings[player.PlayerId] = (ushort)Math.Clamp(rtt, 0, ushort.MaxValue);
            }
            PublishRoster();
        }

        // ---------- Machine events ----------

        private void HandlePhaseChanged()
        {
            ulong drawerClient = DrawerRole.NoDrawer;
            if (machine.Phase == MatchPhase.Drawing && TryGetClientId(machine.Drawer, out ulong clientId))
                drawerClient = clientId;
            drawerRole.AssignDrawer(drawerClient);

            PublishState();
            PublishRoster(); // Saboteur flags end with the turn; turn points reset with the next one.
            UpdateAdvertisement();
        }

        private void HandleSettingsChanged()
        {
            session.SetPlayerLimit(machine.Settings.MaxPlayers);
            HostPreferencesStore.Save(machine.Settings, customWordsRaw);
            PublishState();
        }

        private void HandleWordChoicesOffered(PlayerId drawer, IReadOnlyList<string> choices)
        {
            turnSerial++;
            PublishState();
            if (TryGetClientId(drawer, out ulong clientId))
                words.ServerSendChoices(clientId, choices, turnSerial);
        }

        private void HandleWordRevealed(PlayerId player, string word)
        {
            if (TryGetClientId(player, out ulong clientId))
                words.ServerSendSecret(clientId, word, turnSerial);
        }

        private void HandlePlayerGuessed(PlayerId player, int points)
        {
            Deliver(new ChatLine(ChatLineKind.Guessed, player, points.ToString()), ChatAudience.Everyone, player);
        }

        private void HandleTurnEnded(string word, TurnEndReason reason)
        {
            if (!string.IsNullOrEmpty(word))
                Deliver(new ChatLine(ChatLineKind.WordWas, default, word), ChatAudience.Everyone, default);
        }

        // ---------- Publishing ----------

        private void PublishState()
        {
            if (machine == null)
                return;
            knownNames.TryGetValue(machine.Drawer, out string drawerName);
            state.ServerPublish(machine, turnSerial, picker.CustomWordCount, ResolveActiveMap(), drawerName);
        }

        private int activeMap;
        private MatchPhase lastPublishedPhase = MatchPhase.Lobby;

        /// <summary>
        /// The map everyone has loaded: the host's pick, or for Random one drawn when the match leaves the lobby (so the lobby
        /// keeps showing the map people are already standing in).
        /// </summary>
        private int ResolveActiveMap()
        {
            int choice = MapChoice.Clamp(machine.Settings.Map, maps.Count);
            if (choice != MapChoice.Random)
                activeMap = choice;
            else if (machine.Phase != MatchPhase.Lobby && lastPublishedPhase == MatchPhase.Lobby)
                activeMap = MapChoice.Resolve(choice, maps.Count, new System.Random());
            activeMap = Mathf.Clamp(activeMap, 0, Mathf.Max(0, maps.Count - 1));
            lastPublishedPhase = machine.Phase;
            return activeMap;
        }

        private void PublishRoster()
        {
            if (machine == null)
                return;

            rosterScratch.Clear();
            foreach (PlayerId player in machine.Players)
            {
                pings.TryGetValue(player, out ushort ping);
                appearances.TryGetValue(player, out PlayerAppearance appearance);
                rosterScratch.Add(new RosterEntry
                {
                    PlayerIdValue = player.Value,
                    IsHost = player == machine.HostId,
                    Ready = machine.IsReady(player),
                    Guessed = machine.HasGuessed(player),
                    Saboteur = machine.IsSaboteur(player),
                    Score = machine.ScoreOf(player),
                    TurnPoints = machine.TurnPointsOf(player),
                    PingMs = ping,
                    ColorRgb = appearance.ColorRgb,
                    HasColor = appearance.HasColor,
                    Accessory = appearance.Accessory
                });
            }
            roster.ServerSync(rosterScratch);
        }

        private void UpdateAdvertisement()
        {
            knownNames.TryGetValue(machine.HostId, out string hostName);
            session.SetAdvertisement(new SessionAdvertisement($"{hostName}'s game", machine.Phase != MatchPhase.Lobby));
        }

        private void Deliver(ChatLine line, ChatAudience audience, PlayerId sender)
        {
            targetScratch.Clear();
            foreach (SessionPlayer player in session.Players)
            {
                bool include = audience switch
                {
                    ChatAudience.Everyone => true,
                    ChatAudience.SenderOnly => player.PlayerId == sender,
                    ChatAudience.SolvedAndDrawer => player.PlayerId == machine.Drawer || machine.HasGuessed(player.PlayerId),
                    _ => false
                };
                if (include)
                    targetScratch.Add(player.ClientId);
            }
            chat.ServerDeliver(line, targetScratch);
        }

        private bool TryGetPlayerId(ulong clientId, out PlayerId player)
        {
            bool found = session.TryGetPlayerByClientId(clientId, out SessionPlayer sessionPlayer);
            player = sessionPlayer.PlayerId;
            return found;
        }

        private bool TryGetClientId(PlayerId player, out ulong clientId)
        {
            bool found = session.TryGetPlayer(player, out SessionPlayer sessionPlayer);
            clientId = sessionPlayer.ClientId;
            return found;
        }
    }
}
