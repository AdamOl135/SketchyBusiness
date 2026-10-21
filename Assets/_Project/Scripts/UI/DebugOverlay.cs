using System.Text;
using Scrubble.Core;
using Scrubble.Drawing;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.UI
{
    /// <summary>
    /// Development overlay: connection, players, match phase, drawer, stroke counts and traffic. F3 toggles it.
    /// </summary>
    public sealed class DebugOverlay : MonoBehaviour
    {
        [SerializeField] private DrawerRole drawerRole;
        [SerializeField] private DrawingNetworkSync drawingSync;
        [SerializeField] private CanvasPainter painter;
        [SerializeField] private MatchNetworkState matchState;

        [Header("Widgets")]
        [SerializeField] private GameObject panel;
        [SerializeField] private TMP_Text text;

        [Header("Input")]
        [SerializeField] private InputActionReference toggleAction;

        [Header("Behaviour")]
        [SerializeField] private float refreshIntervalSeconds = 0.25f;
        [SerializeField] private bool visibleOnStart;
        [Tooltip("Hide entirely in non-development builds (enable before release).")]
        [SerializeField] private bool developmentBuildsOnly;

        private readonly StringBuilder builder = new(512);
        private NetworkSessionBehaviour session;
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

        private void Start()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
        }

        private void OnEnable()
        {
            toggleAction.action.Enable();
            toggleAction.action.performed += HandleToggle;
        }

        private void OnDisable()
        {
            toggleAction.action.performed -= HandleToggle;
        }

        private void Update()
        {
            if (session == null || !panel.activeSelf || Time.unscaledTime < nextRefreshTime)
                return;

            nextRefreshTime = Time.unscaledTime + refreshIntervalSeconds;
            text.text = BuildText();
        }

        private string BuildText()
        {
            builder.Clear();
            builder.Append("<b>Scrubble debug</b>  (F3 hide)\n");
            builder.Append("Connection: ").Append(session.State).Append(" / ").Append(session.Role).Append('\n');
            builder.Append("Transport: ").Append(session.TransportName).Append('\n');

            if (session.State == SessionState.Connected)
            {
                builder.Append("Local client id: ").Append(session.LocalClientId);
                if (!session.IsHost)
                    builder.Append("   RTT: ").Append(session.RoundTripMs).Append(" ms");
                builder.Append('\n');
            }

            if (matchState.IsActive)
            {
                builder.Append("Phase: ").Append(matchState.Phase)
                    .Append("  round ").Append(matchState.RoundIndex + 1)
                    .Append("  turn ").Append(matchState.TurnSerial)
                    .Append("  ").Append(matchState.RemainingSeconds.ToString("0")).Append(" s\n");
            }

            builder.Append("Players: ").Append(session.Players.Count).Append(" / ").Append(session.PlayerLimit).Append('\n');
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
            if (TextInputFocus.IsTyping)
                return;

            panel.SetActive(!panel.activeSelf);
            nextRefreshTime = 0f;
        }
    }
}
