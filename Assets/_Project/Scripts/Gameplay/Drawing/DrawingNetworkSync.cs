using System;
using System.Collections.Generic;
using Scrubble.Drawing;
using Unity.Netcode;
using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// Synchronizes the canvas. Flow:
    ///   drawer --SubmitBatch--> host (validates, appends to history, paints) --BroadcastBatch--> other clients.
    /// Late joiners request the history once their copy of this object spawns; the host streams it in chunks
    /// and only then adds them to the broadcast group, so they never miss or double-apply a batch.
    /// </summary>
    public sealed class DrawingNetworkSync : NetworkBehaviour
    {
        [SerializeField] private DrawerRole drawerRole;
        [SerializeField] private CanvasPainter painter;
        [SerializeField] private DrawingInputController input;
        [SerializeField] private DrawingConfig config;
        [SerializeField] private ColorPalette palette;

        // Host only.
        private readonly HashSet<ulong> syncedClients = new();
        private readonly List<ulong> broadcastTargets = new();
        private StrokeHistory history;
        private bool historyFullWarned;

        public int BatchesSent { get; private set; }
        public int BatchesReceived { get; private set; }

        /// <summary>Client only: true until the host's history has been replayed.</summary>
        public bool IsCatchingUp { get; private set; }

        /// <summary>Host only: commands currently in the history, or -1 on clients.</summary>
        public int HostHistoryCommandCount => history?.CommandCount ?? -1;

        /// <summary>Raised on a client once the late-join history has been applied.</summary>
        public event Action HistorySynced;

        public override void OnNetworkSpawn()
        {
            BatchesSent = 0;
            BatchesReceived = 0;
            painter.ClearCanvas();

            input.BatchReady += SendLocalBatch;
            input.ClearRequested += SendLocalClear;
            input.FillReady += SendLocalFill;
            drawerRole.DrawerChanged += HandleDrawerChanged;

            if (IsServer)
            {
                history = new StrokeHistory(config.MaxHistoryPoints);
                historyFullWarned = false;
                syncedClients.Clear();
                NetworkManager.OnConnectionEvent += HandleConnectionEvent;
            }
            else
            {
                IsCatchingUp = true;
                RequestHistoryRpc();
            }

            RefreshInputEnabled();
        }

        public override void OnNetworkDespawn()
        {
            input.BatchReady -= SendLocalBatch;
            input.ClearRequested -= SendLocalClear;
            input.FillReady -= SendLocalFill;
            drawerRole.DrawerChanged -= HandleDrawerChanged;
            input.InputEnabled = false;
            IsCatchingUp = false;

            if (IsServer && NetworkManager != null)
                NetworkManager.OnConnectionEvent -= HandleConnectionEvent;
            history = null;
            syncedClients.Clear();
        }

        // ---------- Drawer side ----------

        private void SendLocalBatch(StrokeBatch batch)
        {
            if (!IsSpawned)
                return;

            BatchesSent++;
            SubmitBatchRpc(new NetStrokeBatch(batch));
        }

        private void SendLocalClear()
        {
            painter.ClearCanvas();
            if (IsSpawned)
                RequestClearRpc();
        }

        private void SendLocalFill(CanvasPoint point, byte colorIndex)
        {
            if (IsSpawned)
                SubmitFillRpc(point.X, point.Y, colorIndex);
        }

        // ---------- Host side ----------

        [Rpc(SendTo.Server)]
        private void SubmitFillRpc(ushort x, ushort y, byte colorIndex, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (!drawerRole.IsDrawer(sender) || !palette.IsValidIndex(colorIndex))
            {
                Debug.LogWarning($"[DrawingSync] Rejected fill from client {sender}.");
                return;
            }

            var point = new CanvasPoint(x, y);
            if (!history.TryApply(DrawCommand.Fill(point, colorIndex)))
                return;

            if (sender != NetworkManager.LocalClientId)
                painter.ApplyFill(point, colorIndex);

            if (CollectBroadcastTargets(sender))
                BroadcastFillRpc(x, y, colorIndex, RpcTarget.Group(broadcastTargets, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        private void SubmitBatchRpc(NetStrokeBatch batch, RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            StrokeBatch value = batch.Value;

            if (!drawerRole.IsDrawer(sender) || !IsValid(value))
            {
                Debug.LogWarning($"[DrawingSync] Rejected stroke batch from client {sender}.");
                return;
            }

            if (!history.TryApply(DrawCommand.Stroke(value)))
            {
                if (!historyFullWarned)
                    Debug.LogWarning("[DrawingSync] Canvas history is full; further strokes are ignored until the canvas is cleared.");
                historyFullWarned = true;
                return;
            }

            if (sender != NetworkManager.LocalClientId)
            {
                painter.ApplyBatch(value);
                BatchesReceived++;
            }

            if (CollectBroadcastTargets(sender))
                BroadcastBatchRpc(batch, RpcTarget.Group(broadcastTargets, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        private void RequestClearRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (!drawerRole.IsDrawer(sender))
                return;

            history.TryApply(DrawCommand.Clear());
            historyFullWarned = false;

            if (sender != NetworkManager.LocalClientId)
                painter.ClearCanvas();

            if (CollectBroadcastTargets(sender))
                BroadcastClearRpc(RpcTarget.Group(broadcastTargets, RpcTargetUse.Temp));
        }

        [Rpc(SendTo.Server)]
        private void RequestHistoryRpc(RpcParams rpcParams = default)
        {
            ulong sender = rpcParams.Receive.SenderClientId;
            if (sender == NetworkManager.ServerClientId || history == null)
                return;

            // Everything sent to this client from now on is ordered after the history (reliable, sequenced).
            syncedClients.Add(sender);

            BeginHistoryRpc(RpcTarget.Single(sender, RpcTargetUse.Temp));

            IReadOnlyList<DrawCommand> commands = history.Commands;
            int start = 0;
            while (start < commands.Count)
            {
                int end = start;
                int bytes = 0;
                while (end < commands.Count)
                {
                    int size = commands[end].ApproximateWireSize;
                    if (end > start && bytes + size > config.HistoryChunkBytes)
                        break;
                    bytes += size;
                    end++;
                }

                HistoryChunkRpc(new NetHistoryChunk(commands, start, end - start), RpcTarget.Single(sender, RpcTargetUse.Temp));
                start = end;
            }

            EndHistoryRpc(commands.Count, RpcTarget.Single(sender, RpcTargetUse.Temp));
        }

        /// <summary>Host only: wipes the canvas for everyone (used at the start of every turn).</summary>
        public void ServerClearCanvas()
        {
            if (!IsServer || history == null)
                return;

            history.TryApply(DrawCommand.Clear());
            historyFullWarned = false;
            painter.ClearCanvas();

            if (CollectBroadcastTargets(NetworkManager.ServerClientId))
                BroadcastClearRpc(RpcTarget.Group(broadcastTargets, RpcTargetUse.Temp));
        }

        private void HandleConnectionEvent(NetworkManager manager, ConnectionEventData data)
        {
            if (data.EventType == ConnectionEvent.ClientDisconnected)
                syncedClients.Remove(data.ClientId);
        }

        private bool CollectBroadcastTargets(ulong excludedClientId)
        {
            broadcastTargets.Clear();
            foreach (ulong clientId in syncedClients)
            {
                if (clientId != excludedClientId)
                    broadcastTargets.Add(clientId);
            }
            return broadcastTargets.Count > 0;
        }

        private bool IsValid(StrokeBatch batch)
        {
            if (batch == null)
                return false;
            if (batch.Points.Length > config.MaxPointsPerBatch)
                return false;
            if (batch.Points.Length == 0 && !batch.IsStrokeEnd)
                return false;
            if (batch.Style.Tool != DrawTool.Pen && batch.Style.Tool != DrawTool.Eraser)
                return false;
            return palette.IsValidIndex(batch.Style.ColorIndex) && batch.Style.SizeIndex < config.BrushSizeCount;
        }

        // ---------- Client side ----------

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void BroadcastBatchRpc(NetStrokeBatch batch, RpcParams rpcParams)
        {
            if (batch.Value == null)
                return;

            painter.ApplyBatch(batch.Value);
            BatchesReceived++;
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void BroadcastFillRpc(ushort x, ushort y, byte colorIndex, RpcParams rpcParams)
        {
            painter.ApplyFill(new CanvasPoint(x, y), colorIndex);
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void BroadcastClearRpc(RpcParams rpcParams)
        {
            painter.ClearCanvas();
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void BeginHistoryRpc(RpcParams rpcParams)
        {
            IsCatchingUp = true;
            painter.ClearCanvas();
            RefreshInputEnabled();
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void HistoryChunkRpc(NetHistoryChunk chunk, RpcParams rpcParams)
        {
            if (chunk.Received == null)
                return;

            foreach (DrawCommand command in chunk.Received)
            {
                if (command.Type == DrawCommandType.Clear)
                    painter.ClearCanvas();
                else if (command.Type == DrawCommandType.Fill)
                    painter.ApplyFill(command.FillPoint, command.FillColorIndex);
                else
                    painter.ApplyBatch(command.Batch);
            }
        }

        [Rpc(SendTo.SpecifiedInParams, InvokePermission = RpcInvokePermission.Server)]
        private void EndHistoryRpc(int commandCount, RpcParams rpcParams)
        {
            IsCatchingUp = false;
            RefreshInputEnabled();
            Debug.Log($"[DrawingSync] Canvas history synced ({commandCount} commands).");
            HistorySynced?.Invoke();
        }

        // ---------- Shared ----------

        private void HandleDrawerChanged(ulong drawerClientId) => RefreshInputEnabled();

        private void RefreshInputEnabled()
        {
            input.InputEnabled = IsSpawned && !IsCatchingUp && drawerRole.IsLocalDrawer;
        }
    }
}
