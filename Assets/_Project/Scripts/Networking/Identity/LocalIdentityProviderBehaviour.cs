using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Supplies who the local player is. Direct sessions use <see cref="DirectLocalIdentityProvider"/>;
    /// Phase 2 adds a Steam provider (SteamID + persona name).
    /// </summary>
    public abstract class LocalIdentityProviderBehaviour : MonoBehaviour
    {
        public abstract PlayerId PlayerId { get; }
        public abstract string DisplayName { get; }

        /// <summary>Whether the player may type their own name (false for Steam, which uses the persona name).</summary>
        public abstract bool AllowsCustomName { get; }

        public abstract void SetDisplayName(string displayName);
    }
}
