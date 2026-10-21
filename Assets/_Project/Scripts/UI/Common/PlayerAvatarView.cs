using Scrubble.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Placeholder avatar: a colored badge with initials. Steam hook point: Phase 6 shows the player's
    /// Steam avatar texture here when one is available for the <see cref="PlayerId"/>.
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
