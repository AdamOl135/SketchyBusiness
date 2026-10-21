using System;
using System.IO;
using System.Text;
using Scrubble.Core;

namespace Scrubble.Networking
{
    /// <summary>
    /// Data a client sends with its connection request. The host validates it in connection approval.
    /// Parsing is defensive because the bytes come from an untrusted peer.
    /// </summary>
    public readonly struct ConnectionPayload
    {
        public readonly int ProtocolVersion;
        public readonly PlayerId PlayerId;
        public readonly string DisplayName;

        public ConnectionPayload(int protocolVersion, PlayerId playerId, string displayName)
        {
            ProtocolVersion = protocolVersion;
            PlayerId = playerId;
            DisplayName = displayName ?? string.Empty;
        }

        public byte[] ToBytes()
        {
            using var stream = new MemoryStream();
            using (var writer = new BinaryWriter(stream, Encoding.UTF8))
            {
                writer.Write(ProtocolVersion);
                writer.Write(PlayerId.Value);
                writer.Write(DisplayName);
            }
            return stream.ToArray();
        }

        public static bool TryParse(byte[] bytes, int maxBytes, out ConnectionPayload payload)
        {
            payload = default;
            if (bytes == null || bytes.Length == 0 || bytes.Length > maxBytes)
                return false;

            try
            {
                using var reader = new BinaryReader(new MemoryStream(bytes, false), Encoding.UTF8);
                int version = reader.ReadInt32();
                ulong id = reader.ReadUInt64();
                string name = reader.ReadString();
                payload = new ConnectionPayload(version, new PlayerId(id), name);
                return true;
            }
            catch (Exception exception) when (exception is EndOfStreamException || exception is IOException || exception is FormatException || exception is ArgumentException)
            {
                return false;
            }
        }
    }
}
