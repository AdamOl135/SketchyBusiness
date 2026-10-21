using System.Collections.Generic;
using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;

namespace Scrubble.Networking
{
    /// <summary>
    /// This machine's IPv4 LAN addresses and their broadcast addresses, best candidates first
    /// (adapters with a default gateway, i.e. the "real" network, before virtual ones).
    /// Read locally; no external "what is my IP" service is used.
    /// </summary>
    public static class LocalNetworkInfo
    {
        public readonly struct LanAddress
        {
            public readonly string Address;
            public readonly IPAddress Broadcast;
            public readonly bool HasGateway;

            public LanAddress(string address, IPAddress broadcast, bool hasGateway)
            {
                Address = address;
                Broadcast = broadcast;
                HasGateway = hasGateway;
            }
        }

        public static List<LanAddress> GetLanAddresses()
        {
            var withGateway = new List<LanAddress>();
            var withoutGateway = new List<LanAddress>();

            try
            {
                foreach (NetworkInterface adapter in NetworkInterface.GetAllNetworkInterfaces())
                {
                    if (adapter.OperationalStatus != OperationalStatus.Up || adapter.NetworkInterfaceType == NetworkInterfaceType.Loopback)
                        continue;

                    IPInterfaceProperties properties = adapter.GetIPProperties();
                    bool hasGateway = false;
                    foreach (GatewayIPAddressInformation gateway in properties.GatewayAddresses)
                    {
                        if (gateway.Address.AddressFamily == AddressFamily.InterNetwork && !gateway.Address.Equals(IPAddress.Any))
                            hasGateway = true;
                    }

                    foreach (UnicastIPAddressInformation unicast in properties.UnicastAddresses)
                    {
                        if (unicast.Address.AddressFamily != AddressFamily.InterNetwork || IPAddress.IsLoopback(unicast.Address))
                            continue;

                        var entry = new LanAddress(unicast.Address.ToString(), BroadcastFor(unicast), hasGateway);
                        (hasGateway ? withGateway : withoutGateway).Add(entry);
                    }
                }
            }
            catch (NetworkInformationException)
            {
                // Adapter enumeration can fail on locked-down machines; callers fall back to loopback.
            }

            withGateway.AddRange(withoutGateway);
            return withGateway;
        }

        private static IPAddress BroadcastFor(UnicastIPAddressInformation unicast)
        {
            IPAddress mask = unicast.IPv4Mask;
            if (mask == null || mask.Equals(IPAddress.Any))
                return IPAddress.Broadcast;

            byte[] address = unicast.Address.GetAddressBytes();
            byte[] maskBytes = mask.GetAddressBytes();
            var broadcast = new byte[4];
            for (int i = 0; i < 4; i++)
                broadcast[i] = (byte)(address[i] | ~maskBytes[i]);
            return new IPAddress(broadcast);
        }
    }
}
