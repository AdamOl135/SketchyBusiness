using System;
using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// Starts a session from launch arguments, for quick multi-client testing:
    ///   Scrubble.exe -name Alice -host
    ///   Scrubble.exe -name Bob -join 192.168.1.20:7777
    /// Phase 2 routes Steam's "+connect_lobby &lt;id&gt;" launch argument through the same entry point.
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

        private void Start()
        {
            if (Application.isEditor && !runInEditor)
                return;

            string[] args = Environment.GetCommandLineArgs();

            if (TryGetValue(args, nameFlag, out string displayName) && identity.AllowsCustomName)
                identity.SetDisplayName(displayName);

            if (HasFlag(args, hostFlag))
                session.Host();
            else if (TryGetValue(args, joinFlag, out string address))
                session.Join(address);
        }

        private static bool HasFlag(string[] args, string flag) =>
            Array.FindIndex(args, arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase)) >= 0;

        private static bool TryGetValue(string[] args, string flag, out string value)
        {
            int index = Array.FindIndex(args, arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase));
            value = index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
            return !string.IsNullOrWhiteSpace(value);
        }
    }
}
