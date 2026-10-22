using System.Collections.Generic;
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

        private readonly List<Button> listingButtons = new();
        private MatchSettings hostSettings;
        private string hostWords = string.Empty;
        private SessionServices services;

        private void Start()
        {
            services = SessionServices.Instance;
            if (services == null)
                return; // EnsureBootstrapped is loading the Bootstrap scene.

            // Launch flags (-name/-host/-join) first, so the fields show their effect.
            services.Launcher.Run();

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
