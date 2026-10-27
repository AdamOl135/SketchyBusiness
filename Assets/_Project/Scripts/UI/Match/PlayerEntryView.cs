using System;
using Scrubble.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>One row in the player list.</summary>
    public sealed class PlayerEntryView : MonoBehaviour
    {
        [SerializeField] private PlayerAvatarView avatar;
        [SerializeField] private TMP_Text nameText;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text scoreText;
        [SerializeField] private TMP_Text pingText;
        [SerializeField] private Button kickButton;
        [SerializeField] private Image highlight;

        private Action onKick;

        private void Awake()
        {
            kickButton.onClick.AddListener(() => onKick?.Invoke());
        }

        public void Bind(PlayerId player, string displayName, string status, string score, string ping, bool isLocal, bool emphasize, Action kickAction)
        {
            avatar.SetPlayer(player, displayName);
            nameText.text = isLocal ? Loc.Format("PlayerYou", displayName) : displayName;
            statusText.text = status;
            scoreText.text = score;
            pingText.text = ping;
            highlight.enabled = emphasize;
            onKick = kickAction;
            kickButton.gameObject.SetActive(kickAction != null);
        }
    }
}
