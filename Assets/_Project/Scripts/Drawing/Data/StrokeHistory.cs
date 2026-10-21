using System.Collections.Generic;

namespace Scrubble.Drawing
{
    /// <summary>
    /// The host's record of everything currently on the canvas. A Clear compacts the history
    /// (everything before it is dropped), so late joiners never replay wiped strokes.
    /// </summary>
    public sealed class StrokeHistory
    {
        private readonly List<DrawCommand> commands = new();
        private readonly int maxPoints;

        public StrokeHistory(int maxPoints)
        {
            this.maxPoints = maxPoints;
        }

        public IReadOnlyList<DrawCommand> Commands => commands;
        public int CommandCount => commands.Count;
        public int StrokeCount { get; private set; }
        public int PointCount { get; private set; }

        /// <summary>Applies a command. Returns false if a stroke batch was refused because the point budget is used up.</summary>
        public bool TryApply(DrawCommand command)
        {
            switch (command.Type)
            {
                case DrawCommandType.Clear:
                    commands.Clear();
                    StrokeCount = 0;
                    PointCount = 0;
                    return true;

                case DrawCommandType.Stroke:
                    StrokeBatch batch = command.Batch;
                    if (batch == null || PointCount + batch.Points.Length > maxPoints)
                        return false;

                    commands.Add(command);
                    PointCount += batch.Points.Length;
                    if (batch.IsStrokeStart)
                        StrokeCount++;
                    return true;

                default:
                    return false;
            }
        }
    }
}
