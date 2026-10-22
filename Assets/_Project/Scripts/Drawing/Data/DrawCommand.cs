namespace Scrubble.Drawing
{
    /// <summary>Kinds of canvas operations. Undo will be added here without changing the sync design.</summary>
    public enum DrawCommandType : byte
    {
        Stroke = 0,
        Clear = 1,
        Fill = 2
    }

    /// <summary>One operation in the canvas history replayed by late joiners.</summary>
    public readonly struct DrawCommand
    {
        public readonly DrawCommandType Type;
        /// <summary>Set for <see cref="DrawCommandType.Stroke"/>, null otherwise.</summary>
        public readonly StrokeBatch Batch;
        /// <summary>Set for <see cref="DrawCommandType.Fill"/>: where the bucket was clicked.</summary>
        public readonly CanvasPoint FillPoint;
        /// <summary>Set for <see cref="DrawCommandType.Fill"/>: the palette colour poured in.</summary>
        public readonly byte FillColorIndex;

        private DrawCommand(DrawCommandType type, StrokeBatch batch, CanvasPoint fillPoint = default, byte fillColorIndex = 0)
        {
            Type = type;
            Batch = batch;
            FillPoint = fillPoint;
            FillColorIndex = fillColorIndex;
        }

        /// <summary>Rough serialized size, used to chunk the late-join history.</summary>
        public int ApproximateWireSize => Type switch
        {
            DrawCommandType.Stroke => 1 + (Batch?.ApproximateWireSize ?? 0),
            DrawCommandType.Fill => 6,
            _ => 1
        };

        public static DrawCommand Stroke(StrokeBatch batch) => new(DrawCommandType.Stroke, batch);
        public static DrawCommand Clear() => new(DrawCommandType.Clear, null);
        public static DrawCommand Fill(CanvasPoint point, byte colorIndex) => new(DrawCommandType.Fill, null, point, colorIndex);
    }
}
