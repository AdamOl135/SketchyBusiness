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

        public override void StopBrowsing()
        {
            listener?.Close();
            listener = null;
            found.Clear();
            Rebuild();
        }

        private void OnDisable() => StopBrowsing();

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
            try
            {
                for (int i = 0; i < maxPacketsPerFrame && listener.Available > 0; i++)
                {
                    var remote = new IPEndPoint(IPAddress.Any, 0);
                    byte[] bytes = listener.Receive(ref remote);
                    if (!LanBeaconMessage.TryParse(bytes, out LanBeaconMessage message) || message.ProtocolVersion != config.ProtocolVersion)
                        continue;

                    // Keep the first address we heard the session on; later packets only refresh it.
                    bool known = found.TryGetValue(message.SessionId, out var previous);
                    string address = known ? previous.listing.JoinAddress : $"{remote.Address}:{message.GamePort}";
                    var listing = new SessionListing(message.Title, address, message.Players, message.MaxPlayers, message.InProgress);
                    found[message.SessionId] = (listing, Time.unscaledTime);
                    changed |= !known || !SameListing(previous.listing, listing);
                }
            }
            catch (SocketException)
            {
                // Transient receive errors (e.g. ICMP port unreachable on Windows) are harmless here.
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
            a.Title == b.Title && a.Players == b.Players && a.MaxPlayers == b.MaxPlayers && a.InProgress == b.InProgress;
    }
}
