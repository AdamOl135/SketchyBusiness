using System;
using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// Players in join order with ready/drawing/guessed status and ping (flagged when high).
    /// The host gets a kick button on everyone else.
    /// </summary>
    public sealed class PlayerListView : MonoBehaviour
    {
        [SerializeField] private MatchRoster roster;
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchController controller;
        [SerializeField] private MatchRulesConfig rules;
        [SerializeField] private Transform container;
        [SerializeField] private PlayerEntryView entryTemplate;

        private readonly List<PlayerEntryView> views = new();
        private readonly List<RosterEntry> sorted = new();
        private NetworkSessionBehaviour session;

        private void Start()
        {
            entryTemplate.gameObject.SetActive(false);
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            if (session != null)
                session.PlayersChanged += Rebuild;
            Rebuild();
        }

        private void OnEnable()
        {
            roster.Changed += Rebuild;
            state.Changed += Rebuild;
            Loc.LanguageChanged += Rebuild;
        }

        private void OnDisable()
        {
            roster.Changed -= Rebuild;
            state.Changed -= Rebuild;
            Loc.LanguageChanged -= Rebuild;
        }

        private void OnDestroy()
        {
            if (session != null)
                session.PlayersChanged -= Rebuild;
        }

        private void Rebuild()
        {
            if (session == null)
                return;

            IReadOnlyList<RosterEntry> entries = roster.Entries;
            while (views.Count < entries.Count)
            {
                PlayerEntryView view = Instantiate(entryTemplate, container);
                view.gameObject.SetActive(true);
                views.Add(view);
            }
            while (views.Count > entries.Count)
            {
                Destroy(views[views.Count - 1].gameObject);
                views.RemoveAt(views.Count - 1);
            }

            // Highest score first; equal scores keep join order (all zero in the lobby).
            sorted.Clear();
            sorted.AddRange(entries);
            for (int i = 1; i < sorted.Count; i++)
            {
                RosterEntry current = sorted[i];
                int j = i - 1;
                while (j >= 0 && sorted[j].Score < current.Score)
                {
                    sorted[j + 1] = sorted[j];
                    j--;
                }
                sorted[j + 1] = current;
            }

            for (int i = 0; i < sorted.Count; i++)
                Bind(views[i], sorted[i]);
        }

        private void Bind(PlayerEntryView view, RosterEntry entry)
        {
            PlayerId player = entry.PlayerId;
            bool isLocal = player == session.LocalPlayerId;
            bool isDrawer = state.IsActive && state.Drawer == player &&
                            (state.Phase == MatchPhase.ChoosingWord || state.Phase == MatchPhase.Drawing);

            string ping = entry.IsHost ? string.Empty : string.Format(MatchText.PingFormat, entry.PingMs);
            if (!entry.IsHost && entry.PingMs > rules.HighPingWarningMs)
                ping = $"<color=#E0A030>{ping} {MatchText.HighPing}</color>";

            bool inMatch = state.IsActive && state.Phase != MatchPhase.Lobby;
            string score = inMatch ? MatchText.Score(entry.Score) : string.Empty;

            Action kick = session.IsHost && !isLocal ? () => controller.Kick(player) : null;
            view.Bind(player, PlayerVisuals.NameOf(player), StatusOf(entry, isDrawer), score, ping, isLocal, isDrawer || entry.Guessed, kick);
        }

        private string StatusOf(RosterEntry entry, bool isDrawer)
        {
            if (!state.IsActive || state.Phase == MatchPhase.Lobby)
            {
                if (entry.IsHost)
                    return MatchText.HostLabel;
                return entry.Ready ? $"<color=#3FAE5A>{MatchText.Ready}</color>" : MatchText.NotReady;
            }

            if (isDrawer)
                return $"<color=#4FA3E0>{MatchText.Drawing}</color>";
            if (entry.Saboteur)
                return $"<color=#3FAE5A>{MatchText.GuessedLabel}</color>  <color=#C070E0>{MatchText.SaboteurLabel}</color>";
            return entry.Guessed ? $"<color=#3FAE5A>{MatchText.GuessedLabel}</color>" : string.Empty;
        }
    }
}
