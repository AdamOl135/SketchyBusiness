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

        /// <summary>Raised after <see cref="Apply"/> changes the settings.</summary>
        public static event Action Changed;

        public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

        /// <summary>The active settings (loaded on first use). Treat as read-only; change them through <see cref="Apply"/>.</summary>
        public static PlayerSettings Current => current ??= Load();

        /// <summary>
        /// Makes <paramref name="settings"/> current and tells everyone. Sliders preview changes with
        /// <paramref name="persist"/> false and the Settings panel saves once on close (<see cref="SaveCurrent"/>).
        /// </summary>
        public static void Apply(PlayerSettings settings, bool persist = true)
        {
            current = settings.Clone();
            current.Clamp();
            if (persist)
                Save(current);
            Changed?.Invoke();
        }

        public static void SaveCurrent() => Save(Current);

        /// <summary>Reads a settings file's text; fields it lacks keep their defaults, values are clamped.</summary>
        public static PlayerSettings FromJson(string json)
        {
            PlayerSettings settings = new();
            if (!string.IsNullOrWhiteSpace(json))
                JsonUtility.FromJsonOverwrite(json, settings);
            // The old Graphics quality stepper offered the project's two quality levels; Mobile (0) was the light one. It is gone: that choice
            // becomes the Low preset, and the PC level (-1 or 1) stays what it was.
            if (settings.QualityLevel == 0)
            {
                GraphicsPresets.Apply(settings, GraphicsPreset.Low);
                settings.QualityLevel = -1;
            }

            settings.Clamp();
            return settings;
        }

        private static PlayerSettings Load()
        {
            try
            {
                if (File.Exists(FilePath))
                    return FromJson(File.ReadAllText(FilePath));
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
