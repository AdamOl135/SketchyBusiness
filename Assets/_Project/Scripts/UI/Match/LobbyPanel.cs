using System.Collections.Generic;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Lobby overlay: join code (host), settings, ready / start, and why we came back to the lobby.
    /// The address picker only appears for the direct-IP transport.
    /// </summary>
    public sealed class LobbyPanel : PhasePanel
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private LobbySettingsView settingsView;

        [Header("Join code (host)")]
        [SerializeField] private GameObject joinCodeGroup;
        [SerializeField] private TMP_Text joinCodeText;
        [SerializeField] private Button copyButton;
        [SerializeField] private TMP_Text copyButtonLabel;

        [Header("Direct IP address picker (host)")]
        [SerializeField] private GameObject addressGroup;
        [SerializeField] private TMP_Dropdown addressDropdown;
        [SerializeField] private TMP_InputField customAddressField;
        [SerializeField] private TMP_Text addressHint;

        [Header("Start / ready")]
        [SerializeField] private Button startButton;
        [SerializeField] private Button readyButton;
        [SerializeField] private TMP_Text readyButtonLabel;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text noticeText;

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
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            roster.Changed -= Refresh;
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
            addressDropdown.onValueChanged.AddListener(HandleAddressPicked);
            customAddressField.onEndEdit.AddListener(HandleCustomAddress);
            PopulateAddresses();
        }

        protected override bool ShowsIn(MatchPhase phase) => phase == MatchPhase.Lobby;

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
            IReadOnlyList<string> addresses = directTransport.AdvertisableAddresses;
            var options = new List<string>(addresses);
            addressDropdown.ClearOptions();
            addressDropdown.AddOptions(options);
            addressDropdown.SetValueWithoutNotify(Mathf.Max(0, options.IndexOf(directTransport.AdvertisedAddress)));
        }

        private void HandleAddressPicked(int index)
        {
            if (directTransport != null && index >= 0 && index < addressDropdown.options.Count)
                directTransport.SetAdvertisedAddress(addressDropdown.options[index].text);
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
