using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Development transport: Unity Transport over direct IP (localhost/LAN). No relay, no external services.
    /// </summary>
    [RequireComponent(typeof(UnityTransport))]
    public sealed class DirectTransportConfigurator : TransportConfiguratorBehaviour
    {
        [SerializeField] private SessionConfig config;

        private UnityTransport transport;

        public override string DisplayName => "Direct IP (Unity Transport)";

        private void Awake()
        {
            transport = GetComponent<UnityTransport>();
        }

        public override bool TryConfigureHost(NetworkManager networkManager, out string errorKey)
        {
            Apply(networkManager);
            transport.SetConnectionData(DirectAddress.Loopback, config.DefaultPort, config.ListenAddress);
            errorKey = null;
            return true;
        }

        public override bool TryConfigureClient(NetworkManager networkManager, string address, out string errorKey)
        {
            if (!DirectAddress.TryParse(address, config.DefaultPort, out string ip, out ushort port))
            {
                errorKey = DisconnectReasons.TransportConfig;
                return false;
            }

            Apply(networkManager);
            transport.SetConnectionData(ip, port);
            errorKey = null;
            return true;
        }

        private void Apply(NetworkManager networkManager)
        {
            transport.ConnectTimeoutMS = config.ConnectAttemptIntervalMs;
            transport.MaxConnectAttempts = config.MaxConnectAttempts;
            networkManager.NetworkConfig.NetworkTransport = transport;
        }
    }
}
