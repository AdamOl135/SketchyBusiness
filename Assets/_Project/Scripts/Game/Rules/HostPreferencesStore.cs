using System;
using System.IO;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>
    /// Remembers the host's last lobby settings and custom words in a local JSON file.
    /// Steam Cloud can sync this file later; nothing here talks to a server.
    /// </summary>
    public static class HostPreferencesStore
    {
        private const string FileName = "host-preferences.json";

        [Serializable]
        private sealed class HostPreferences
        {
            public MatchSettings Settings;
            public string CustomWords;
        }

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        public static bool TryLoad(out MatchSettings settings, out string customWords)
        {
            settings = default;
            customWords = string.Empty;
            try
            {
                if (!File.Exists(FilePath))
                    return false;

                var preferences = JsonUtility.FromJson<HostPreferences>(File.ReadAllText(FilePath));
                if (preferences == null)
                    return false;

                settings = preferences.Settings;
                customWords = preferences.CustomWords ?? string.Empty;
                return true;
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                Debug.LogWarning($"[HostPreferences] Could not read {FilePath}: {exception.Message}");
                return false;
            }
        }

        public static void Save(MatchSettings settings, string customWords)
        {
            try
            {
                var preferences = new HostPreferences { Settings = settings, CustomWords = customWords ?? string.Empty };
                File.WriteAllText(FilePath, JsonUtility.ToJson(preferences, true));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[HostPreferences] Could not write {FilePath}: {exception.Message}");
            }
        }
    }
}
