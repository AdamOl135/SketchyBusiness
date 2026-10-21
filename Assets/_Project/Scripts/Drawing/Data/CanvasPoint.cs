using System;
using UnityEngine;

namespace Scrubble.Drawing
{
    /// <summary>
    /// A point on the canvas in normalized coordinates (0..1, origin bottom-left), quantized to 16 bits
    /// per axis: 4 bytes per point on the wire and independent of the canvas texture resolution.
    /// </summary>
    public readonly struct CanvasPoint : IEquatable<CanvasPoint>
    {
        private const float Scale = ushort.MaxValue;

        public readonly ushort X;
        public readonly ushort Y;

        public CanvasPoint(ushort x, ushort y)
        {
            X = x;
            Y = y;
        }

        public static CanvasPoint FromNormalized(Vector2 normalized) => new(Quantize(normalized.x), Quantize(normalized.y));

        public Vector2 ToNormalized() => new(X / Scale, Y / Scale);

        public Vector2 ToPixels(Vector2 canvasSize) => new(X / Scale * canvasSize.x, Y / Scale * canvasSize.y);

        private static ushort Quantize(float value) => (ushort)Mathf.RoundToInt(Mathf.Clamp01(value) * Scale);

        public bool Equals(CanvasPoint other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is CanvasPoint other && Equals(other);
        public override int GetHashCode() => (X << 16) | Y;
        public override string ToString() => $"({X}, {Y})";
    }
}
