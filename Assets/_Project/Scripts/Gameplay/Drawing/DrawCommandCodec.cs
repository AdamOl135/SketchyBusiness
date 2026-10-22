using Scrubble.Drawing;
using Unity.Netcode;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// Binary wire format for drawing data. Readers never trust counts from the wire:
    /// oversized or truncated input yields null instead of throwing or allocating huge arrays.
    /// </summary>
    internal static class DrawCommandCodec
    {
        /// <summary>Upper bound on points accepted from the wire, independent of config (allocation guard).</summary>
        public const int MaxWirePoints = 1024;

        private const byte FlagStart = 1;
        private const byte FlagEnd = 2;

        // strokeId (4) + tool (1) + color (1) + size (1) + flags (1) + point count (2)
        private const int BatchHeaderSize = 10;

        public static void WriteBatch(FastBufferWriter writer, StrokeBatch batch)
        {
            int count = batch.Points.Length;
            byte flags = (byte)((batch.IsStrokeStart ? FlagStart : 0) | (batch.IsStrokeEnd ? FlagEnd : 0));

            writer.WriteValueSafe(batch.StrokeId);
            writer.WriteValueSafe((byte)batch.Style.Tool);
            writer.WriteValueSafe(batch.Style.ColorIndex);
            writer.WriteValueSafe(batch.Style.SizeIndex);
            writer.WriteValueSafe(flags);
            writer.WriteValueSafe((ushort)count);

            if (!writer.TryBeginWrite(count * 4))
                throw new System.OverflowException("Not enough space to write stroke points.");
            foreach (CanvasPoint point in batch.Points)
            {
                writer.WriteValue(point.X);
                writer.WriteValue(point.Y);
            }
        }

        public static StrokeBatch ReadBatch(FastBufferReader reader)
        {
            if (!reader.TryBeginRead(BatchHeaderSize))
                return null;

            reader.ReadValue(out uint strokeId);
            reader.ReadValue(out byte tool);
            reader.ReadValue(out byte colorIndex);
            reader.ReadValue(out byte sizeIndex);
            reader.ReadValue(out byte flags);
            reader.ReadValue(out ushort count);

            if (count > MaxWirePoints || !reader.TryBeginRead(count * 4))
                return null;

            var points = new CanvasPoint[count];
            for (int i = 0; i < count; i++)
            {
                reader.ReadValue(out ushort x);
                reader.ReadValue(out ushort y);
                points[i] = new CanvasPoint(x, y);
            }

            var style = new BrushStyle((DrawTool)tool, colorIndex, sizeIndex);
            return new StrokeBatch(strokeId, style, (flags & FlagStart) != 0, (flags & FlagEnd) != 0, points);
        }

        public static void WriteCommand(FastBufferWriter writer, DrawCommand command)
        {
            writer.WriteValueSafe((byte)command.Type);
            if (command.Type == DrawCommandType.Stroke)
            {
                WriteBatch(writer, command.Batch);
            }
            else if (command.Type == DrawCommandType.Fill)
            {
                writer.WriteValueSafe(command.FillPoint.X);
                writer.WriteValueSafe(command.FillPoint.Y);
                writer.WriteValueSafe(command.FillColorIndex);
            }
        }

        /// <summary>Returns false on malformed input; the caller should stop reading.</summary>
        public static bool TryReadCommand(FastBufferReader reader, out DrawCommand command)
        {
            command = default;
            if (!reader.TryBeginRead(1))
                return false;

            reader.ReadValue(out byte type);
            switch ((DrawCommandType)type)
            {
                case DrawCommandType.Clear:
                    command = DrawCommand.Clear();
                    return true;

                case DrawCommandType.Stroke:
                    StrokeBatch batch = ReadBatch(reader);
                    if (batch == null)
                        return false;
                    command = DrawCommand.Stroke(batch);
                    return true;

                case DrawCommandType.Fill:
                    if (!reader.TryBeginRead(5))
                        return false;
                    reader.ReadValue(out ushort fillX);
                    reader.ReadValue(out ushort fillY);
                    reader.ReadValue(out byte fillColor);
                    command = DrawCommand.Fill(new CanvasPoint(fillX, fillY), fillColor);
                    return true;

                default:
                    return false;
            }
        }
    }
}
