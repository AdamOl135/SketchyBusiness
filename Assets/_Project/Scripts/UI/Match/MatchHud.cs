using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>Top bar: round, the word or hint mask, the timer, and Leave (with confirmation).</summary>
    public sealed class MatchHud : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private WordDelivery words;
        [SerializeField] private TMP_Text roundText;
        [SerializeField] private TMP_Text wordText;
        [SerializeField] private TMP_Text timerText;
        [SerializeField] private Button leaveButton;
        [SerializeField] private TMP_Text leaveButtonLabel;
        [SerializeField] private ConfirmDialog confirmDialog;

        private NetworkSessionBehaviour session;

        private void OnEnable()
        {
            state.Changed += Redraw;
            roster.Changed += Redraw;
            words.Changed += Redraw;
            Loc.LanguageChanged += Redraw;
        }

        private void OnDisable()
        {
            state.Changed -= Redraw;
            roster.Changed -= Redraw;
            words.Changed -= Redraw;
            Loc.LanguageChanged -= Redraw;
        }

        private void Start()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            leaveButton.onClick.AddListener(RequestLeave);
            Redraw();
        }

        private void Update()
        {
            bool timed = state.IsActive && state.Phase != MatchPhase.Lobby;
            timerText.text = timed ? Mathf.CeilToInt(state.RemainingSeconds).ToString() : string.Empty;
        }

        private void Redraw()
        {
            if (session == null || !state.IsActive)
                return;

            MatchPhase phase = state.Phase;
            roundText.text = phase == MatchPhase.Lobby || phase == MatchPhase.GameOver
                ? string.Empty
                : MatchText.RoundLabel(state.RoundIndex, state.Settings.Rounds);
            wordText.text = BuildWordBanner(phase);
            leaveButtonLabel.text = session.IsHost ? MatchText.CloseLobby : MatchText.Leave;
        }

        private string BuildWordBanner(MatchPhase phase)
        {
            switch (phase)
            {
                case MatchPhase.Lobby:
                    return MatchText.LobbyTitle;
                case MatchPhase.ChoosingWord:
                    return MatchText.IsChoosing(PlayerVisuals.NameOf(state.Drawer));
                case MatchPhase.Drawing:
                    string secret = words.SecretWord;
                    if (!string.IsNullOrEmpty(secret))
                        return state.Drawer == session.LocalPlayerId ? MatchText.YourWord(secret) : secret;
                    return $"{HintRevealer.Spaced(state.HintMask)}   ({CountLetters(state.HintMask)})";
                case MatchPhase.TurnResults:
                    return MatchText.TheWordWas(state.LastWord);
                case MatchPhase.GameOver:
                    return MatchText.GameOverTitle;
                default:
                    return string.Empty;
            }
        }

        /// <summary>Leave (or close the lobby), asking for confirmation when a game is in progress.</summary>
        public void RequestLeave()
        {
            bool inGame = state.IsActive && state.Phase != MatchPhase.Lobby;
            if (session.IsHost)
                confirmDialog.Show(inGame ? MatchText.ConfirmEndGame : MatchText.ConfirmCloseLobby, session.Leave);
            else if (inGame)
                confirmDialog.Show(MatchText.ConfirmLeaveGame, session.Leave);
            else
                session.Leave();
        }

        private static int CountLetters(string mask)
        {
            int count = 0;
            foreach (char c in mask)
            {
                if (c == HintRevealer.HiddenChar || char.IsLetterOrDigit(c))
                    count++;
            }
            return count;
        }
    }
}
