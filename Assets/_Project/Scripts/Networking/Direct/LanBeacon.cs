using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// While hosting, broadcasts a <see cref="LanBeaconMessage"/> on every LAN adapter once per interval
    /// so players on the same network see the game in their menu. Purely local network traffic.
    /// </summary>
    public sealed class LanBeacon : MonoBehaviour
    {
        [SerializeField] private NetworkSessionBehaviour session;
        [SerializeField] private SessionConfig config;

        private readonly List<IPEndPoint> targets = new();
        private UdpClient sender;
        private float nextSendTime;
        private ulong sessionId;

        private void Update()
        {
            bool shouldBroadcast = session.IsHost && session.State == SessionState.Connected;
            if (!shouldBroadcast)
            {
                Close();
                return;
            }

            if (Time.unscaledTime < nextSendTime)
                return;

            nextSendTime = Time.unscaledTime + config.BeaconIntervalSeconds;
            Broadcast();
        }

        private void OnDisable() => Close();

        private void Broadcast()
        {
            if (sender == null && !TryOpen())
                return;

            SessionAdvertisement advertisement = session.Advertisement;
            byte[] packet = new LanBeaconMessage(config.ProtocolVersion, sessionId, config.DefaultPort, session.Players.Count,
                session.PlayerLimit, advertisement.InProgress, advertisement.Title).ToBytes();

            foreach (IPEndPoint target in targets)
            {
                try
                {
                    sender.Send(packet, packet.Length, target);
                }
                catch (SocketException)
                {
                    // An adapter went away or blocks broadcast; the other adapters still work.
                }
            }
        }

        private bool TryOpen()
        {
            try
            {
                sessionId = NewSessionId();
                sender = new UdpClient { EnableBroadcast = true };
                targets.Clear();
                foreach (LocalNetworkInfo.LanAddress lan in LocalNetworkInfo.GetLanAddresses())
                    targets.Add(new IPEndPoint(lan.Broadcast, config.DiscoveryPort));
                // Limited broadcast also reaches listeners on this PC (useful when testing several instances).
                targets.Add(new IPEndPoint(IPAddress.Broadcast, config.DiscoveryPort));
                return true;
            }
            catch (SocketException exception)
            {
                Debug.LogWarning($"[LanBeacon] LAN announcements unavailable: {exception.Message}");
                sender = null;
                nextSendTime = float.MaxValue;
                return false;
            }
        }

        /// <summary>New random id for each hosting session.</summary>
        private static ulong NewSessionId() => Scrubble.Core.PlayerId.CreateRandom().Value;

        private void Close()
        {
            sender?.Close();
            sender = null;
            if (nextSendTime == float.MaxValue)
                nextSendTime = 0f;
        }
    }
}
