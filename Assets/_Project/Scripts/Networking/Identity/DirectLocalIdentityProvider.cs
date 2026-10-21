using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Development identity: a random id per launch and a player-typed name.
    /// Deliberately not persisted, so Multiplayer Play Mode clones (which share PlayerPrefs) stay distinct.
    /// </summary>
    public sealed class DirectLocalIdentityProvider : LocalIdentityProviderBehaviour
    {
        [SerializeField] private string defaultNamePrefix = "Player-";

        private PlayerId playerId;
        private string displayName;

        public override PlayerId PlayerId => playerId;
        public override string DisplayName => displayName;
        public override bool AllowsCustomName => true;

        private void Awake()
        {
            playerId = PlayerId.CreateRandom();
            displayName = defaultNamePrefix + playerId.ToString().Substring(12);
        }

        public override void SetDisplayName(string newName)
        {
            if (!string.IsNullOrWhiteSpace(newName))
                displayName = newName.Trim();
        }
    }
}
