using System;

namespace Scrubble.Drawing
{
    public enum DrawTool : byte
    {
        Pen = 0,
        Eraser = 1,
        /// <summary>The paint bucket: fills the region under the pointer (a click, not a stroke).</summary>
        Fill = 2
    }

    /// <summary>How a stroke is painted. Indices refer to <see cref="ColorPalette"/> and <see cref="DrawingConfig"/>.</summary>
    public readonly struct BrushStyle : IEquatable<BrushStyle>
    {
        public readonly DrawTool Tool;
        public readonly byte ColorIndex;
        public readonly byte SizeIndex;

        public BrushStyle(DrawTool tool, byte colorIndex, byte sizeIndex)
        {
            Tool = tool;
            ColorIndex = colorIndex;
            SizeIndex = sizeIndex;
        }

        public bool Equals(BrushStyle other) => Tool == other.Tool && ColorIndex == other.ColorIndex && SizeIndex == other.SizeIndex;
        public override bool Equals(object obj) => obj is BrushStyle other && Equals(other);
        public override int GetHashCode() => HashCode.Combine((byte)Tool, ColorIndex, SizeIndex);
    }
}
