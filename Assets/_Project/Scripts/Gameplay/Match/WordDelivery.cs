using System;
using System.Collections.Generic;
using Unity.Collections;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>Wire form of the drawer's word choices (bounded on read).</summary>
    public struct NetWordChoices : INetworkSerializable
    {
        private const int MaxChoices = 8;

        public int TurnSerial;
        public List<string> Words;

        public void NetworkSerialize<T>(BufferSerializer<T> serializer) where T : IReaderWriter
        {
            serializer.SerializeValue(ref TurnSerial);

            int count = Words?.Count ?? 0;
            serializer.SerializeValue(ref count);
            if (serializer.IsReader)
            {
                Words = new List<string>();
                count = Math.Clamp(count, 0, MaxChoices);
            }

            for (int i = 0; i < count; i++)
            {
                var word = new FixedString128Bytes();
                if (serializer.IsWriter)
                    word.CopyFromTruncated(Words[i]);
                serializer.SerializeValue(ref word);
                if (serializer.IsReader)
                    Words.Add(word.ToString());
            }
        }
    }

    /// <summary>
    /// Delivers secret information to exactly the players allowed to see it: word choices to the drawer,
    /// the chosen word to the drawer and to each player the moment they guess it. Everything is tagged with
    /// the turn serial, so stale values from a previous turn are never shown.
    /// </summary>
    public sealed class WordDelivery : NetworkBehaviour
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private MatchNetworkState state;

        private readonly List<string> choices = new();
        private int choicesSerial = -1;
        private string secretWord = string.Empty;
        private int secretSerial = -1;

        /// <summary>Raised when choices or the secret word arrive.</summary>
        public event Action Changed;

        /// <summary>This client's word choices for the current turn (empty unless you are choosing).</summary>
        public IReadOnlyList<string> Choices => choicesSerial == state.TurnSerial ? choices : (IReadOnlyList<string>)Array.Empty<string>();

        /// <summary>The word, if this client is allowed to know it this turn; otherwise empty.</summary>
        public string SecretWord => secretSerial == state.TurnSerial ? secretWord : string.Empty;

        public override void OnNetworkSpawn()
        {
            choices.Clear();
            choicesSerial = -1;
            secretWord = string.Empty;
            secretSerial = -1;
        }

        public void RequestChooseWord(int index)
        {
            if (IsSpawned)
                ChooseWordRpc(index);
        }

        [Rpc(SendTo.Server)]
        private void ChooseWordRpc(int index, RpcParams rpcParams = default)
        {
            controller.ServerChooseWord(rpcParams.Receive.SenderClientId, index);
        }

        internal void ServerSendChoices(ulong clientId, IReadOnlyList<string> words, int turnSerial)
        {
            var payload = new NetWordChoices { TurnSerial = turnSerial, Words = new List<string>(words) };
            ChoicesRpc(payload, RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        internal void ServerSendSecret(ulong clientId, string word, int turnSerial)
        {
            var payload = new FixedString128Bytes();
            payload.CopyFromTruncated(word);
            SecretWordRpc(payload, turnSerial, RpcTarget.Single(clientId, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void ChoicesRpc(NetWordChoices payload, RpcParams rpcParams)
        {
            choices.Clear();
            if (payload.Words != null)
                choices.AddRange(payload.Words);
            choicesSerial = payload.TurnSerial;
            Changed?.Invoke();
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void SecretWordRpc(FixedString128Bytes word, int turnSerial, RpcParams rpcParams)
        {
            secretWord = word.ToString();
            secretSerial = turnSerial;
            Changed?.Invoke();
        }
    }
}
