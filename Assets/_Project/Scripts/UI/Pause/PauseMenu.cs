using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The in-game pause window (Esc / Start): a list with Resume, Settings and Leave on the left and the round and the standings on the
    /// right. The match keeps running (it is multiplayer); opening the window only frees the cursor and takes the gamepad's focus.
    /// Opened and closed by <see cref="CursorController"/>, which also owns the cursor rules (so the window itself does not react to Esc).
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        private const float RefreshSeconds = 0.5f;

        [SerializeField] private UiWindow window;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private MatchHud hud;

        [Header("Standings")]
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private TMP_Text headerText;
        [Tooltip("Inactive template: a stripe with a Name and a Score text.")]
        [SerializeField] private GameObject rowTemplate;

        private readonly List<GameObject> rows = new();
        private readonly List<(PlayerId, int)> scores = new();
        private float nextRefresh;

        public bool IsOpen => window.IsOpen;

        private void Start()
        {
            resumeButton.onClick.AddListener(Close);
            settingsButton.onClick.AddListener(settings.Open);
            leaveButton.onClick.AddListener(() =>
            {
                Close();
                hud.RequestLeave();
            });
            rowTemplate.SetActive(false);
        }

        private void Update()
        {
            if (!window.IsOpen || Time.unscaledTime < nextRefresh)
                return;
            nextRefresh = Time.unscaledTime + RefreshSeconds;
            RefreshStandings();
        }

        public void Open()
        {
            window.Open();
            RefreshStandings();
        }

        public void Close() => window.Close();

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }

        private void RefreshStandings()
        {
            bool inLobby = !state.IsActive || state.Phase == MatchPhase.Lobby;
            headerText.text = inLobby ? MatchText.PlayersHeader : MatchText.RoundLabel(state.RoundIndex, state.Settings.Rounds);

            scores.Clear();
            foreach (RosterEntry entry in roster.Entries)
                scores.Add((entry.PlayerId, entry.Score));
            List<Standing> standings = ScoreBoard.Rank(scores);

            while (rows.Count < standings.Count)
            {
                GameObject row = Instantiate(rowTemplate, rowTemplate.transform.parent);
                row.SetActive(true);
                rows.Add(row);
            }
            for (int i = 0; i < rows.Count; i++)
            {
                bool used = i < standings.Count;
                rows[i].SetActive(used);
                if (!used)
                    continue;
                TMP_Text[] texts = rows[i].GetComponentsInChildren<TMP_Text>();
                string name = PlayerVisuals.NameOf(standings[i].Player);
                texts[0].text = inLobby ? name : $"{standings[i].Rank}. {name}";
                texts[1].text = inLobby ? string.Empty : MatchText.Score(standings[i].Score);
            }
        }
    }
}
