using Scrubble.Core;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Dresses a networked avatar in its player's chosen colour and accessory, read from the match roster (the host
    /// validates and replicates them). Players without a choice yet get their default palette colour.
    /// </summary>
    public sealed class AvatarAppearance : MonoBehaviour
    {
        [SerializeField] private PlayerAvatar avatar;
        [SerializeField] private AvatarRig rig;
        [SerializeField] private AccessoryCatalog catalog;

        private AvatarLook look;
        private MatchRoster roster;

        private void Awake()
        {
            look = new AvatarLook(rig, catalog);
        }

        private void OnEnable()
        {
            avatar.IdentityChanged += Apply;
            Apply();
        }

        private void OnDisable()
        {
            avatar.IdentityChanged -= Apply;
            Unbind();
        }

        private void Update()
        {
            // The roster belongs to the Game scene's match object; bind (and rebind) whenever it changes.
            if (roster != MatchRoster.Current)
            {
                Unbind();
                roster = MatchRoster.Current;
                if (roster != null)
                    roster.Changed += Apply;
                Apply();
            }
        }

        private void Unbind()
        {
            if (roster != null)
                roster.Changed -= Apply;
            roster = null;
        }

        private void Apply()
        {
            PlayerId player = avatar.PlayerId;
            byte accessory = roster != null && roster.TryGet(player, out RosterEntry entry) ? entry.Accessory : (byte)0;
            look.Apply(MatchRoster.ColorOf(player), accessory);
            avatar.RefreshBodyHidden();
        }
    }
}
