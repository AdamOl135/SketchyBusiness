using System;
using Scrubble.Core;
using Scrubble.Game;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>A throw the host accepted; every machine simulates the flight from this one message.</summary>
    public struct ProjectileLaunch : INetworkSerializable
    {
        public ushort Id;
        /// <summary>The thrower's own request number, so their predicted projectile can be matched up.</summary>
        public ushort RequestId;
        public ulong ThrowerValue;
        public SabotageKind Kind;
        public Vector3 Origin;
        public Vector3 Velocity;
        /// <summary>Server time of the launch.</summary>
        public double LaunchTime;

        public PlayerId Thrower => new(ThrowerValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref RequestId);
            serializer.SerializeValue(ref ThrowerValue);
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref Origin);
            serializer.SerializeValue(ref Velocity);
            serializer.SerializeValue(ref LaunchTime);
        }
    }

    public enum ImpactKind : byte
    {
        /// <summary>Flew too long or fell out of the room; just disappears.</summary>
        Expired,
        Environment,
        Avatar
    }

    /// <summary>Where and on what a projectile landed, and whether its effect applies to the victim.</summary>
    public struct ProjectileImpact : INetworkSerializable
    {
        public ushort Id;
        public ImpactKind Kind;
        public SabotageKind Projectile;
        /// <summary>The avatar's player (Avatar impacts only).</summary>
        public ulong TargetValue;
        public Vector3 Point;
        public Vector3 Normal;
        /// <summary>The victim gets the effect (a valid target, not immune).</summary>
        public bool Applied;
        public float ShakeSeconds;

        public PlayerId Target => new(TargetValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref Projectile);
            serializer.SerializeValue(ref TargetValue);
            serializer.SerializeValue(ref Point);
            serializer.SerializeValue(ref Normal);
            serializer.SerializeValue(ref Applied);
            serializer.SerializeValue(ref ShakeSeconds);
        }
    }

    /// <summary>One pickup slot in the theater (replicated, so late joiners see them).</summary>
    public struct PickupState : INetworkSerializable, IEquatable<PickupState>
    {
        public Vector3 Position;
        public bool Available;
        /// <summary>Which prop to show (crate, cabbage, ...); purely visual.</summary>
        public byte Variant;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Available);
            serializer.SerializeValue(ref Variant);
        }

        public bool Equals(PickupState other) => Position == other.Position && Available == other.Available && Variant == other.Variant;
        public override bool Equals(object obj) => obj is PickupState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Position, Available, Variant);
    }

    /// <summary>A player's ammo as sent to them by the host.</summary>
    public struct NetSabotageAmmo : INetworkSerializable
    {
        public byte Tomatoes;
        public byte ShakeBombs;
        public byte Carried;
        /// <summary>Server time when the next throw is allowed.</summary>
        public double CooldownEndsAt;

        public static NetSabotageAmmo From(SabotageAmmo ammo) => new()
        {
            Tomatoes = (byte)Mathf.Clamp(ammo.Tomatoes, 0, byte.MaxValue),
            ShakeBombs = (byte)Mathf.Clamp(ammo.ShakeBombs, 0, byte.MaxValue),
            Carried = (byte)Mathf.Clamp(ammo.Carried, 0, byte.MaxValue),
            CooldownEndsAt = ammo.CooldownEndsAt
        };

        public SabotageAmmo ToAmmo() => new(Tomatoes, ShakeBombs, Carried, CooldownEndsAt);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Tomatoes);
            serializer.SerializeValue(ref ShakeBombs);
            serializer.SerializeValue(ref Carried);
            serializer.SerializeValue(ref CooldownEndsAt);
        }
    }

    /// <summary>What the host's hit test touched: an avatar (valid player) or level geometry.</summary>
    public struct SabotageCastHit
    {
        public Vector3 Point;
        public Vector3 Normal;
        /// <summary>Invalid when the projectile hit the environment.</summary>
        public PlayerId Player;
    }
}
