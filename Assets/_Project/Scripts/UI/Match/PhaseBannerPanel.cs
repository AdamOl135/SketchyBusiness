using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>Round intro, turn results ("the word was…") and game over banners.</summary>
    public sealed class PhaseBannerPanel : PhasePanel
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button backToLobbyButton;

        private void Start()
        {
            backToLobbyButton.onClick.AddListener(controller.ReturnToLobby);
        }

        protected override bool ShowsIn(MatchPhase phase) =>
            phase == MatchPhase.RoundIntro || phase == MatchPhase.TurnResults || phase == MatchPhase.GameOver;

        protected override void Redraw()
        {
            SessionServices services = SessionServices.Instance;
            bool isHost = services != null && services.Session.IsHost;

            switch (state.Phase)
            {
                case MatchPhase.RoundIntro:
                    title.text = MatchText.RoundIntro(state.RoundIndex, state.Settings.Rounds);
                    body.text = string.Empty;
                    break;
                case MatchPhase.TurnResults:
                    title.text = MatchText.TheWordWas(state.LastWord);
                    body.text = MatchText.TurnEnd(state.LastTurnEndReason, PlayerVisuals.NameOf(state.Drawer));
                    break;
                case MatchPhase.GameOver:
                    title.text = MatchText.GameOverTitle;
                    body.text = MatchText.GameOverBody;
                    break;
            }

            backToLobbyButton.gameObject.SetActive(isHost && state.Phase == MatchPhase.GameOver);
        }
    }
}
