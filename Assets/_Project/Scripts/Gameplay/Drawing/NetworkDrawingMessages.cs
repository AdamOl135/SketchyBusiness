using System.Collections.Generic;
using Scrubble.Drawing;
using Unity.Netcode;

namespace Scrubble.Gameplay
{
    /// <summary>RPC parameter wrapper for one <see cref="StrokeBatch"/>. <see cref="Value"/> is null if the wire data was malformed.</summary>
    public struct NetStrokeBatch : INetworkSerializable
    {
        public StrokeBatch Value;

        public NetStrokeBatch(StrokeBatch value)
        {
            Value = value;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            if (serializer.IsWriter)
                DrawCommandCodec.WriteBatch(serializer.GetFastBufferWriter(), Value);
            else
                Value = DrawCommandCodec.ReadBatch(serializer.GetFastBufferReader());
        }
    }

    /// <summary>
    /// RPC parameter carrying a slice of the host's canvas history to a late joiner.
    /// Writes straight from the history list (no copy); reads into <see cref="Received"/>.
    /// </summary>
    public struct NetHistoryChunk : INetworkSerializable
    {
        /// <summary>Allocation guard for counts read from the wire.</summary>
        private const int MaxCommandsPerChunk = 4096;

        private IReadOnlyList<DrawCommand> source;
        private int start;
        private int count;

        public List<DrawCommand> Received;

        public NetHistoryChunk(IReadOnlyList<DrawCommand> source, int start, int count)
        {
            this.source = source;
            this.start = start;
            this.count = count;
            Received = null;
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            if (serializer.IsWriter)
            {
                FastBufferWriter writer = serializer.GetFastBufferWriter();
                writer.WriteValueSafe((ushort)count);
                for (int i = start; i < start + count; i++)
                    DrawCommandCodec.WriteCommand(writer, source[i]);
                return;
            }

            FastBufferReader reader = serializer.GetFastBufferReader();
            Received = new List<DrawCommand>();
            if (!reader.TryBeginRead(sizeof(ushort)))
                return;

            reader.ReadValue(out ushort received);
            if (received > MaxCommandsPerChunk)
                return;

            for (int i = 0; i < received; i++)
            {
                if (!DrawCommandCodec.TryReadCommand(reader, out DrawCommand command))
                    return;
                Received.Add(command);
            }
        }
    }
}
