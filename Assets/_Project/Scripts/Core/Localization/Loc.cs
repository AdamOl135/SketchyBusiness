using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Localization.Settings;

namespace Scrubble.Core
{
    /// <summary>
    /// Player-facing text from the "UI" string table (Unity Localization). Keys are stable names such as "Start";
    /// the English text lives in the table, so adding a language is data only. Lookups are cached per locale.
    /// A missing entry shows its key, which makes gaps easy to spot (and a test checks every key exists).
    /// </summary>
    public static class Loc
    {
        public const string Table = "UI";

        private static readonly Dictionary<string, string> cache = new();
        private static bool subscribed;

        /// <summary>Raised when the language changes, so on-screen labels can refresh.</summary>
        public static event Action LanguageChanged;

        public static string Get(string key) => TryGet(key, out string text) ? text : key;

        /// <summary>The entry for the key, or <paramref name="fallback"/> when the table has none (names that may not be translated yet).</summary>
        public static string GetOr(string key, string fallback) => TryGet(key, out string text) ? text : fallback;

        /// <summary>The entry for the key in the current language; false when the table has none.</summary>
        public static bool TryGet(string key, out string text)
        {
            Subscribe();
            EnsureEnglishOutsidePlayMode();
            if (cache.TryGetValue(key, out text))
                return true;

            text = Lookup(key);
            if (text == null)
                return false;
            cache[key] = text; // Misses are not cached: they are retried (e.g. before the tables finished loading).
            return true;
        }

        /// <summary>The entry used as a <see cref="string.Format(string, object[])"/> template.</summary>
        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        /// <summary>
        /// Outside Play Mode nothing picks a locale: the scene builder and the tests always read the English text (a language left
        /// selected by an earlier play session must not leak into generated scenes). Changing the locale clears the cache.
        /// </summary>
        private static void EnsureEnglishOutsidePlayMode()
        {
            if (Application.isPlaying || !LocalizationSettings.HasSettings)
                return;
            try
            {
                if (LocalizationSettings.SelectedLocale != LocalizationSettings.ProjectLocale)
                    LocalizationSettings.SelectedLocale = LocalizationSettings.ProjectLocale;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                Debug.LogWarning($"[Loc] Could not select the project locale: {exception.Message}");
            }
        }

        /// <summary>The text, or null when the table has no entry for the key.</summary>
        private static string Lookup(string key)
        {
            try
            {
                LocalizedStringDatabase database = LocalizationSettings.StringDatabase;
                string text = database.GetLocalizedString(Table, key);
                return string.IsNullOrEmpty(text) || IsMissingMessage(database, text) ? null : text;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                Debug.LogWarning($"[Loc] Could not look up '{key}': {exception.Message}");
                return null;
            }
        }

        /// <summary>The database answers a missing entry with its "No translation found for ..." message; that counts as missing.</summary>
        private static bool IsMissingMessage(LocalizedStringDatabase database, string text)
        {
            string format = database.NoTranslationFoundMessage;
            int placeholder = string.IsNullOrEmpty(format) ? -1 : format.IndexOf('{');
            return placeholder > 0 && text.StartsWith(format.Substring(0, placeholder), StringComparison.Ordinal);
        }

        private static void Subscribe()
        {
            if (subscribed || !LocalizationSettings.HasSettings)
                return;
            subscribed = true;
            LocalizationSettings.SelectedLocaleChanged += _ =>
            {
                cache.Clear();
                LanguageChanged?.Invoke();
            };
        }
    }
}
