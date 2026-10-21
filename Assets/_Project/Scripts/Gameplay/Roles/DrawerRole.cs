using System;
using System.Collections.Generic;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// Host-authoritative "who may draw right now". Phase 1 defaults to the host; the round system
    /// (Phase 2) will call <see cref="AssignDrawer"/> each turn.
    /// </summary>
    public sealed class DrawerRole : NetworkBehaviour
    {
        public const ulong NoDrawer = ulong.MaxValue;

        [Tooltip("Assign the host as drawer when the session starts and when the drawer leaves.")]
        [SerializeField] private bool hostIsDefaultDrawer = true;

        private readonly NetworkVariable<ulong> drawerClientId = new(
            NoDrawer, NetworkVariableReadPermission.Everyone, NetworkVariableWritePermission.Server);

        public ulong DrawerClientId => drawerClientId.Value;

        /// <summary>True while a session is running (lets UI check without referencing Netcode).</summary>
        public bool IsActive => IsSpawned;

        public bool IsLocalDrawer => IsSpawned && drawerClientId.Value != NoDrawer && drawerClientId.Value == NetworkManager.LocalClientId;

        /// <summary>Raised on every peer when the drawer changes (argument: new drawer client id).</summary>
        public event Action<ulong> DrawerChanged;

        public bool IsDrawer(ulong clientId) => drawerClientId.Value != NoDrawer && drawerClientId.Value == clientId;

        public override void OnNetworkSpawn()
        {
            drawerClientId.OnValueChanged += HandleDrawerValueChanged;

            if (IsServer)
            {
                NetworkManager.OnConnectionEvent += HandleConnectionEvent;
                drawerClientId.Value = DefaultDrawer();
            }

            DrawerChanged?.Invoke(drawerClientId.Value);
        }

        public override void OnNetworkDespawn()
        {
            drawerClientId.OnValueChanged -= HandleDrawerValueChanged;
            if (IsServer && NetworkManager != null)
                NetworkManager.OnConnectionEvent -= HandleConnectionEvent;
            DrawerChanged?.Invoke(NoDrawer);
        }

        /// <summary>Host only. Makes <paramref name="clientId"/> the drawer (or <see cref="NoDrawer"/>).</summary>
        public void AssignDrawer(ulong clientId)
        {
            if (!IsServer)
            {
                Debug.LogWarning("[DrawerRole] Only the host can assign the drawer.");
                return;
            }

            if (clientId != NoDrawer && !NetworkManager.ConnectedClients.ContainsKey(clientId))
                return;

            drawerClientId.Value = clientId;
        }

        /// <summary>Host only debug helper: passes the drawer role to the next connected player.</summary>
        public void AssignNextDrawer()
        {
            if (!IsServer)
                return;

            IReadOnlyList<ulong> clients = NetworkManager.ConnectedClientsIds;
            if (clients.Count == 0)
                return;

            int currentIndex = -1;
            for (int i = 0; i < clients.Count; i++)
            {
                if (clients[i] == drawerClientId.Value)
                    currentIndex = i;
            }

            AssignDrawer(clients[(currentIndex + 1) % clients.Count]);
        }

        private ulong DefaultDrawer() => hostIsDefaultDrawer ? NetworkManager.LocalClientId : NoDrawer;

        private void HandleConnectionEvent(NetworkManager manager, ConnectionEventData data)
        {
            if (data.EventType == ConnectionEvent.ClientDisconnected && data.ClientId == drawerClientId.Value)
                drawerClientId.Value = DefaultDrawer();
        }

        private void HandleDrawerValueChanged(ulong previous, ulong current)
        {
            DrawerChanged?.Invoke(current);
        }
    }
}
