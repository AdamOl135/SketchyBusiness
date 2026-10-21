using System;
using System.IO;
using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// Loads and saves <see cref="PlayerSettings"/> as player-settings.json in the persistent data folder
    /// (Steam Cloud can sync this file later; nothing here talks to a server). Read <see cref="Current"/> anywhere.
    /// </summary>
    public static class PlayerSettingsStore
    {
        private const string FileName = "player-settings.json";

        private static PlayerSettings current;

        /// <summary>Raised after <see cref="Apply"/> saves new settings.</summary>
        public static event Action Changed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>The active settings (loaded on first use). Treat as read-only; change them through <see cref="Apply"/>.</summary>
        public static PlayerSettings Current => current ??= Load();

        public static void Apply(PlayerSettings settings)
        {
            current = settings.Clone();
            Save(current);
            Changed?.Invoke();
        }

        private static PlayerSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return JsonUtility.FromJson<PlayerSettings>(File.ReadAllText(FilePath)) ?? new PlayerSettings();
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException || exception is ArgumentException)
            {
                Debug.LogWarning($"[PlayerSettings] Could not read {FilePath}: {exception.Message}");
            }
            return new PlayerSettings();
        }

        private static void Save(PlayerSettings settings)
        {
            try
            {
                File.WriteAllText(FilePath, JsonUtility.ToJson(settings, true));
            }
            catch (Exception exception) when (exception is IOException || exception is UnauthorizedAccessException)
            {
                Debug.LogWarning($"[PlayerSettings] Could not write {FilePath}: {exception.Message}");
            }
        }
    }
}
