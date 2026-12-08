using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The lobby as a big window: the players and their ready state on the left, the join code (host), rules, Customize and Ready / Start on
    /// the right. It opens when the lobby starts; Esc or the Hide button closes it so players can walk around, and an "Open lobby" button or
    /// the L key (D-pad down on a gamepad) brings it back. The address picker only appears for the direct-IP transport.
    /// </summary>
    public sealed class LobbyPanel : PhasePanel
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private LobbySettingsView settingsView;
        [SerializeField] private UiWindow window;
        [SerializeField] private SettingsStyle style;
        [SerializeField] private MatchHud hud;
        [Tooltip("The top bar's Settings button, which opens the settings screen (the window's own Settings button forwards to it).")]
        [SerializeField] private Button settingsOpener;

        [Header("Players")]
        [Tooltip("Inactive template: a stripe with a Name and a Status text.")]
        [SerializeField] private GameObject playerRowTemplate;

        [Header("Left column buttons")]
        [SerializeField] private Button leaveButton;
        [SerializeField] private Button settingsButton;
        [Tooltip("Shown while the window is hidden.")]
        [SerializeField] private Button openButton;

        [Header("Join code (host)")]
        [SerializeField] private GameObject joinCodeGroup;
        [SerializeField] private TMP_Text joinCodeText;
        [SerializeField] private Button copyButton;
        [SerializeField] private TMP_Text copyButtonLabel;

        [Header("Direct IP address picker (host)")]
        [SerializeField] private GameObject addressGroup;
        [SerializeField] private ListPickerControl addressPicker;
        [SerializeField] private TMP_InputField customAddressField;
        [SerializeField] private TMP_Text addressHint;

        [Header("Start / ready")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyButtonLabel;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text noticeText;

        private readonly List<GameObject> playerRows = new();
        private readonly List<string> addresses = new();
        private bool scrollPending;
        private NetworkSessionBehaviour session;
        private DirectTransportConfigurator directTransport;

        protected override void OnEnable()
        {
            SessionServices services = SessionServices.Instance;
            if (services != null)
            {
                session = services.Session;
                directTransport = services.Transport as DirectTransportConfigurator;
                session.JoinCodeChanged += Refresh;
                session.PlayersChanged += Refresh;
            }
            roster.Changed += Refresh;
            Loc.LanguageChanged += Refresh;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            roster.Changed -= Refresh;
            Loc.LanguageChanged -= Refresh;
            if (session != null)
            {
                session.JoinCodeChanged -= Refresh;
                session.PlayersChanged -= Refresh;
            }
        }

        private void Start()
        {
            copyButton.onClick.AddListener(CopyJoinCode);
            startButton.onClick.AddListener(() => controller.StartMatch());
            readyButton.onClick.AddListener(ToggleReady);
            leaveButton.onClick.AddListener(hud.RequestLeave);
            settingsButton.onClick.AddListener(() => settingsOpener?.onClick.Invoke());
            openButton.onClick.AddListener(window.Open);
            window.Opened += () => scrollPending = true;
            addressPicker.Changed += HandleAddressPicked;
            customAddressField.onEndEdit.AddListener(HandleCustomAddress);
            playerRowTemplate.SetActive(false);
            PopulateAddresses();
        }

        protected override bool ShowsIn(MatchPhase phase) => phase == MatchPhase.Lobby;

        protected override void OnShown()
        {
            window.Close();
            window.Open();
        }

        protected override void OnHiding() => window.Close();

        private void Update()
        {
            if (!root.activeSelf)
                return;

            openButton.gameObject.SetActive(!window.IsOpen);

            // The rows are added after the window opened: scroll to the top once they exist.
            if (scrollPending && window.IsOpen)
            {
                scrollPending = false;
                Canvas.ForceUpdateCanvases();
                window.ScrollToTop();
            }

            Keyboard keyboard = Keyboard.current;
            Gamepad pad = Gamepad.current;
            bool openKey = keyboard != null && keyboard.lKey.wasPressedThisFrame && !TextInputFocus.IsTyping;
            bool openPad = pad != null && pad.dpad.down.wasPressedThisFrame;
            if (!window.IsOpen && !UiWindow.AnyOpen && !SettingsPanel.IsOpen && !ConfirmDialog.IsOpen && !TextInputFocus.GameplayPaused && (openKey || openPad))
                window.Open();
        }

        protected override void Redraw()
        {
            if (session == null)
                return;

            bool isHost = session.IsHost;
            MatchSettings settings = state.Settings;

            joinCodeGroup.SetActive(isHost);
            joinCodeText.text = session.JoinCode;
            addressGroup.SetActive(isHost && directTransport != null);
            if (directTransport != null)
                addressHint.text = string.Format(MatchText.DirectAddressHint, directTransport.Port);

            settingsView.Render(settings, state.CustomWordCount, isHost);
            RedrawPlayers();

            startButton.gameObject.SetActive(isHost);
            readyButton.gameObject.SetActive(!isHost);
            if (isHost)
            {
                StartError blocker = controller.GetStartBlocker();
                startButton.interactable = blocker == StartError.None;
                statusText.text = MatchText.StartBlocker(blocker, settings.WordChoices);
            }
            else
            {
                bool ready = roster.TryGet(session.LocalPlayerId, out RosterEntry entry) && entry.Ready;
                readyButtonLabel.text = ready ? MatchText.MarkNotReady : MatchText.MarkReady;
                statusText.text = MatchText.WaitingForHost;
            }

            noticeText.text = MatchText.LobbyNotice(state.LobbyReturnReason);
        }

        private void RedrawPlayers()
        {
            IReadOnlyList<RosterEntry> entries = roster.Entries;
            while (playerRows.Count < entries.Count)
            {
                GameObject row = Instantiate(playerRowTemplate, playerRowTemplate.transform.parent);
                row.SetActive(true);
                playerRows.Add(row);
            }
            for (int i = 0; i < playerRows.Count; i++)
            {
                bool used = i < entries.Count;
                playerRows[i].SetActive(used);
                if (!used)
                    continue;

                RosterEntry entry = entries[i];
                TMP_Text[] texts = playerRows[i].GetComponentsInChildren<TMP_Text>();
                string name = PlayerVisuals.NameOf(entry.PlayerId);
                bool local = session != null && entry.PlayerId == session.LocalPlayerId;
                texts[0].text = local ? Loc.Format("PlayerYou", name) : name;
                texts[1].text = entry.IsHost ? MatchText.HostLabel : entry.Ready ? MatchText.Ready : MatchText.NotReady;
                texts[1].color = entry.IsHost || entry.Ready ? style.accent : style.mutedText;
            }
        }

        private void ToggleReady()
        {
            bool ready = roster.TryGet(session.LocalPlayerId, out RosterEntry entry) && entry.Ready;
            controller.RequestSetReady(!ready);
        }

        private void CopyJoinCode()
        {
            GUIUtility.systemCopyBuffer = session.JoinCode;
            copyButtonLabel.text = MatchText.Copied;
            CancelInvoke(nameof(ResetCopyLabel));
            Invoke(nameof(ResetCopyLabel), 1.5f);
        }

        private void ResetCopyLabel() => copyButtonLabel.text = MatchText.Copy;

        private void PopulateAddresses()
        {
            if (directTransport == null)
                return;

            directTransport.RefreshAdvertisableAddresses();
            addresses.Clear();
            addresses.AddRange(directTransport.AdvertisableAddresses);
            addressPicker.SetOptions(addresses, Mathf.Max(0, addresses.IndexOf(directTransport.AdvertisedAddress)));
        }

        private void HandleAddressPicked(int index)
        {
            if (directTransport != null && index >= 0 && index < addresses.Count)
                directTransport.SetAdvertisedAddress(addresses[index]);
        }

        private void HandleCustomAddress(string text)
        {
            if (directTransport == null || string.IsNullOrWhiteSpace(text))
                return;
            if (!directTransport.SetAdvertisedAddress(text))
                customAddressField.SetTextWithoutNotify(string.Empty);
        }
    }
}
