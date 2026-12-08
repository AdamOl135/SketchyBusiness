using System.Collections.Generic;
using System.Text;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>Round intro, turn results (word, who scored) and game over (final standings) banners.</summary>
    public sealed class PhaseBannerPanel : PhasePanel
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private TMP_Text title;
        [SerializeField] private TMP_Text body;
        [SerializeField] private Button backToLobbyButton;
        [SerializeField] private int maxStandingsShown = 8;

        private readonly StringBuilder builder = new(256);
        private readonly List<(PlayerId, int)> scores = new();

        protected override void OnEnable()
        {
            roster.Changed += Refresh;
            Loc.LanguageChanged += Refresh;
            base.OnEnable();
        }

        protected override void OnDisable()
        {
            base.OnDisable();
            roster.Changed -= Refresh;
            Loc.LanguageChanged -= Refresh;
        }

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
                    body.text = BuildTurnSummary();
                    break;
                case MatchPhase.GameOver:
                    title.text = MatchText.GameOverTitle;
                    body.text = BuildStandings();
                    break;
            }

            backToLobbyButton.gameObject.SetActive(isHost && state.Phase == MatchPhase.GameOver);
        }

        private string BuildTurnSummary()
        {
            builder.Clear();
            string drawerName = !string.IsNullOrEmpty(state.DrawerName) ? state.DrawerName : PlayerVisuals.NameOf(state.Drawer);
            builder.Append(MatchText.TurnEnd(state.LastTurnEndReason, drawerName));

            var scorers = new List<RosterEntry>();
            foreach (RosterEntry entry in roster.Entries)
            {
                if (entry.TurnPoints > 0)
                    scorers.Add(entry);
            }
            scorers.Sort((a, b) => b.TurnPoints.CompareTo(a.TurnPoints));

            builder.Append('\n');
            if (scorers.Count == 0)
                builder.Append('\n').Append(MatchText.NoPointsThisTurn);
            foreach (RosterEntry entry in scorers)
            {
                builder.Append('\n').Append(MatchText.TurnScoreLine(PlayerVisuals.NameOf(entry.PlayerId), entry.TurnPoints,
                    entry.PlayerId == state.Drawer));
            }
            return builder.ToString();
        }

        private string BuildStandings()
        {
            scores.Clear();
            foreach (RosterEntry entry in roster.Entries)
                scores.Add((entry.PlayerId, entry.Score));

            builder.Clear();
            List<Standing> standings = ScoreBoard.Rank(scores);
            for (int i = 0; i < standings.Count && i < maxStandingsShown; i++)
            {
                if (i > 0)
                    builder.Append('\n');
                builder.Append(MatchText.StandingLine(standings[i].Rank, PlayerVisuals.NameOf(standings[i].Player), standings[i].Score));
            }
            return builder.ToString();
        }
    }
}
