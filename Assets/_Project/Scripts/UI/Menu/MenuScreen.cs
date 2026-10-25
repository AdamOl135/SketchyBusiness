using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Offline main menu: name, host, join by code (or ip:port), and games found on the LAN.
    /// Only uses the abstract session and session browser, so Steam slots in without changing it.
    /// </summary>
    public sealed class MenuScreen : MonoBehaviour
    {
        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private TMP_InputField joinField;
        [SerializeField] private Button hostButton;
        [Tooltip("Cycles the camera rule for the lobby you are about to host (third / first person).")]
        [SerializeField] private Button viewButton;
        [SerializeField] private TMP_Text viewLabel;
        [SerializeField] private MatchRulesConfig rules;
        [SerializeField] private Button joinButton;
        [SerializeField] private TMP_Text statusText;

        [Header("LAN games")]
        [SerializeField] private Transform listingContainer;
        [Tooltip("Inactive template; its first TMP_Text child shows the listing.")]
        [SerializeField] private Button listingTemplate;
        [SerializeField] private TMP_Text noListingsText;

        [Header("Home screen")]
        [SerializeField] private Button homeHostButton;
        [SerializeField] private Button homeJoinButton;
        [SerializeField] private Button homeCreditsButton;
        [SerializeField] private Button homeQuitButton;
        [SerializeField] private Button discordButton;
        [Tooltip("Opened by the Discord text on the home screen; nothing happens while it is empty.")]
        [SerializeField] private string discordUrl = string.Empty;
        [Tooltip("The five entries; hidden while a panel is open.")]
        [SerializeField] private GameObject homeItems;
        [SerializeField] private GameObject playPanel;
        [SerializeField] private TMP_Text playTitle;
        [SerializeField] private GameObject hostGroup;
        [SerializeField] private GameObject joinGroup;
        [SerializeField] private GameObject creditsPanel;
        [SerializeField] private Button[] backButtons;

        private readonly List<Button> listingButtons = new();
        private MatchSettings hostSettings;
        private string hostWords = string.Empty;
        private SessionServices services;

        private void Start()
        {
            WireHomeScreen();
            services = SessionServices.Instance;
            if (services == null)
                return; // EnsureBootstrapped is loading the Bootstrap scene.

            // Launch flags (-name/-host/-join) first, so the fields show their effect.
            services.Launcher.Run();

            // Coming back after a failed or ended session: show the message where it belongs.
            if (services.Session.State == SessionState.Connecting || services.Session.LastEnd.HasValue)
                ShowPlay(host: false);

            nameField.text = services.Identity.DisplayName;
            nameField.interactable = services.Identity.AllowsCustomName;
            nameField.characterLimit = services.Config.MaxDisplayNameLength;
            listingTemplate.gameObject.SetActive(false);

            // The host's saved rules (the view rule is chosen here, before the lobby exists).
            if (HostPreferencesStore.TryLoad(out MatchSettings saved, out string words))
            {
                hostSettings = rules.Clamp(saved);
                hostWords = words;
            }
            else
            {
                hostSettings = rules.CreateDefaults();
            }
            viewButton.onClick.AddListener(HandleCycleView);
            RefreshView();

            hostButton.onClick.AddListener(HandleHost);
            joinButton.onClick.AddListener(HandleJoin);
            joinField.onSubmit.AddListener(_ => HandleJoin());

            services.Session.StateChanged += HandleStateChanged;
            services.Session.SessionEnded += HandleSessionEnded;
            services.Browser.ListingsChanged += RebuildListings;
            services.Browser.StartBrowsing();

            statusText.text = services.Session.State == SessionState.Connecting
                ? SessionMessages.ConnectingGeneric
                : services.Session.LastEnd.HasValue ? SessionMessages.Describe(services.Session.LastEnd.Value) : string.Empty;
            RebuildListings();
            Refresh();
        }

        private void WireHomeScreen()
        {
            homeHostButton.onClick.AddListener(() => ShowPlay(host: true));
            homeJoinButton.onClick.AddListener(() => ShowPlay(host: false));
            homeCreditsButton.onClick.AddListener(ShowCredits);
            homeQuitButton.onClick.AddListener(Quit);
            discordButton.onClick.AddListener(() =>
            {
                if (!string.IsNullOrWhiteSpace(discordUrl))
                    Application.OpenURL(discordUrl);
            });
            foreach (Button back in backButtons)
                back.onClick.AddListener(ShowHome);
            ShowHome();
        }

        private void ShowHome()
        {
            homeItems.SetActive(true);
            playPanel.SetActive(false);
            creditsPanel.SetActive(false);
        }

        private void ShowPlay(bool host)
        {
            homeItems.SetActive(false);
            creditsPanel.SetActive(false);
            playPanel.SetActive(true);
            hostGroup.SetActive(host);
            joinGroup.SetActive(!host);
            playTitle.text = host ? MatchText.HomeHostGame : MatchText.HomeJoinGame;
        }

        private void ShowCredits()
        {
            homeItems.SetActive(false);
            playPanel.SetActive(false);
            creditsPanel.SetActive(true);
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void Update()
        {
            // Escape goes back from a panel to the home screen (unless a text field is being edited).
            var keyboard = UnityEngine.InputSystem.Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !TextInputFocus.IsTyping && !homeItems.activeSelf)
                ShowHome();
        }

        private void OnDestroy()
        {
            if (services == null)
                return;

            services.Session.StateChanged -= HandleStateChanged;
            services.Session.SessionEnded -= HandleSessionEnded;
            services.Browser.ListingsChanged -= RebuildListings;
            services.Browser.StopBrowsing();
        }

        private void HandleCycleView()
        {
            hostSettings.View = ViewModes.Next(hostSettings.View);
            HostPreferencesStore.Save(hostSettings, hostWords);
            RefreshView();
        }

        private void RefreshView() => viewLabel.text = MatchText.ViewButton(hostSettings.View);

        private void HandleHost()
        {
            services.Identity.SetDisplayName(nameField.text);
            if (services.Session.Host())
                statusText.text = SessionMessages.StartingHost;
        }

        private void HandleJoin()
        {
            string target = joinField.text.Trim();
            if (target.Length == 0 || services.Session.State != SessionState.Offline)
                return;

            services.Identity.SetDisplayName(nameField.text);
            if (services.Session.Join(target))
                statusText.text = string.Format(SessionMessages.Connecting, target);
        }

        private void HandleStateChanged(SessionState state) => Refresh();

        private void HandleSessionEnded(SessionEndInfo info)
        {
            statusText.text = SessionMessages.Describe(info);
            Refresh();
        }

        private void Refresh()
        {
            bool offline = services.Session.State == SessionState.Offline;
            hostButton.interactable = offline;
            joinButton.interactable = offline;
            nameField.interactable = offline && services.Identity.AllowsCustomName;
            joinField.interactable = offline;
        }

        private void RebuildListings()
        {
            foreach (Button button in listingButtons)
                Destroy(button.gameObject);
            listingButtons.Clear();

            foreach (SessionListing listing in services.Browser.Listings)
            {
                Button button = Instantiate(listingTemplate, listingContainer);
                button.gameObject.SetActive(true);
                button.GetComponentInChildren<TMP_Text>().text = SessionMessages.DescribeListing(listing);
                string address = listing.JoinAddress;
                button.onClick.AddListener(() =>
                {
                    joinField.text = address;
                    HandleJoin();
                });
                listingButtons.Add(button);
            }

            noListingsText.gameObject.SetActive(listingButtons.Count == 0);
        }
    }
}
