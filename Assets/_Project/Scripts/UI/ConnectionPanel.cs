using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Debug connection UI for direct-IP sessions: name, address, port, Host / Join / Leave.
    /// Phase 2 replaces this with the Steam lobby flow; it only talks to <see cref="INetworkSession"/>.
    /// </summary>
    public sealed class ConnectionPanel : MonoBehaviour
    {
        [SerializeField] private NetworkSessionBehaviour session;
        [SerializeField] private LocalIdentityProviderBehaviour identity;
        [SerializeField] private SessionConfig config;
        [SerializeField] private string defaultJoinAddress = "127.0.0.1";

        [Header("Widgets")]
        [SerializeField] private GameObject offlineGroup;
        [SerializeField] private TMP_InputField nameField;
        [SerializeField] private TMP_InputField addressField;
        [SerializeField] private TMP_InputField portField;
        [SerializeField] private Button hostButton;
        [SerializeField] private Button joinButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private TMP_Text leaveButtonLabel;
        [SerializeField] private TMP_Text statusText;

        private string lastEndMessage = SessionMessages.Offline;

        private void Start()
        {
            nameField.text = identity.DisplayName;
            nameField.interactable = identity.AllowsCustomName;
            nameField.characterLimit = config.MaxDisplayNameLength;
            addressField.text = defaultJoinAddress;
            portField.text = config.DefaultPort.ToString();
            portField.contentType = TMP_InputField.ContentType.IntegerNumber;

            hostButton.onClick.AddListener(HandleHostClicked);
            joinButton.onClick.AddListener(HandleJoinClicked);
            leaveButton.onClick.AddListener(session.Leave);

            session.StateChanged += HandleStateChanged;
            session.SessionEnded += HandleSessionEnded;
            Refresh();
        }

        private void OnDestroy()
        {
            if (session == null)
                return;

            session.StateChanged -= HandleStateChanged;
            session.SessionEnded -= HandleSessionEnded;
        }

        private void HandleHostClicked()
        {
            identity.SetDisplayName(nameField.text);
            session.Host();
        }

        private void HandleJoinClicked()
        {
            identity.SetDisplayName(nameField.text);
            string address = $"{addressField.text.Trim()}:{portField.text.Trim()}";
            if (session.Join(address))
                statusText.text = string.Format(SessionMessages.Connecting, address);
        }

        private void HandleStateChanged(SessionState state) => Refresh();

        private void HandleSessionEnded(SessionEndInfo info)
        {
            lastEndMessage = SessionMessages.Describe(info);
            Refresh();
        }

        private void Refresh()
        {
            SessionState state = session.State;
            offlineGroup.SetActive(state == SessionState.Offline);
            leaveButton.gameObject.SetActive(state != SessionState.Offline);
            leaveButtonLabel.text = session.IsHost ? "Close lobby" : "Leave";

            switch (state)
            {
                case SessionState.Offline:
                    statusText.text = lastEndMessage;
                    break;
                case SessionState.Connecting:
                    if (session.IsHost)
                        statusText.text = SessionMessages.StartingHost;
                    break;
                case SessionState.Connected:
                    statusText.text = session.IsHost
                        ? string.Format(SessionMessages.Hosting, config.DefaultPort, string.Join(", ", GetLanAddresses()))
                        : SessionMessages.Connected;
                    break;
            }
        }

        /// <summary>Local IPv4 addresses a LAN friend could type in. Purely informational.</summary>
        private static IEnumerable<string> GetLanAddresses()
        {
            var addresses = new List<string>();
            try
            {
                foreach (IPAddress address in Dns.GetHostAddresses(Dns.GetHostName()))
                {
                    if (address.AddressFamily == AddressFamily.InterNetwork && !IPAddress.IsLoopback(address))
                        addresses.Add(address.ToString());
                }
            }
            catch (SocketException)
            {
                // Name resolution can fail offline; the hint is optional.
            }

            if (addresses.Count == 0)
                addresses.Add(DirectAddress.Loopback);
            return addresses;
        }
    }
}
