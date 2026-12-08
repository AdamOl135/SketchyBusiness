using System;
using System.IO;
using System.Text;

namespace Scrubble.Networking
{
    /// <summary>
    /// The small UDP packet a LAN host broadcasts: magic, protocol version, a random per-session id (so a
    /// host announcing on several network adapters is listed once), game port, player counts, in-progress
    /// flag and a title. Parsing is defensive because anything on the LAN can send packets.
    /// </summary>
    public readonly struct LanBeaconMessage
    {
        private const uint Magic = 0x42524353; // "SCRB"
        private const int MaxTitleBytes = 64;
        // magic 4 + version 4 + session 8 + port 2 + players 1 + max 1 + in-progress 1 + title length 1.
        private const int HeaderBytes = 22;
        public const int MaxPacketBytes = 128;

        public readonly int ProtocolVersion;
        public readonly ulong SessionId;
        public readonly ushort GamePort;
        public readonly byte Players;
        public readonly byte MaxPlayers;
        public readonly bool InProgress;
        public readonly string Title;

        public LanBeaconMessage(int protocolVersion, ulong sessionId, ushort gamePort, int players, int maxPlayers, bool inProgress, string title)
        {
            ProtocolVersion = protocolVersion;
            SessionId = sessionId;
            GamePort = gamePort;
            Players = (byte)Math.Clamp(players, 0, byte.MaxValue);
            MaxPlayers = (byte)Math.Clamp(maxPlayers, 0, byte.MaxValue);
            InProgress = inProgress;
            Title = title ?? string.Empty;
        }

        public byte[] ToBytes()
        {
            byte[] title = Encoding.UTF8.GetBytes(Title);
            int titleLength = Math.Min(title.Length, MaxTitleBytes);
            if (titleLength < title.Length)
            {
                // Back off past any UTF-8 continuation bytes so a multi-byte character is never split.
                while (titleLength > 0 && (title[titleLength] & 0xC0) == 0x80)
                    titleLength--;
            }

            using var stream = new MemoryStream(MaxPacketBytes);
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Magic);
                writer.Write(ProtocolVersion);
                writer.Write(SessionId);
                writer.Write(GamePort);
                writer.Write(Players);
                writer.Write(MaxPlayers);
                writer.Write(InProgress);
                writer.Write((byte)titleLength);
                writer.Write(title, 0, titleLength);
            }
            return stream.ToArray();
        }

        public static bool TryParse(byte[] bytes, out LanBeaconMessage message)
        {
            message = default;
            if (bytes == null || bytes.Length < HeaderBytes || bytes.Length > MaxPacketBytes)
                return false;

            try
            {
                using var reader = new BinaryReader(new MemoryStream(bytes, false));
                if (reader.ReadUInt32() != Magic)
                    return false;

                int version = reader.ReadInt32();
                ulong sessionId = reader.ReadUInt64();
                ushort port = reader.ReadUInt16();
                byte players = reader.ReadByte();
                byte maxPlayers = reader.ReadByte();
                bool inProgress = reader.ReadBoolean();
                int titleLength = reader.ReadByte();
                if (titleLength > MaxTitleBytes)
                    return false;
                byte[] title = reader.ReadBytes(titleLength);
                if (title.Length != titleLength || port == 0)
                    return false;

                string decodedTitle = Scrubble.Core.TextSanitizer.SanitizeDisplayName(Encoding.UTF8.GetString(title), MaxTitleBytes, string.Empty);
                message = new LanBeaconMessage(version, sessionId, port, players, maxPlayers, inProgress, decodedTitle);
                return true;
            }
            catch (EndOfStreamException)
            {
                return false;
            }
        }
    }
}
