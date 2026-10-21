using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Starts a session from launch arguments, for quick multi-client testing:
    ///   ScrubbleWithFriends.exe -name Alice -host
    ///   ScrubbleWithFriends.exe -name Bob -join K7Q2M-9XA3B      (join code or ip:port)
    /// Phase 6 routes Steam's "+connect_lobby &lt;id&gt;" launch argument through the same entry point.
    /// </summary>
    public sealed class CommandLineSessionLauncher : MonoBehaviour
    {
        [SerializeField] private NetworkSessionBehaviour session;
        [SerializeField] private LocalIdentityProviderBehaviour identity;

        [Tooltip("Editor command lines carry Hub arguments; only honour flags in builds unless enabled.")]
        [SerializeField] private bool runInEditor;

        [Header("Flags")]
        [SerializeField] private string hostFlag = "-host";
        [SerializeField] private string joinFlag = "-join";
        [SerializeField] private string nameFlag = "-name";

        private bool handled;

        /// <summary>Called by the menu once it is up, so the scene flow is ready before connecting.</summary>
        public void Run()
        {
            if (handled || (Application.isEditor && !runInEditor))
                return;
            handled = true;

            if (CommandLineArgs.TryGetValue(nameFlag, out string displayName) && identity.AllowsCustomName)
                identity.SetDisplayName(displayName);

            if (CommandLineArgs.Has(hostFlag))
                session.Host();
            else if (CommandLineArgs.TryGetValue(joinFlag, out string address))
                session.Join(address);
        }
    }
}
