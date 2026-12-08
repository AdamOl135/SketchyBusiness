using System;
using System.Collections.Generic;
using System.Net;
using System.Net.Sockets;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Listens for <see cref="LanBeacon"/> announcements and keeps a list of LAN games. Polls the socket
    /// on the main thread (no background threads), and drops games that stop announcing.
    /// </summary>
    public sealed class LanBrowser : SessionBrowserBehaviour
    {
        [SerializeField] private SessionConfig config;
        [Tooltip("Packets read per frame at most (flood guard).")]
        [SerializeField] private int maxPacketsPerFrame = 32;

        // Keyed by the beacon's session id: a host on several adapters arrives from several addresses.
        private readonly Dictionary<ulong, (SessionListing listing, float lastSeen)> found = new();
        private readonly List<SessionListing> listings = new();
        private UdpClient listener;

        public override event Action ListingsChanged;

        public override bool IsBrowsing => listener != null;
        public override IReadOnlyList<SessionListing> Listings => listings;

        public override void StartBrowsing()
        {
            if (listener != null)
                return;

            try
            {
                listener = new UdpClient();
                // Several game instances on one PC (testing) can all listen.
                listener.Client.SetSocketOption(SocketOptionLevel.Socket, SocketOptionName.ReuseAddress, true);
                listener.Client.Bind(new IPEndPoint(IPAddress.Any, config.DiscoveryPort));
            }
            catch (SocketException exception)
            {
                Debug.LogWarning($"[LanBrowser] LAN discovery unavailable: {exception.Message}");
                listener?.Close();
                listener = null;
            }
        }

        public override void StopBrowsing() => StopBrowsing(notify: true);

        private void OnDisable() => StopBrowsing(notify: false);

        private void StopBrowsing(bool notify)
        {
            bool hadState = listener != null || found.Count > 0 || listings.Count > 0;
            listener?.Close();
            listener = null;
            found.Clear();
            if (!hadState)
                return;

            listings.Clear();
            if (notify)
                ListingsChanged?.Invoke();
        }

        private void Update()
        {
            if (listener == null)
                return;

            bool changed = ReadPackets();
            changed |= ExpireStale();
            if (changed)
                Rebuild();
        }

        private bool ReadPackets()
        {
            bool changed = false;
            float switchThreshold = Mathf.Max(0.5f, config.BeaconIntervalSeconds * 1.5f);
            for (int i = 0; i < maxPacketsPerFrame && listener != null; i++)
            {
                byte[] bytes;
                var remote = new IPEndPoint(IPAddress.Any, 0);
                try
                {
                    if (listener.Available <= 0)
                        break;
                    bytes = listener.Receive(ref remote);
                }
                catch (SocketException)
                {
                    // Transient receive errors (e.g. ICMP port unreachable on Windows) skip this packet only.
                    continue;
                }

                if (!LanBeaconMessage.TryParse(bytes, out LanBeaconMessage message) || message.ProtocolVersion != config.ProtocolVersion)
                    continue;

                float now = Time.unscaledTime;
                string remoteAddress = $"{remote.Address}:{message.GamePort}";
                bool known = found.TryGetValue(message.SessionId, out var previous);
                string address = remoteAddress;
                if (known && previous.listing.JoinAddress != remoteAddress && now - previous.lastSeen <= switchThreshold)
                    address = previous.listing.JoinAddress;

                var listing = new SessionListing(message.Title, address, message.Players, message.MaxPlayers, message.InProgress);
                found[message.SessionId] = (listing, now);
                changed |= !known || !SameListing(previous.listing, listing);
            }
            return changed;
        }

        private bool ExpireStale()
        {
            List<ulong> stale = null;
            foreach (KeyValuePair<ulong, (SessionListing listing, float lastSeen)> entry in found)
            {
                if (Time.unscaledTime - entry.Value.lastSeen > config.ListingTimeoutSeconds)
                    (stale ??= new List<ulong>()).Add(entry.Key);
            }

            if (stale == null)
                return false;
            foreach (ulong key in stale)
                found.Remove(key);
            return true;
        }

        private void Rebuild()
        {
            listings.Clear();
            foreach ((SessionListing listing, float _) in found.Values)
                listings.Add(listing);
            listings.Sort((a, b) => string.CompareOrdinal(a.Title, b.Title));
            ListingsChanged?.Invoke();
        }

        private static bool SameListing(SessionListing a, SessionListing b) =>
            a.Title == b.Title && a.JoinAddress == b.JoinAddress && a.Players == b.Players && a.MaxPlayers == b.MaxPlayers && a.InProgress == b.InProgress;
    }
}
