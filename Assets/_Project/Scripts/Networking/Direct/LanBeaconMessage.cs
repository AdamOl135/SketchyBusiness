using System;
using System.IO;
using System.Text;

namespace Scrubble.Networking
{
    /// <summary>
    /// The small UDP packet a LAN host broadcasts: magic, protocol version, game port, player counts,
    /// in-progress flag and a title. Parsing is defensive because anything on the LAN can send packets.
    /// </summary>
    public readonly struct LanBeaconMessage
    {
        private const uint Magic = 0x42524353; // "SCRB"
        private const int MaxTitleBytes = 64;
        public const int MaxPacketBytes = 128;

        public readonly int ProtocolVersion;
        public readonly ushort GamePort;
        public readonly byte Players;
        public readonly byte MaxPlayers;
        public readonly bool InProgress;
        public readonly string Title;

        public LanBeaconMessage(int protocolVersion, ushort gamePort, int players, int maxPlayers, bool inProgress, string title)
        {
            ProtocolVersion = protocolVersion;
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

            using var stream = new MemoryStream(MaxPacketBytes);
            using (var writer = new BinaryWriter(stream))
            {
                writer.Write(Magic);
                writer.Write(ProtocolVersion);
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
            // Header: magic 4 + version 4 + port 2 + players 1 + max 1 + in-progress 1 + title length 1.
            if (bytes == null || bytes.Length < 14 || bytes.Length > MaxPacketBytes)
                return false;

            try
            {
                using var reader = new BinaryReader(new MemoryStream(bytes, false));
                if (reader.ReadUInt32() != Magic)
                    return false;

                int version = reader.ReadInt32();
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

                message = new LanBeaconMessage(version, port, players, maxPlayers, inProgress, Encoding.UTF8.GetString(title));
                return true;
            }
            catch (EndOfStreamException)
            {
                return false;
            }
        }
    }
}
