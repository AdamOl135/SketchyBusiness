using System;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Prepares <see cref="NetworkManager"/>'s transport before a session starts and owns the transport's
    /// notion of a join code. Direct IP now (<see cref="DirectTransportConfigurator"/>); a Steam
    /// configurator (lobby id as join code) plugs in here in Phase 6.
    /// </summary>
    public abstract class TransportConfiguratorBehaviour : MonoBehaviour
    {
        public abstract string DisplayName { get; }

        /// <summary>Raised when the host's join code changes (e.g. a different advertised address was picked).</summary>
        public abstract event Action JoinCodeChanged;

        /// <summary>Configures the transport for hosting. On failure, <paramref name="errorKey"/> is a <see cref="DisconnectReasons"/> key.</summary>
        public abstract bool TryConfigureHost(NetworkManager networkManager, out string errorKey);

        /// <summary>Configures the transport to join a join code or transport-specific address.</summary>
        public abstract bool TryConfigureClient(NetworkManager networkManager, string joinCodeOrAddress, out string errorKey);

        /// <summary>The code the host shares with friends while hosting.</summary>
        public abstract string GetHostJoinCode();
    }
}
