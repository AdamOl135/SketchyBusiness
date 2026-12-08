using System;
using System.Collections.Generic;
using Unity.Netcode;
using Unity.Netcode.Transports.UTP;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Development transport: Unity Transport over direct IP (localhost/LAN, or the internet with port
    /// forwarding). No relay, no external services. The join code encodes the advertised address and port;
    /// the host can switch the advertised address (another adapter, or a typed public IP).
    /// </summary>
    [RequireComponent(typeof(UnityTransport))]
    public sealed class DirectTransportConfigurator : TransportConfiguratorBehaviour
    {
        [SerializeField] private SessionConfig config;

        private readonly List<string> advertisableAddresses = new();
        private UnityTransport transport;
        private string advertisedAddress = DirectAddress.Loopback;
        private bool hasCustomAddress;

        public override event Action JoinCodeChanged;

        public override string DisplayName => "Direct IP (Unity Transport)";

        /// <summary>Addresses the host can put in its join code, best guess first.</summary>
        public IReadOnlyList<string> AdvertisableAddresses => advertisableAddresses;

        public string AdvertisedAddress => advertisedAddress;
        public ushort Port => config.DefaultPort;

        private void Awake()
        {
            transport = GetComponent<UnityTransport>();
            RefreshAdvertisableAddresses();
        }

        /// <summary>Host only: choose which IPv4 address the join code points to. Returns false if invalid.</summary>
        public bool SetAdvertisedAddress(string ipv4)
        {
            if (!JoinCodeCodec.IsIpv4(ipv4))
                return false;

            advertisedAddress = ipv4.Trim();
            hasCustomAddress = !advertisableAddresses.Contains(advertisedAddress);
            JoinCodeChanged?.Invoke();
            return true;
        }

        public void RefreshAdvertisableAddresses()
        {
            advertisableAddresses.Clear();
            foreach (LocalNetworkInfo.LanAddress lan in LocalNetworkInfo.GetLanAddresses())
                advertisableAddresses.Add(lan.Address);
            advertisableAddresses.Add(DirectAddress.Loopback);

            if (hasCustomAddress && JoinCodeCodec.IsIpv4(advertisedAddress))
                return;

            if (!advertisableAddresses.Contains(advertisedAddress) || advertisedAddress == DirectAddress.Loopback)
                advertisedAddress = advertisableAddresses[0];
        }

        public override string GetHostJoinCode() => JoinCodeCodec.Encode(advertisedAddress, config.DefaultPort);

        public override bool TryConfigureHost(NetworkManager networkManager, out string errorKey)
        {
            RefreshAdvertisableAddresses();
            Apply(networkManager);
            transport.SetConnectionData(true, DirectAddress.Loopback, config.DefaultPort, config.ListenAddress);
            errorKey = null;
            return true;
        }

        public override bool TryConfigureClient(NetworkManager networkManager, string joinCodeOrAddress, out string errorKey)
        {
            if (!TryResolve(joinCodeOrAddress, out string ip, out ushort port))
            {
                errorKey = DisconnectReasons.TransportConfig;
                return false;
            }

            Apply(networkManager);
            transport.SetConnectionData(true, ip, port);
            errorKey = null;
            return true;
        }

        private bool TryResolve(string text, out string ip, out ushort port)
        {
            if (JoinCodeCodec.LooksLikeCode(text) && !string.Equals(text?.Trim(), "localhost", StringComparison.OrdinalIgnoreCase))
                return JoinCodeCodec.TryDecode(text, out ip, out port);
            return DirectAddress.TryParse(text, config.DefaultPort, out ip, out port);
        }

        private void Apply(NetworkManager networkManager)
        {
            transport ??= GetComponent<UnityTransport>();
            transport.ConnectTimeoutMS = config.ConnectAttemptIntervalMs;
            transport.MaxConnectAttempts = config.MaxConnectAttempts;
            networkManager.NetworkConfig.NetworkTransport = transport;
        }
    }
}
