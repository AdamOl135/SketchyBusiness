using System.Collections.Generic;
using System.Globalization;
using System.IO;
using Scrubble.Core;
using UnityEditor;
using UnityEditor.AddressableAssets;
using UnityEditor.AddressableAssets.Settings;
using UnityEditor.Localization;
using UnityEngine;
using UnityEngine.Localization;
using UnityEngine.Localization.Settings;
using UnityEngine.Localization.Tables;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Creates the Unity Localization setup if it is missing: settings, a locale for every language in <see cref="LanguageChoice"/>, and the
    /// "UI" string table collection with one table per language (all player-facing text, looked up through <see cref="Loc"/>). Also makes player builds build the
    /// Addressables content the tables live in. Safe to run repeatedly; it never overwrites existing entries.
    /// </summary>
    public static class ScrubbleLocalizationSetup
    {
        private const string Folder = "Assets/_Project/Localization";
        private const string SettingsPath = Folder + "/LocalizationSettings.asset";
        private const string EnglishCode = "en";

        [MenuItem("Tools/Scrubble/Set Up Localization")]
        public static void Ensure()
        {
            if (!AssetDatabase.IsValidFolder(Folder))
                AssetDatabase.CreateFolder("Assets/_Project", "Localization");

            LocalizationSettings settings = LocalizationEditorSettings.ActiveLocalizationSettings;
            if (settings == null)
            {
                settings = AssetDatabase.LoadAssetAtPath<LocalizationSettings>(SettingsPath);
                if (settings == null)
                {
                    settings = ScriptableObject.CreateInstance<LocalizationSettings>();
                    AssetDatabase.CreateAsset(settings, SettingsPath);
                }
                LocalizationEditorSettings.ActiveLocalizationSettings = settings;
            }

            Locale english = LocalizationEditorSettings.GetLocale(EnglishCode);
            if (english == null)
            {
                english = Locale.CreateLocale(new LocaleIdentifier(EnglishCode));
                AssetDatabase.CreateAsset(english, $"{Folder}/English ({EnglishCode}).asset");
                LocalizationEditorSettings.AddLocale(english, false);
            }

            // Start in English unless the command line or the system language picks another available locale.
            var selectors = settings.GetStartupLocaleSelectors();
            if (!selectors.Exists(selector => selector is SpecificLocaleSelector))
                selectors.Add(new SpecificLocaleSelector { LocaleId = english.Identifier });
            LocalizationSettings.ProjectLocale = english;
            EditorUtility.SetDirty(settings);

            // The other interface languages: a locale each (German...).
            foreach (string code in LanguageChoice.Codes)
            {
                if (code == EnglishCode || LocalizationEditorSettings.GetLocale(code) != null)
                    continue;
                Locale locale = Locale.CreateLocale(new LocaleIdentifier(code));
                AssetDatabase.CreateAsset(locale, $"{Folder}/{new CultureInfo(code).EnglishName} ({code}).asset");
                LocalizationEditorSettings.AddLocale(locale, false);
            }

            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(Loc.Table)
                ?? LocalizationEditorSettings.CreateStringTableCollection(Loc.Table, Folder);
            foreach (string code in LanguageChoice.Codes)
            {
                var identifier = new LocaleIdentifier(code);
                if (collection.GetTable(identifier) == null)
                    collection.AddNewTable(identifier);
            }

            AddressableAssetSettings addressables = AddressableAssetSettingsDefaultObject.Settings;
            if (addressables != null && addressables.BuildAddressablesWithPlayerBuild != AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer)
            {
                addressables.BuildAddressablesWithPlayerBuild = AddressableAssetSettings.PlayerBuildOption.BuildWithPlayer;
                EditorUtility.SetDirty(addressables);
            }

            AssetDatabase.SaveAssets();
        }

        /// <summary>
        /// Adds English entries for keys the table doesn't have yet. With <paramref name="overwrite"/>, entries that exist
        /// are reworded instead of skipped. Returns how many were added or changed.
        /// </summary>
        public static int AddMissingEnglish(IReadOnlyDictionary<string, string> entries, bool overwrite = false) =>
            AddMissingTranslations(EnglishCode, entries, overwrite);

        /// <summary>The same for the table of another language (<paramref name="code"/> is one of <see cref="LanguageChoice.Codes"/>).</summary>
        public static int AddMissingTranslations(string code, IReadOnlyDictionary<string, string> entries, bool overwrite = false)
        {
            Ensure();
            StringTable table = TableFor(code);
            int added = 0;
            foreach (KeyValuePair<string, string> entry in entries)
            {
                StringTableEntry existing = table.GetEntry(entry.Key);
                if (existing == null)
                    table.AddEntry(entry.Key, entry.Value);
                else if (overwrite && existing.Value != entry.Value)
                    existing.Value = entry.Value;
                else
                    continue;
                added++;
            }
            EditorUtility.SetDirty(table);
            EditorUtility.SetDirty(table.SharedData);
            AssetDatabase.SaveAssets();
            return added;
        }

        /// <summary>Every key → text of one language's table (empty when the table does not exist).</summary>
        public static Dictionary<string, string> ReadTable(string code)
        {
            var result = new Dictionary<string, string>();
            StringTable table = TableFor(code);
            if (table == null)
                return result;
            foreach (StringTableEntry entry in table.Values)
                result[entry.Key] = entry.Value ?? string.Empty;
            return result;
        }

        /// <summary>English text → key, for wiring static labels in generated scenes to their table entry.</summary>
        public static Dictionary<string, string> EnglishReverseLookup()
        {
            var lookup = new Dictionary<string, string>();
            StringTable table = EnglishTable();
            if (table == null)
                return lookup;
            foreach (StringTableEntry entry in table.Values)
            {
                if (!string.IsNullOrEmpty(entry.Value) && !lookup.ContainsKey(entry.Value))
                    lookup.Add(entry.Value, entry.Key);
            }
            return lookup;
        }

        /// <summary>Imports a flat JSON object of key → English text (one-time migration helper).</summary>
        public static int ImportEnglishJson(string path)
        {
            var entries = new Dictionary<string, string>();
            string json = File.ReadAllText(path);
            // Minimal parser for {"key": "value", ...} written by the migration script.
            foreach (string line in json.Split('\n'))
            {
                string trimmed = line.Trim().TrimEnd(',');
                if (!trimmed.StartsWith("\""))
                    continue;
                int split = trimmed.IndexOf("\": \"", System.StringComparison.Ordinal);
                if (split < 0)
                    continue;
                string key = trimmed.Substring(1, split - 1);
                string value = trimmed.Substring(split + 4, trimmed.Length - split - 5);
                entries[key] = value.Replace("\\\"", "\"").Replace("\\\\", "\\");
            }
            return AddMissingEnglish(entries);
        }

        private static StringTable EnglishTable() => TableFor(EnglishCode);

        private static StringTable TableFor(string code)
        {
            StringTableCollection collection = LocalizationEditorSettings.GetStringTableCollection(Loc.Table);
            return collection != null ? collection.GetTable(new LocaleIdentifier(code)) as StringTable : null;
        }
    }
}
