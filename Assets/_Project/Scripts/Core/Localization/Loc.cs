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

        public static string Get(string key)
        {
            Subscribe();
            if (cache.TryGetValue(key, out string text))
                return text;

            text = Lookup(key);
            if (text != key)
                cache[key] = text; // Misses are retried (e.g. before the tables finished loading).
            return text;
        }

        /// <summary>The entry used as a <see cref="string.Format(string, object[])"/> template.</summary>
        public static string Format(string key, params object[] args) => string.Format(Get(key), args);

        private static string Lookup(string key)
        {
            try
            {
                // Outside Play Mode nothing picks a locale (the scene builder and tests read text too).
                if (!Application.isPlaying && LocalizationSettings.SelectedLocale == null)
                    LocalizationSettings.SelectedLocale = LocalizationSettings.ProjectLocale;
                string text = LocalizationSettings.StringDatabase.GetLocalizedString(Table, key);
                return string.IsNullOrEmpty(text) ? key : text;
            }
            catch (Exception exception) when (exception is not OutOfMemoryException)
            {
                Debug.LogWarning($"[Loc] Could not look up '{key}': {exception.Message}");
                return key;
            }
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
