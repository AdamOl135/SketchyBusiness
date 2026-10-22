using Scrubble.Core;
using Scrubble.Networking;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Host only: gives every connected player an avatar in the audience area, including players who join
    /// mid-round. Netcode removes a player's avatar when they disconnect, and all avatars when the scene unloads.
    /// </summary>
    public sealed class AvatarSpawner : NetworkBehaviour
    {
        [SerializeField] private NetworkObject avatarPrefab;
        [SerializeField] private MapLoader maps;

        private readonly System.Random random = new();
        private NetworkSessionBehaviour session;

        public override void OnNetworkSpawn()
        {
            if (!IsServer)
                return;

            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            NetworkManager.OnConnectionEvent += HandleConnectionEvent;
            if (session != null)
                session.PlayersChanged += AssignMissingIdentities;

            foreach (ulong clientId in NetworkManager.ConnectedClientsIds)
                SpawnFor(clientId);
        }

        public override void OnNetworkDespawn()
        {
            if (NetworkManager != null)
                NetworkManager.OnConnectionEvent -= HandleConnectionEvent;
            if (session != null)
                session.PlayersChanged -= AssignMissingIdentities;
        }

        private void HandleConnectionEvent(NetworkManager manager, ConnectionEventData data)
        {
            // ClientConnected arrives once the client has loaded the scene, so it can receive the spawn.
            if (data.EventType == ConnectionEvent.ClientConnected)
                SpawnFor(data.ClientId);
        }

        private void SpawnFor(ulong clientId)
        {
            if (!NetworkManager.ConnectedClients.TryGetValue(clientId, out NetworkClient client) || client.PlayerObject != null)
                return;

            SpawnArea spawnArea = maps.Current.SpawnArea;
            NetworkObject instance = Instantiate(avatarPrefab, spawnArea.RandomPoint(random), Quaternion.Euler(0f, spawnArea.FacingYaw, 0f));
            instance.SpawnAsPlayerObject(clientId, destroyWithScene: true);
            AssignIdentity(instance.GetComponent<PlayerAvatar>(), clientId);
        }

        /// <summary>The session's player list can lag the connection by a frame; fill in ids as it catches up.</summary>
        private void AssignMissingIdentities()
        {
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                if (!avatar.PlayerId.IsValid)
                    AssignIdentity(avatar, avatar.OwnerClientId);
            }
        }

        private void AssignIdentity(PlayerAvatar avatar, ulong clientId)
        {
            if (session != null && session.TryGetPlayerByClientId(clientId, out SessionPlayer player))
                avatar.ServerSetPlayerId(player.PlayerId);
        }
    }
}
