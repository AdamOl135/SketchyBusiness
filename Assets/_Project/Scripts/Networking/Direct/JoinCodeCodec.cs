using System.Net;
using System.Net.Sockets;
using System.Text;

namespace Scrubble.Networking
{
    /// <summary>
    /// Direct-connection join code: the host's IPv4 address and port packed into 10 characters
    /// ("K7Q2M-9XA3B") with Crockford base32, which avoids look-alike letters. 48 data bits plus a
    /// 2-bit check value that catches most typos. Decoding accepts lowercase and O/I/L for 0/1/1.
    /// </summary>
    public static class JoinCodeCodec
    {
        private const string Alphabet = "0123456789ABCDEFGHJKMNPQRSTVWXYZ";
        private const int CodeLength = 10;
        private const int GroupLength = 5;

        public static string Encode(string ipv4, ushort port)
        {
            byte[] address = IPAddress.Parse(ipv4).GetAddressBytes();
            ulong value = Pack(address, port);
            value |= (ulong)Check(address, port) << 48;

            var builder = new StringBuilder(CodeLength + 1);
            for (int i = 0; i < CodeLength; i++)
            {
                if (i == GroupLength)
                    builder.Append('-');
                int shift = 5 * (CodeLength - 1 - i);
                builder.Append(Alphabet[(int)((value >> shift) & 31)]);
            }
            return builder.ToString();
        }

        public static bool TryDecode(string code, out string ipv4, out ushort port)
        {
            ipv4 = null;
            port = 0;
            if (string.IsNullOrWhiteSpace(code))
                return false;

            ulong value = 0;
            int digits = 0;
            foreach (char raw in code.Trim().ToUpperInvariant())
            {
                if (raw == '-' || raw == ' ')
                    continue;

                char c = raw switch
                {
                    'O' => '0',
                    'I' => '1',
                    'L' => '1',
                    _ => raw
                };

                int index = Alphabet.IndexOf(c);
                if (index < 0 || ++digits > CodeLength)
                    return false;
                value = (value << 5) | (uint)index;
            }

            if (digits != CodeLength || value >> 50 != 0)
                return false;

            var address = new[]
            {
                (byte)(value >> 40), (byte)(value >> 32), (byte)(value >> 24), (byte)(value >> 16)
            };
            port = (ushort)value;
            if (port == 0 || (int)((value >> 48) & 3) != Check(address, port))
                return false;

            ipv4 = new IPAddress(address).ToString();
            return true;
        }

        /// <summary>True if the text could only be a join code (not an "ip:port" address).</summary>
        public static bool LooksLikeCode(string text) =>
            !string.IsNullOrWhiteSpace(text) && text.IndexOf('.') < 0 && text.IndexOf(':') < 0;

        public static bool IsIpv4(string text) =>
            IPAddress.TryParse(text, out IPAddress address) && address.AddressFamily == AddressFamily.InterNetwork;

        private static ulong Pack(byte[] address, ushort port) =>
            ((ulong)address[0] << 40) | ((ulong)address[1] << 32) | ((ulong)address[2] << 24) |
            ((ulong)address[3] << 16) | port;

        private static int Check(byte[] address, ushort port) =>
            (address[0] + 2 * address[1] + 3 * address[2] + 5 * address[3] + 7 * (port >> 8) + 11 * (port & 0xFF)) & 3;
    }
}
