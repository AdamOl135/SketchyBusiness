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
        private const ulong DataMask = (1UL << 48) - 1;

        public static string Encode(string ipv4, ushort port)
        {
            byte[] address = IPAddress.Parse(ipv4).GetAddressBytes();
            ulong data = Pack(address, port);
            ulong value = data | ((ulong)Check(data) << 48);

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

            if (digits != CodeLength)
                return false;

            ulong data = value & DataMask;
            if ((int)(value >> 48) != Check(data))
                return false;

            var address = new[]
            {
                (byte)(data >> 40), (byte)(data >> 32), (byte)(data >> 24), (byte)(data >> 16)
            };
            port = (ushort)data;
            if (port == 0)
                return false;

            ipv4 = new IPAddress(address).ToString();
            return true;
        }

        /// <summary>True if the text could only be a join code (not an "ip:port" address).</summary>
        public static bool LooksLikeCode(string text) =>
            !string.IsNullOrWhiteSpace(text) && text.IndexOf('.') < 0 && text.IndexOf(':') < 0;

        public static bool IsIpv4(string text)
        {
            if (string.IsNullOrWhiteSpace(text))
                return false;
            string trimmed = text.Trim();
            if (!IPAddress.TryParse(trimmed, out IPAddress address) || address.AddressFamily != AddressFamily.InterNetwork)
                return false;
            // IPAddress.TryParse accepts shorthand forms like "1" or "127.1"; require dotted-quad form.
            if (trimmed.Split('.').Length != 4)
                return false;
            return !address.Equals(IPAddress.Any) && !address.Equals(IPAddress.Broadcast);
        }

        private static ulong Pack(byte[] address, ushort port) =>
            ((ulong)address[0] << 40) | ((ulong)address[1] << 32) | ((ulong)address[2] << 24) |
            ((ulong)address[3] << 16) | port;

        /// <summary>
        /// Odd-weighted sum of the code's 5-bit symbols (over the 48 data bits), mod 4. Any single-symbol
        /// change whose difference is not a multiple of 4 alters it, so roughly three in four typos are caught.
        /// </summary>
        private static int Check(ulong data)
        {
            int sum = 0;
            for (int i = 0; i < CodeLength; i++)
            {
                int symbol = (int)((data >> (5 * (CodeLength - 1 - i))) & 31);
                sum += (2 * i + 1) * symbol;
            }
            return sum & 3;
        }
    }
}
