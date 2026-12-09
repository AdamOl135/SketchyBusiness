using Scrubble.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Colored avatar badge with player initials for UI lists.
    /// </summary>
    public sealed class PlayerAvatarView : MonoBehaviour
    {
        [SerializeField] private Image background;
        [SerializeField] private TMP_Text initials;

        public void SetPlayer(PlayerId player, string displayName)
        {
            background.color = PlayerVisuals.ColorFor(player);
            initials.text = PlayerVisuals.InitialsOf(displayName);
        }
    }
}
