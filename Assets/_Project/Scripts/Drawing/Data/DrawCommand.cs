namespace Scrubble.Drawing
{
    /// <summary>Kinds of canvas operations. Undo and fill will be added here without changing the sync design.</summary>
    public enum DrawCommandType : byte
    {
        Stroke = 0,
        Clear = 1
    }

    /// <summary>One operation in the canvas history replayed by late joiners.</summary>
    public readonly struct DrawCommand
    {
        public readonly DrawCommandType Type;
        /// <summary>Set for <see cref="DrawCommandType.Stroke"/>, null otherwise.</summary>
        public readonly StrokeBatch Batch;

        private DrawCommand(DrawCommandType type, StrokeBatch batch)
        {
            Type = type;
            Batch = batch;
        }

        public static DrawCommand Stroke(StrokeBatch batch) => new(DrawCommandType.Stroke, batch);
        public static DrawCommand Clear() => new(DrawCommandType.Clear, null);
    }
}
