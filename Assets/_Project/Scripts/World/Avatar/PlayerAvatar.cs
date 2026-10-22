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
        [SerializeField] private AvatarAnimator animator;

        private readonly NetworkVariable<ulong> playerIdValue = new();

        /// <summary>All spawned avatars on this machine.</summary>
        public static IReadOnlyList<PlayerAvatar> Active => active;

        /// <summary>The avatar this machine controls, if spawned.</summary>
        public static PlayerAvatar Local { get; private set; }

        public static event Action<PlayerAvatar> LocalSpawned;

        public PlayerId PlayerId => new(playerIdValue.Value);
        public AvatarMotor Motor => motor;
        public AvatarAnimator Animator => animator;

        private AvatarRig rig;

        /// <summary>The visual parts (arms, feet, accessory socket).</summary>
        public AvatarRig Rig => rig != null ? rig : rig = GetComponent<AvatarRig>();

        /// <summary>Where a throw leaves the right hand (world space).</summary>
        public Vector3 HandPosition => transform.TransformPoint(new Vector3(0.45f, 0.9f, 0.25f));

        /// <summary>Host only: until this server time the speed check skips this avatar (it is being carried or thrown).</summary>
        public double SpeedGraceUntil { get; set; }

        /// <summary>This avatar's own body is hidden from its owner's camera (first person, the drawer's eyes).</summary>
        public bool BodyHidden { get; private set; }

        /// <summary>
        /// Hides or shows the whole body for the local camera: meshes keep casting shadows, text and accessory parts
        /// are switched off. Only ever used on the local player's avatar.
        /// </summary>
        public void SetBodyHidden(bool hidden)
        {
            BodyHidden = hidden;
            ApplyBodyHidden();
        }

        /// <summary>Re-applies the hidden state after parts were added (a new accessory).</summary>
        public void RefreshBodyHidden()
        {
            if (BodyHidden)
                ApplyBodyHidden();
        }

        private void ApplyBodyHidden()
        {
            foreach (Renderer part in GetComponentsInChildren<Renderer>(true))
            {
                if (part.GetComponent<TMPro.TMP_Text>() != null)
                    part.enabled = !BodyHidden;
                else
                    part.shadowCastingMode = BodyHidden ? UnityEngine.Rendering.ShadowCastingMode.ShadowsOnly : UnityEngine.Rendering.ShadowCastingMode.On;
            }
        }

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

        /// <summary>The spawned avatar of a player on this machine, or null.</summary>
        public static PlayerAvatar Find(PlayerId player)
        {
            foreach (PlayerAvatar avatar in active)
            {
                if (avatar.PlayerId == player)
                    return avatar;
            }
            return null;
        }

        private void HandleIdChanged(ulong previous, ulong current) => IdentityChanged?.Invoke();
    }
}
