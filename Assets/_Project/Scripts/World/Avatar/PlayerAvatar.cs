using System;
using System.Collections.Generic;
using Scrubble.Core;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// A player's body in the theater. Spawned by the host (<see cref="AvatarSpawner"/>) as that player's
    /// Netcode player object and tagged with their <see cref="Core.PlayerId"/>, which drives name, color and status.
    /// The owner moves it (<see cref="AvatarMotor"/>); everyone else sees the synced transform.
    /// </summary>
    public sealed class PlayerAvatar : NetworkBehaviour
    {
        private static readonly List<PlayerAvatar> active = new();

        [SerializeField] private AvatarMotor motor;

        private readonly NetworkVariable<ulong> playerIdValue = new();

        /// <summary>All spawned avatars on this machine.</summary>
        public static IReadOnlyList<PlayerAvatar> Active => active;

        /// <summary>The avatar this machine controls, if spawned.</summary>
        public static PlayerAvatar Local { get; private set; }

        public static event Action<PlayerAvatar> LocalSpawned;

        public PlayerId PlayerId => new(playerIdValue.Value);
        public AvatarMotor Motor => motor;

        /// <summary>Raised when the player id arrives or changes.</summary>
        public event Action IdentityChanged;

        public override void OnNetworkSpawn()
        {
            active.Add(this);
            playerIdValue.OnValueChanged += HandleIdChanged;
            if (IsOwner)
            {
                Local = this;
                LocalSpawned?.Invoke(this);
            }
            IdentityChanged?.Invoke();
        }

        public override void OnNetworkDespawn()
        {
            active.Remove(this);
            playerIdValue.OnValueChanged -= HandleIdChanged;
            if (Local == this)
                Local = null;
        }

        /// <summary>Host only: bind this avatar to a player.</summary>
        public void ServerSetPlayerId(PlayerId player)
        {
            if (IsServer)
                playerIdValue.Value = player.Value;
        }

        /// <summary>Host only: move this avatar (the owner applies it, since the owner has movement authority).</summary>
        public void ServerTeleport(Vector3 position, float yaw)
        {
            if (IsServer)
                TeleportRpc(position, yaw);
        }

        [Rpc(SendTo.Owner, InvokePermission = RpcInvokePermission.Server)]
        private void TeleportRpc(Vector3 position, float yaw)
        {
            motor.Teleport(position, yaw);
        }

        private void HandleIdChanged(ulong previous, ulong current) => IdentityChanged?.Invoke();
    }
}
