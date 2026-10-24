using System;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Networking;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// Networked emotes. A player asks the host to play one; the host checks the value and the cooldown
    /// (<see cref="EmoteLimiter"/>) and tells everyone, including the sender, who emoted what. The visuals listen to
    /// <see cref="Emoted"/>; nothing here touches avatars or UI.
    /// </summary>
    public sealed class EmoteController : NetworkBehaviour
    {
        [Tooltip("Seconds between one player's emotes (enforced by the host).")]
        [SerializeField] private float cooldownSeconds = 2f;

        private EmoteLimiter limiter;
        private NetworkSessionBehaviour session;

        /// <summary>Someone emoted (every peer, including the sender).</summary>
        public event Action<PlayerId, EmoteKind> Emoted;

        public override void OnNetworkSpawn()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            limiter = IsServer ? new EmoteLimiter(cooldownSeconds) : null;
        }

        /// <summary>Asks to play an emote (the host may refuse: bad value or too soon).</summary>
        public void Request(EmoteKind kind)
        {
            if (IsSpawned)
                RequestRpc((byte)kind);
        }

        [Rpc(SendTo.Server)]
        private void RequestRpc(byte kind, RpcParams rpcParams = default)
        {
            if (limiter == null || session == null || !Emotes.IsValid(kind))
                return;
            if (!session.TryGetPlayerByClientId(rpcParams.Receive.SenderClientId, out SessionPlayer sender))
                return;
            if (!limiter.TryUse(sender.PlayerId, Time.unscaledTimeAsDouble))
                return;

            PlayedRpc(sender.PlayerId.Value, kind);
        }

        [Rpc(SendTo.ClientsAndHost, InvokePermission = RpcInvokePermission.Server)]
        private void PlayedRpc(ulong playerValue, byte kind)
        {
            if (Emotes.IsValid(kind))
                Emoted?.Invoke(new PlayerId(playerValue), (EmoteKind)kind);
        }
    }
}
