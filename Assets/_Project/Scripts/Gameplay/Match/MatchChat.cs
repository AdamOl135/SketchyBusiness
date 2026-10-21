using System;
using System.Collections.Generic;
using Scrubble.Core;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>What a chat line is. System lines carry codes, not text, so the UI can localize them.</summary>
    public enum ChatLineKind : byte
    {
        Message,
        /// <summary>From the drawer or a solved player; only the drawer and solved players receive it.</summary>
        SolvedMessage,
        PlayerJoined,
        PlayerLeft,
        Guessed,
        /// <summary>Private: your guess was one letter off.</summary>
        CloseGuess,
        /// <summary>Private: slow down.</summary>
        RateLimited,
        /// <summary>Private: your message would have revealed the word.</summary>
        LeakBlocked,
        WordWas
    }

    public struct ChatLine : INetworkSerializable
    {
        public ChatLineKind Kind;
        public ulong PlayerIdValue;
        /// <summary>Message text, a player name (join/leave), or the word (WordWas). Already sanitized by the host.</summary>
        public FixedString512Bytes Text;

        public PlayerId PlayerId => new(PlayerIdValue);

        public string TextString => Text.ToString();

        public ChatLine(ChatLineKind kind, PlayerId player, string text)
        {
            Kind = kind;
            PlayerIdValue = player.Value;
            Text = new FixedString512Bytes();
            Text.CopyFromTruncated(text ?? string.Empty);
        }

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref Kind);
            serializer.SerializeValue(ref PlayerIdValue);
            serializer.SerializeValue(ref Text);
        }
    }

    /// <summary>
    /// The shared chat/guess box. Clients send raw text to the host; the host's
    /// <see cref="MatchController"/> decides what it is and who sees it, then delivers lines here.
    /// </summary>
    public sealed class MatchChat : NetworkBehaviour
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private int historyLimit = 100;

        private readonly List<ChatLine> history = new();
        private readonly List<ulong> visibleTargets = new();

        public IReadOnlyList<ChatLine> History => history;

        public event Action<ChatLine> LineReceived;

        public override void OnNetworkSpawn()
        {
            history.Clear();
        }

        /// <summary>Sends a chat line or guess to the host.</summary>
        public void Send(string text)
        {
            if (!IsSpawned || string.IsNullOrWhiteSpace(text))
                return;

            var payload = new FixedString512Bytes();
            payload.CopyFromTruncated(text);
            SendRpc(payload);
        }

        [Rpc(SendTo.Server)]
        private void SendRpc(FixedString512Bytes text, RpcParams rpcParams = default)
        {
            controller.ServerHandleChat(rpcParams.Receive.SenderClientId, text.ToString());
        }

        /// <summary>Host only: deliver a line to the given connections (skipping any not yet in the scene).</summary>
        internal void ServerDeliver(ChatLine line, IReadOnlyList<ulong> clientIds)
        {
            visibleTargets.Clear();
            foreach (ulong clientId in clientIds)
            {
                if (NetworkObject.IsNetworkVisibleTo(clientId))
                    visibleTargets.Add(clientId);
            }

            if (visibleTargets.Count > 0)
                DeliverRpc(line, RpcTarget.Group(visibleTargets, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void DeliverRpc(ChatLine line, RpcParams rpcParams)
        {
            history.Add(line);
            if (history.Count > historyLimit)
                history.RemoveAt(0);
            LineReceived?.Invoke(line);
        }
    }
}
