using System.Text;
using Scrubble.Drawing;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.UI
{
    /// <summary>
    /// Development overlay: connection state, players, drawer, stroke counts and traffic.
    /// F3 toggles it; F4 (host only) passes the drawer role to the next player.
    /// </summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        [SerializeField] private NetworkSessionBehaviour session;
        [SerializeField] private DrawerRole drawerRole;
        [SerializeField] private DrawingNetworkSync drawingSync;
        [SerializeField] private CanvasPainter painter;

        [Header("Widgets")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text text;

        [Header("Input")]
        [SerializeField] private InputActionReference toggleAction;
        [SerializeField] private InputActionReference passDrawerAction;

        [Header("Behaviour")]
        [SerializeField] private float refreshIntervalSeconds = 0.25f;
        [SerializeField] private bool visibleOnStart = true;
        [Tooltip("Hide entirely in non-development builds (enable before release).")]
        [SerializeField] private bool developmentBuildsOnly;

        private readonly StringBuilder builder = new(512);
        private float nextRefreshTime;

        private void Awake()
        {
            if (developmentBuildsOnly && !Debug.isDebugBuild)
            {
                gameObject.SetActive(false);
                return;
            }

            panel.SetActive(visibleOnStart);
        }

        private void OnEnable()
        {
            toggleAction.action.Enable();
            passDrawerAction.action.Enable();
            toggleAction.action.performed += HandleToggle;
            passDrawerAction.action.performed += HandlePassDrawer;
        }

        private void OnDisable()
        {
            toggleAction.action.performed -= HandleToggle;
            passDrawerAction.action.performed -= HandlePassDrawer;
        }

        private void Update()
        {
            if (!panel.activeSelf || Time.unscaledTime < nextRefreshTime)
                return;

            nextRefreshTime = Time.unscaledTime + refreshIntervalSeconds;
            text.text = BuildText();
        }

        private string BuildText()
        {
            builder.Clear();
            builder.Append("<b>Scrubble debug</b>  (F3 hide, F4 pass drawer [host])\n");
            builder.Append("Connection: ").Append(session.State).Append(" / ").Append(session.Role).Append('\n');
            builder.Append("Transport: ").Append(session.TransportName).Append('\n');

            if (session.State == SessionState.Connected)
            {
                builder.Append("Local client id: ").Append(session.LocalClientId);
                if (!session.IsHost)
                    builder.Append("   RTT: ").Append(session.RoundTripMs).Append(" ms");
                builder.Append('\n');
            }

            builder.Append("Players: ").Append(session.Players.Count).Append('\n');
            foreach (SessionPlayer player in session.Players)
            {
                builder.Append("  - ").Append(player.DisplayName).Append(" [").Append(player.ClientId).Append(']');
                if (drawerRole.IsActive && drawerRole.IsDrawer(player.ClientId))
                    builder.Append(" (drawer)");
                if (player.ClientId == session.LocalClientId)
                    builder.Append(" (you)");
                builder.Append('\n');
            }

            builder.Append("You can draw: ").Append(drawerRole.IsLocalDrawer ? "yes" : "no").Append('\n');
            builder.Append("Strokes on canvas: ").Append(painter.StrokesSinceClear);
            if (drawingSync.HostHistoryCommandCount >= 0)
                builder.Append("   History commands: ").Append(drawingSync.HostHistoryCommandCount);
            builder.Append('\n');
            builder.Append("Batches sent / received: ").Append(drawingSync.BatchesSent).Append(" / ").Append(drawingSync.BatchesReceived).Append('\n');
            if (drawingSync.IsCatchingUp)
                builder.Append("Receiving canvas history...\n");

            return builder.ToString();
        }

        private void HandleToggle(InputAction.CallbackContext _)
        {
            panel.SetActive(!panel.activeSelf);
            nextRefreshTime = 0f;
        }

        private void HandlePassDrawer(InputAction.CallbackContext _)
        {
            if (session.IsHost && drawerRole.IsActive)
                drawerRole.AssignNextDrawer();
        }
    }
}
