using System;

namespace Scrubble.Core
{
    /// <summary>Reads launch flags such as "-host" or "-join &lt;code&gt;" (case-insensitive).</summary>
    public static class CommandLineArgs
    {
        public static bool Has(string flag) => IndexOf(Environment.GetCommandLineArgs(), flag) >= 0;

        public static bool TryGetValue(string flag, out string value)
        {
            string[] args = Environment.GetCommandLineArgs();
            int index = IndexOf(args, flag);
            value = index >= 0 && index + 1 < args.Length ? args[index + 1] : null;
            return !string.IsNullOrWhiteSpace(value);
        }

        private static int IndexOf(string[] args, string flag) =>
            Array.FindIndex(args, arg => string.Equals(arg, flag, StringComparison.OrdinalIgnoreCase));
    }
}
