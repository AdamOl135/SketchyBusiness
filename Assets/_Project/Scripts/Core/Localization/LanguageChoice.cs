using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// The languages of the interface (the "UI" string table has one column per entry here) and which one a player gets: the one saved in
    /// their settings, or, when they never picked one, the language of their PC (German when the PC is German, English otherwise).
    /// Pure rules, so they are unit-testable; <see cref="PlayerSettingsApplier"/> puts the result into effect.
    /// </summary>
    public static class LanguageChoice
    {
        /// <summary>Locale codes of the shipped interface languages; the first is the fallback.</summary>
        public static readonly string[] Codes = { "en", "de" };

        /// <summary>Each language's own name, shown in the language list (never translated: you must be able to find yours).</summary>
        public static readonly string[] NativeNames = { "English", "Deutsch" };

        public static bool IsSupported(string code) => IndexOf(code) >= 0;

        /// <summary>Position of the code in <see cref="Codes"/>, or -1.</summary>
        public static int IndexOf(string code) => string.IsNullOrEmpty(code) ? -1 : System.Array.IndexOf(Codes, code);

        /// <summary>The language to use: the saved one if it is shipped, else the one matching the PC's language, else English.</summary>
        public static string Resolve(string saved, SystemLanguage system)
        {
            if (IsSupported(saved))
                return saved;
            return system == SystemLanguage.German ? "de" : Codes[0];
        }
    }
}
