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
        /// <summary>Server time at which the item vanishes if nobody takes it (0 = it stays); the prop blinks before then.</summary>
        public double ExpiresAt;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref Available);
            serializer.SerializeValue(ref Variant);
            serializer.SerializeValue(ref ExpiresAt);
        }

        public bool Equals(PickupState other) => Position == other.Position && Available == other.Available && Variant == other.Variant && ExpiresAt == other.ExpiresAt;
        public override bool Equals(object obj) => obj is PickupState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Position, Available, Variant, ExpiresAt);
    }

    /// <summary>A player's ammo and bat as sent to them by the host.</summary>
    public struct NetSabotageAmmo : INetworkSerializable
    {
        public byte Tomatoes;
        public byte ShakeBombs;
        public byte Carried;
        /// <summary>Server time when the next throw is allowed.</summary>
        public double CooldownEndsAt;
        public byte Poop;
        public byte CarriedPoop;
        /// <summary>Hits left on the bat this player holds; 0 = none.</summary>
        public byte BatHitsLeft;
        /// <summary>Server time when the next bat swing is allowed.</summary>
        public double BatCooldownEndsAt;
        public byte CarriedBombs;
        public byte Needles;
        public byte Serum;
        public bool SerumActive;
        public bool Carrying;
        /// <summary>0 = both eyes, 1 = left blacked out, 2 = right.</summary>
        public byte BlindEye;
        public byte NeckBombs;
        public byte Potions;
        /// <summary>Chops of fuel left in the chainsaw this player holds; 0 = none.</summary>
        public byte Chainsaw;

        public static NetSabotageAmmo From(SabotageAmmo ammo) => new()
        {
            Chainsaw = (byte)Mathf.Clamp(ammo.Chainsaw, 0, byte.MaxValue),
            CarriedBombs = (byte)Mathf.Clamp(ammo.CarriedBombs, 0, byte.MaxValue),
            Needles = (byte)Mathf.Clamp(ammo.Needles, 0, byte.MaxValue),
            Serum = (byte)Mathf.Clamp(ammo.Serum, 0, byte.MaxValue),
            SerumActive = ammo.SerumActive,
            Carrying = ammo.Carrying,
            BlindEye = ammo.BlindEye,
            NeckBombs = (byte)Mathf.Clamp(ammo.NeckBombs, 0, byte.MaxValue),
            Potions = (byte)Mathf.Clamp(ammo.Potions, 0, byte.MaxValue),
            Tomatoes = (byte)Mathf.Clamp(ammo.Tomatoes, 0, byte.MaxValue),
            ShakeBombs = (byte)Mathf.Clamp(ammo.ShakeBombs, 0, byte.MaxValue),
            Carried = (byte)Mathf.Clamp(ammo.Carried, 0, byte.MaxValue),
            CooldownEndsAt = ammo.CooldownEndsAt,
            Poop = (byte)Mathf.Clamp(ammo.Poop, 0, byte.MaxValue),
            CarriedPoop = (byte)Mathf.Clamp(ammo.CarriedPoop, 0, byte.MaxValue),
            BatHitsLeft = (byte)Mathf.Clamp(ammo.BatHitsLeft, 0, byte.MaxValue),
            BatCooldownEndsAt = ammo.BatCooldownEndsAt
        };

        public SabotageAmmo ToAmmo() => new(Tomatoes, ShakeBombs, Carried, CooldownEndsAt, Poop, CarriedPoop, BatHitsLeft, BatCooldownEndsAt,
            CarriedBombs, Needles, Serum, SerumActive, Carrying, BlindEye, NeckBombs, Potions, Chainsaw);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Tomatoes);
            serializer.SerializeValue(ref ShakeBombs);
            serializer.SerializeValue(ref Carried);
            serializer.SerializeValue(ref CooldownEndsAt);
            serializer.SerializeValue(ref Poop);
            serializer.SerializeValue(ref CarriedPoop);
            serializer.SerializeValue(ref BatHitsLeft);
            serializer.SerializeValue(ref BatCooldownEndsAt);
            serializer.SerializeValue(ref CarriedBombs);
            serializer.SerializeValue(ref Needles);
            serializer.SerializeValue(ref Serum);
            serializer.SerializeValue(ref SerumActive);
            serializer.SerializeValue(ref Carrying);
            serializer.SerializeValue(ref BlindEye);
            serializer.SerializeValue(ref NeckBombs);
            serializer.SerializeValue(ref Potions);
            serializer.SerializeValue(ref Chainsaw);
        }
    }

    /// <summary>Which prop a <see cref="PickupState.Variant"/> shows: 0-2 tomato props, then the poop pile and the bat.</summary>
    public static class PickupVariants
    {
        public const byte PoopPile = 3;
        public const byte Bat = 4;
        public const byte ShakeBomb = 5;
        public const byte Needle = 6;
        public const byte Serum = 7;
        public const byte Coin = 8;
        public const byte NeckBomb = 9;
        public const byte Potion = 10;
        public const byte Chainsaw = 11;

        public static PickupKind KindOf(byte variant) => variant switch
        {
            PoopPile => PickupKind.Poop,
            Bat => PickupKind.Bat,
            ShakeBomb => PickupKind.ShakeBomb,
            Needle => PickupKind.Needle,
            Serum => PickupKind.Serum,
            Coin => PickupKind.Coin,
            NeckBomb => PickupKind.NeckBomb,
            Potion => PickupKind.Potion,
            Chainsaw => PickupKind.Chainsaw,
            _ => PickupKind.Tomato
        };
    }

    /// <summary>A broken neck in the replicated list: whose, and the server time it heals.</summary>
    public struct NeckState : INetworkSerializable, IEquatable<NeckState>
    {
        public ulong PlayerValue;
        public double EndTime;

        public PlayerId Player => new(PlayerValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref PlayerValue);
            serializer.SerializeValue(ref EndTime);
        }

        public bool Equals(NeckState other) => PlayerValue == other.PlayerValue && EndTime == other.EndTime;

        public override bool Equals(object obj) => obj is NeckState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(PlayerValue, EndTime);
    }

    /// <summary>A player whose controls are reversed, in the replicated list: whose, and the server time they return to normal.</summary>
    public struct ConfusionState : INetworkSerializable, IEquatable<ConfusionState>
    {
        public ulong PlayerValue;
        public double EndTime;

        public PlayerId Player => new(PlayerValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref PlayerValue);
            serializer.SerializeValue(ref EndTime);
        }

        public bool Equals(ConfusionState other) => PlayerValue == other.PlayerValue && EndTime == other.EndTime;

        public override bool Equals(object obj) => obj is ConfusionState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(PlayerValue, EndTime);
    }

    /// <summary>A chainsaw victim in the replicated list: whose, when they grow back, and when their legs regrow.</summary>
    public struct ShrinkState : INetworkSerializable, IEquatable<ShrinkState>
    {
        public ulong PlayerValue;
        public double EndTime;
        public double LegsCutEndTime;

        public PlayerId Player => new(PlayerValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref PlayerValue);
            serializer.SerializeValue(ref EndTime);
            serializer.SerializeValue(ref LegsCutEndTime);
        }

        public bool Equals(ShrinkState other) => PlayerValue == other.PlayerValue && EndTime == other.EndTime && LegsCutEndTime == other.LegsCutEndTime;

        public override bool Equals(object obj) => obj is ShrinkState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(PlayerValue, EndTime, LegsCutEndTime);
    }

    /// <summary>The host's verdict on one chainsaw chop, sent to everyone (the swing, the sound and the sawdust).</summary>
    public struct ChainsawResult : INetworkSerializable
    {
        public ushort Id;
        public ulong ChopperValue;
        /// <summary>The player chopped (0 = nobody).</summary>
        public ulong TargetValue;
        /// <summary>The chop counted: the target is shrunk.</summary>
        public bool Applied;
        /// <summary>That chop used the last of the fuel.</summary>
        public bool OutOfFuel;
        public Vector3 Point;

        public PlayerId Chopper => new(ChopperValue);
        public PlayerId Target => new(TargetValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref ChopperValue);
            serializer.SerializeValue(ref TargetValue);
            serializer.SerializeValue(ref Applied);
            serializer.SerializeValue(ref OutOfFuel);
            serializer.SerializeValue(ref Point);
        }
    }

    /// <summary>One stink cloud in the replicated list (late joiners see the clouds that are still alive).</summary>
    public struct CloudState : INetworkSerializable, IEquatable<CloudState>
    {
        public ushort Id;
        public Vector3 Position;
        public double StartTime;
        public double EndTime;
        public bool Fading;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref Position);
            serializer.SerializeValue(ref StartTime);
            serializer.SerializeValue(ref EndTime);
            serializer.SerializeValue(ref Fading);
        }

        public bool Equals(CloudState other) =>
            Id == other.Id && Position == other.Position && StartTime == other.StartTime && EndTime == other.EndTime && Fading == other.Fading;

        public override bool Equals(object obj) => obj is CloudState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(Id, Position, StartTime, EndTime, Fading);
    }

    /// <summary>The host's verdict on one bat swing, sent to everyone (the swing animation, the sound and the victim's fall).</summary>
    public struct BatSwingResult : INetworkSerializable
    {
        public ushort Id;
        public ulong SwingerValue;
        /// <summary>The player hit (0 = nobody).</summary>
        public ulong TargetValue;
        /// <summary>The hit counted (the victim falls over).</summary>
        public bool Applied;
        /// <summary>That hit broke the bat.</summary>
        public bool Broke;
        /// <summary>Unit direction the victim is sent in (horizontal).</summary>
        public Vector3 Direction;
        public float KnockbackMeters;
        public float KnockbackSeconds;
        public float TumbleSeconds;
        public Vector3 Point;

        public PlayerId Swinger => new(SwingerValue);
        public PlayerId Target => new(TargetValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref SwingerValue);
            serializer.SerializeValue(ref TargetValue);
            serializer.SerializeValue(ref Applied);
            serializer.SerializeValue(ref Broke);
            serializer.SerializeValue(ref Direction);
            serializer.SerializeValue(ref KnockbackMeters);
            serializer.SerializeValue(ref KnockbackSeconds);
            serializer.SerializeValue(ref TumbleSeconds);
            serializer.SerializeValue(ref Point);
        }
    }

    /// <summary>The host's verdict on one needle injection, sent to everyone (the jab animation and sound).</summary>
    public struct NeedleResult : INetworkSerializable
    {
        public ushort Id;
        public ulong InjectorValue;
        public ulong TargetValue;
        public bool Applied;
        /// <summary>1 = the victim's left eye went dark, 2 = right.</summary>
        public byte Eye;
        public Vector3 Point;

        public PlayerId Injector => new(InjectorValue);
        public PlayerId Target => new(TargetValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Id);
            serializer.SerializeValue(ref InjectorValue);
            serializer.SerializeValue(ref TargetValue);
            serializer.SerializeValue(ref Applied);
            serializer.SerializeValue(ref Eye);
            serializer.SerializeValue(ref Point);
        }
    }

    /// <summary>One player held overhead by another (replicated, so every machine poses them and the held player follows).</summary>
    public struct CarryState : INetworkSerializable, IEquatable<CarryState>
    {
        public ulong CarrierValue;
        public ulong TargetValue;

        public PlayerId Carrier => new(CarrierValue);
        public PlayerId Target => new(TargetValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref CarrierValue);
            serializer.SerializeValue(ref TargetValue);
        }

        public bool Equals(CarryState other) => CarrierValue == other.CarrierValue && TargetValue == other.TargetValue;
        public override bool Equals(object obj) => obj is CarryState other && Equals(other);
        public override int GetHashCode() => HashCode.Combine(CarrierValue, TargetValue);
    }

    /// <summary>A carried player was thrown: the held player's own machine launches them.</summary>
    public struct PlayerThrown : INetworkSerializable
    {
        public ulong ThrowerValue;
        public ulong TargetValue;
        /// <summary>Unit direction (horizontal).</summary>
        public Vector3 Direction;
        public float Meters;
        public float TumbleSeconds;

        public PlayerId Thrower => new(ThrowerValue);
        public PlayerId Target => new(TargetValue);

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref ThrowerValue);
            serializer.SerializeValue(ref TargetValue);
            serializer.SerializeValue(ref Direction);
            serializer.SerializeValue(ref Meters);
            serializer.SerializeValue(ref TumbleSeconds);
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
