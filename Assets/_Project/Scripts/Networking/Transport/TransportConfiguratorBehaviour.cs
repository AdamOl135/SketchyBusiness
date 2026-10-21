using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Prepares <see cref="NetworkManager"/>'s transport before a session starts.
    /// Direct IP now (<see cref="DirectTransportConfigurator"/>); a Steam configurator plugs in here in Phase 2.
    /// </summary>
    public abstract class TransportConfiguratorBehaviour : MonoBehaviour
    {
        public abstract string DisplayName { get; }

        /// <summary>Configures the transport for hosting. On failure, <paramref name="errorKey"/> is a <see cref="DisconnectReasons"/> key.</summary>
        public abstract bool TryConfigureHost(NetworkManager networkManager, out string errorKey);

        /// <summary>Configures the transport to join <paramref name="address"/> (format is transport-specific).</summary>
        public abstract bool TryConfigureClient(NetworkManager networkManager, string address, out string errorKey);
    }
}
