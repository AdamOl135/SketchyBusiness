using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.UI
{
    /// <summary>
    /// The controls line under the top bar: shown in the lobby, hidden during play to keep the screen clear.
    /// Help (F1 / View button) toggles it at any time.
    /// </summary>
    public sealed class ControlsHint : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private TMPro.TMP_Text hint;
        [SerializeField] private InputActionReference helpAction;

        private bool toggled;

        private void OnEnable() => helpAction.action.Enable();

        private void Update()
        {
            if (!TextInputFocus.IsTyping && helpAction.action.WasPressedThisFrame())
                toggled = !toggled;

            bool inLobby = !state.IsActive || state.Phase == MatchPhase.Lobby;
            bool show = inLobby != toggled;
            hint.gameObject.SetActive(show);
            if (show)
                hint.text = InputPrompts.Pick(MatchText.ControlsHint, MatchText.ControlsHintGamepad);
        }
    }
}
