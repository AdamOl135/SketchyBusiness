using System;
using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>A joinable session found by a browser.</summary>
    public readonly struct SessionListing
    {
        public readonly string Title;
        /// <summary>Pass to <see cref="INetworkSession.Join"/>.</summary>
        public readonly string JoinAddress;
        public readonly int Players;
        public readonly int MaxPlayers;
        public readonly bool InProgress;

        public SessionListing(string title, string joinAddress, int players, int maxPlayers, bool inProgress)
        {
            Title = title;
            JoinAddress = joinAddress;
            Players = players;
            MaxPlayers = maxPlayers;
            InProgress = inProgress;
        }
    }

    /// <summary>
    /// Finds sessions to join. Uses LAN discovery (<see cref="LanBrowser"/>) by default; custom
    /// session browsers can implement this without changing the menu.
    /// </summary>
    public interface ISessionBrowser
    {
        bool IsBrowsing { get; }
        IReadOnlyList<SessionListing> Listings { get; }
        event Action ListingsChanged;
        void StartBrowsing();
        void StopBrowsing();
    }

    public abstract class SessionBrowserBehaviour : MonoBehaviour, ISessionBrowser
    {
        public abstract bool IsBrowsing { get; }
        public abstract IReadOnlyList<SessionListing> Listings { get; }
        public abstract event Action ListingsChanged;
        public abstract void StartBrowsing();
        public abstract void StopBrowsing();
    }
}
