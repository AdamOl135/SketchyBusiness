using System.Globalization;
using System.Net;
using System.Net.Sockets;

namespace Scrubble.Networking
{
    /// <summary>Parses "ip", "ip:port" or "localhost[:port]" for direct (development) connections.</summary>
    public static class DirectAddress
    {
        public const string Loopback = "127.0.0.1";

        public static bool TryParse(string text, ushort defaultPort, out string ipv4, out ushort port)
        {
            ipv4 = null;
            port = defaultPort;

            if (string.IsNullOrWhiteSpace(text))
                return false;

            string host = text.Trim();
            int colon = host.LastIndexOf(':');
            if (colon >= 0)
            {
                string portText = host.Substring(colon + 1);
                if (!ushort.TryParse(portText, NumberStyles.None, CultureInfo.InvariantCulture, out port) || port == 0)
                    return false;
                host = host.Substring(0, colon);
            }

            if (host.Equals("localhost", System.StringComparison.OrdinalIgnoreCase))
            {
                ipv4 = Loopback;
                return true;
            }

            if (!IPAddress.TryParse(host, out IPAddress address) || address.AddressFamily != AddressFamily.InterNetwork)
                return false;

            // Reject shorthand like "1" that IPAddress happily expands to 0.0.0.1.
            if (host.Split('.').Length != 4)
                return false;

            ipv4 = address.ToString();
            return true;
        }
    }
}
