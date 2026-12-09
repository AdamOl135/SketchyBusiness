using System;

namespace Scrubble.Core
{
    /// <summary>
    /// Platform-agnostic identifier for a player. Direct connections use a random value generated
    /// per launch; custom identity providers can supply any stable 64-bit id.
    /// </summary>
    [Serializable]
    public readonly struct PlayerId : IEquatable<PlayerId>
    {
        public readonly ulong Value;

        public PlayerId(ulong value)
        {
            Value = value;
        }

        public bool IsValid => Value != 0;

        /// <summary>Creates a random, non-zero id. Not persistent: intended for dev/direct sessions.</summary>
        public static PlayerId CreateRandom()
        {
            ulong value = BitConverter.ToUInt64(Guid.NewGuid().ToByteArray(), 0);
            return new PlayerId(value == 0 ? 1 : value);
        }

        public bool Equals(PlayerId other) => Value == other.Value;
        public override bool Equals(object obj) => obj is PlayerId other && Equals(other);
        public override int GetHashCode() => Value.GetHashCode();
        public override string ToString() => Value.ToString("X16");

        public static bool operator ==(PlayerId a, PlayerId b) => a.Value == b.Value;
        public static bool operator !=(PlayerId a, PlayerId b) => a.Value != b.Value;
    }
}
