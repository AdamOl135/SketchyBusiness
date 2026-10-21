using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using TMPro;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Floating name above an avatar with its match status (drawing / guessed). Faces the camera.
    /// Phase 4 adds score and the saboteur tag here.
    /// </summary>
    public sealed class NameTag : MonoBehaviour
    {
        [SerializeField] private PlayerAvatar avatar;
        [SerializeField] private TMP_Text label;
        [SerializeField] private string drawingLabel = "drawing";
        [SerializeField] private string guessedLabel = "guessed!";

        private MatchNetworkState state;
        private MatchRoster roster;
        private NetworkSessionBehaviour session;

        private void Start()
        {
            state = FindFirstObjectByType<MatchNetworkState>();
            roster = FindFirstObjectByType<MatchRoster>();
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;

            avatar.IdentityChanged += Refresh;
            if (state != null)
                state.Changed += Refresh;
            if (roster != null)
                roster.Changed += Refresh;
            if (session != null)
                session.PlayersChanged += Refresh;
            Refresh();
        }

        private void OnDestroy()
        {
            avatar.IdentityChanged -= Refresh;
            if (state != null)
                state.Changed -= Refresh;
            if (roster != null)
                roster.Changed -= Refresh;
            if (session != null)
                session.PlayersChanged -= Refresh;
        }

        private void LateUpdate()
        {
            Camera viewer = Camera.main;
            if (viewer != null)
                transform.rotation = Quaternion.LookRotation(transform.position - viewer.transform.position, Vector3.up);
        }

        private void Refresh()
        {
            PlayerId player = avatar.PlayerId;
            string displayName = "?";
            if (session != null && session.TryGetPlayer(player, out SessionPlayer sessionPlayer))
                displayName = TextSanitizer.SanitizeDisplayName(sessionPlayer.DisplayName, 32, "?");

            string status = string.Empty;
            if (state != null && state.IsActive && state.Drawer == player &&
                (state.Phase == MatchPhase.ChoosingWord || state.Phase == MatchPhase.Drawing))
                status = $"\n<size=70%><color=#4FA3E0>{drawingLabel}</color></size>";
            else if (roster != null && roster.TryGet(player, out RosterEntry entry) && entry.Guessed)
                status = $"\n<size=70%><color=#3FAE5A>{guessedLabel}</color></size>";

            label.text = $"<color=#{PlayerColors.HexFor(player)}>{displayName}</color>{status}";
        }
    }
}
