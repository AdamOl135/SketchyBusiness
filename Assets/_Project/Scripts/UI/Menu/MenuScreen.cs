using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Networking;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Offline main menu: the home screen and its big windows. Host game (name, character, camera rule), Join game (name, join code or
    /// ip:port, games found on the LAN) and Credits each open as a window of their own over the home screen.
    /// Only uses the abstract session and session browser, so alternative transports slot in without changing it.
    /// </summary>
    public sealed class MenuScreen : MonoBehaviour
    {
        [Header("Host window")]
        [SerializeField] private UiWindow hostWindow;
        [SerializeField] private TMP_InputField hostNameField;
        [SerializeField] private Button hostButton;
        [Tooltip("Picks the camera rule for the lobby you are about to host (third / first person).")]
        [SerializeField] private StepperControl viewStepper;
        [SerializeField] private MatchRulesConfig rules;
        [SerializeField] private TMP_Text hostStatusText;
        [Tooltip("The live picture of your character in the host window.")]
        [SerializeField] private AvatarPreview preview;
        [SerializeField] private RawImage hostPreviewImage;
        [SerializeField] private CustomizePanel customizePanel;

        [Header("Join window")]
        [SerializeField] private UiWindow joinWindow;
        [SerializeField] private TMP_InputField joinNameField;
        [SerializeField] private TMP_InputField joinField;
        [SerializeField] private Button joinButton;
        [SerializeField] private TMP_Text joinStatusText;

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
        [SerializeField] private UiWindow creditsWindow;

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

            foreach (TMP_InputField field in new[] { hostNameField, joinNameField })
            {
                field.text = services.Identity.DisplayName;
                field.interactable = services.Identity.AllowsCustomName;
                field.characterLimit = services.Config.MaxDisplayNameLength;
            }
            hostNameField.onValueChanged.AddListener(text => joinNameField.SetTextWithoutNotify(text));
            joinNameField.onValueChanged.AddListener(text => hostNameField.SetTextWithoutNotify(text));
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
            viewStepper.SetOptions(new[] { MatchText.ViewOption(ViewMode.ThirdPerson), MatchText.ViewOption(ViewMode.FirstPerson) }, (int)hostSettings.View);
            viewStepper.Changed += HandleViewChanged;
            Loc.LanguageChanged += HandleLanguageChanged;

            hostButton.onClick.AddListener(HandleHost);
            joinButton.onClick.AddListener(HandleJoin);
            joinField.onSubmit.AddListener(_ => HandleJoin());

            services.Session.StateChanged += HandleStateChanged;
            services.Session.SessionEnded += HandleSessionEnded;
            services.Browser.ListingsChanged += RebuildListings;
            services.Browser.StartBrowsing();

            SetStatus(services.Session.State == SessionState.Connecting
                ? SessionMessages.ConnectingGeneric
                : services.Session.LastEnd.HasValue ? SessionMessages.Describe(services.Session.LastEnd.Value) : string.Empty);
            RebuildListings();
            Refresh();
        }

        private void WireHomeScreen()
        {
            homeHostButton.onClick.AddListener(() => ShowPlay(host: true));
            homeJoinButton.onClick.AddListener(() => ShowPlay(host: false));
            homeCreditsButton.onClick.AddListener(creditsWindow.Open);
            homeQuitButton.onClick.AddListener(Quit);
            discordButton.onClick.AddListener(() =>
            {
                if (!string.IsNullOrWhiteSpace(discordUrl))
                    Application.OpenURL(discordUrl);
            });

            hostPreviewImage.texture = preview.Texture;

            // The character picture only renders while the host window shows it (and again after Customize closed over it).
            hostWindow.Opened += ShowHostPreview;
            hostWindow.Closed += preview.Hide;
            customizePanel.Closed += ShowHostPreview;
        }

        private void ShowPlay(bool host)
        {
            if (host)
                hostWindow.Open();
            else
                joinWindow.Open();
        }

        private void ShowHostPreview()
        {
            if (!hostWindow.IsOpen)
                return;
            customizePanel.ShowSavedLook();
        }

        private static void Quit()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        private void OnDestroy()
        {
            Loc.LanguageChanged -= HandleLanguageChanged;
            if (services == null)
                return;

            services.Session.StateChanged -= HandleStateChanged;
            services.Session.SessionEnded -= HandleSessionEnded;
            services.Browser.ListingsChanged -= RebuildListings;
            services.Browser.StopBrowsing();
        }

        private void HandleViewChanged(int index)
        {
            hostSettings.View = (ViewMode)index;
            HostPreferencesStore.Save(hostSettings, hostWords);
        }

        private void HandleLanguageChanged() =>
            viewStepper.SetOptions(new[] { MatchText.ViewOption(ViewMode.ThirdPerson), MatchText.ViewOption(ViewMode.FirstPerson) }, (int)hostSettings.View);

        private void SetStatus(string text)
        {
            hostStatusText.text = text;
            joinStatusText.text = text;
        }

        private void HandleHost()
        {
            services.Identity.SetDisplayName(hostNameField.text);
            if (services.Session.Host())
                SetStatus(SessionMessages.StartingHost);
        }

        private void HandleJoin()
        {
            string target = joinField.text.Trim();
            if (target.Length == 0 || services.Session.State != SessionState.Offline)
                return;

            services.Identity.SetDisplayName(joinNameField.text);
            if (services.Session.Join(target))
                SetStatus(string.Format(SessionMessages.Connecting, target));
        }

        private void HandleStateChanged(SessionState state) => Refresh();

        private void HandleSessionEnded(SessionEndInfo info)
        {
            SetStatus(SessionMessages.Describe(info));
            Refresh();
        }

        private void Refresh()
        {
            bool offline = services.Session.State == SessionState.Offline;
            hostButton.interactable = offline;
            joinButton.interactable = offline;
            hostNameField.interactable = offline && services.Identity.AllowsCustomName;
            joinNameField.interactable = hostNameField.interactable;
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
