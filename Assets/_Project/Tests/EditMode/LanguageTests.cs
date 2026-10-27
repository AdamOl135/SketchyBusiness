using System.Collections.Generic;
using System.Linq;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.EditorTools;
using Scrubble.Game;
using Scrubble.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using PlayerSettings = Scrubble.Core.PlayerSettings;

namespace Scrubble.Tests
{
    /// <summary>The interface languages: which one a player gets, that the German table is complete, and the pick-from-list control.</summary>
    public class LanguageTests
    {
        [Test]
        public void ASavedLanguageAlwaysWins()
        {
            Assert.AreEqual("en", LanguageChoice.Resolve("en", SystemLanguage.German));
            Assert.AreEqual("de", LanguageChoice.Resolve("de", SystemLanguage.English));
        }

        [Test]
        public void WithoutAChoiceThePcsLanguageDecidesAndEnglishIsTheFallback()
        {
            Assert.AreEqual("de", LanguageChoice.Resolve("", SystemLanguage.German));
            Assert.AreEqual("en", LanguageChoice.Resolve(null, SystemLanguage.English));
            Assert.AreEqual("en", LanguageChoice.Resolve("", SystemLanguage.French));
            Assert.AreEqual("de", LanguageChoice.Resolve("xx", SystemLanguage.German), "A language that is not shipped counts as no choice.");
        }

        [Test]
        public void EveryLanguageHasItsOwnName()
        {
            Assert.AreEqual(LanguageChoice.Codes.Length, LanguageChoice.NativeNames.Length);
            Assert.AreEqual("en", LanguageChoice.Codes[0], "The first language is the fallback.");
            Assert.AreEqual(1, LanguageChoice.IndexOf("de"));
            Assert.AreEqual(-1, LanguageChoice.IndexOf("fr"));
        }

        [Test]
        public void TheSavedLanguageIsKeptOnlyWhenItIsShipped()
        {
            Assert.AreEqual(string.Empty, new PlayerSettings().Language);
            Assert.AreEqual("de", PlayerSettingsStore.FromJson("{\"Language\": \"de\"}").Language);
            Assert.AreEqual(string.Empty, PlayerSettingsStore.FromJson("{\"Language\": \"fr\"}").Language);
            Assert.AreEqual(string.Empty, PlayerSettingsStore.FromJson("{\"MasterVolume\": 0.5}").Language, "Older files never picked one.");
        }

        [Test]
        public void ResettingAPageNeverChangesTheLanguage()
        {
            var settings = new PlayerSettings { Language = "de" };
            foreach (SettingsPage page in new[] { SettingsPage.Graphics, SettingsPage.Audio, SettingsPage.Controls, SettingsPage.Gameplay })
                Assert.AreEqual("de", SettingsPages.Reset(settings, page).Language, page.ToString());
        }

        // ---------- The string tables ----------

        [Test]
        public void GermanHasEveryEnglishTextAndNothingEmpty()
        {
            Dictionary<string, string> english = ScrubbleLocalizationSetup.ReadTable("en");
            Dictionary<string, string> german = ScrubbleLocalizationSetup.ReadTable("de");
            Assume.That(english.Count, Is.GreaterThan(0));

            string[] missing = english.Keys.Where(key => !german.TryGetValue(key, out string text) || string.IsNullOrEmpty(text)).ToArray();
            Assert.IsEmpty(missing, "Missing German: " + string.Join(", ", missing));
            string[] extra = german.Keys.Where(key => !english.ContainsKey(key)).ToArray();
            Assert.IsEmpty(extra, "German entries without an English one: " + string.Join(", ", extra));
        }

        private const string PlaceholderPattern = @"\{\d+(:[^}]*)?\}";
        private const string TagPattern = @"</?[a-z]+[^>]*>";

        [Test]
        public void GermanKeepsEveryPlaceholderAndRichTextTag()
        {
            Dictionary<string, string> english = ScrubbleLocalizationSetup.ReadTable("en");
            Dictionary<string, string> german = ScrubbleLocalizationSetup.ReadTable("de");
            Assume.That(german.Count, Is.GreaterThan(0));

            var broken = new List<string>();
            foreach (KeyValuePair<string, string> entry in english)
            {
                if (!german.TryGetValue(entry.Key, out string translated))
                    continue;
                if (!Pieces(entry.Value, PlaceholderPattern).SequenceEqual(Pieces(translated, PlaceholderPattern)) ||
                    !Pieces(entry.Value, TagPattern).SequenceEqual(Pieces(translated, TagPattern)))
                    broken.Add(entry.Key);
            }
            Assert.IsEmpty(broken, "Placeholders or tags differ from English in: " + string.Join(", ", broken));
        }

        private static IEnumerable<string> Pieces(string text, string pattern) =>
            Regex.Matches(text, pattern).Select(match => match.Value).OrderBy(value => value, System.StringComparer.Ordinal);

        [Test]
        public void EveryMapAndAccessoryHasAnEntryInEveryLanguage()
        {
            var keys = new List<string>();

            string[] mapGuids = AssetDatabase.FindAssets("t:MapCatalog");
            Assume.That(mapGuids.Length, Is.GreaterThan(0));
            var maps = AssetDatabase.LoadAssetAtPath<MapCatalog>(AssetDatabase.GUIDToAssetPath(mapGuids[0]));
            for (int i = 0; i < maps.Count; i++)
                keys.Add(MapDefinition.LocalizationKey(maps.Get(i).DisplayName));

            string[] accessoryGuids = AssetDatabase.FindAssets("t:AccessoryCatalog");
            Assume.That(accessoryGuids.Length, Is.GreaterThan(0));
            var accessories = AssetDatabase.LoadAssetAtPath<AccessoryCatalog>(AssetDatabase.GUIDToAssetPath(accessoryGuids[0]));
            for (byte i = 1; i <= accessories.Count; i++)
            {
                accessories.TryGet(i, out AccessoryCatalog.Entry entry);
                keys.Add("Accessory_" + entry.Id);
            }

            foreach (string code in LanguageChoice.Codes)
            {
                Dictionary<string, string> table = ScrubbleLocalizationSetup.ReadTable(code);
                string[] missing = keys.Where(key => !table.ContainsKey(key) || string.IsNullOrEmpty(table[key])).ToArray();
                Assert.IsEmpty(missing, $"{code}: missing {string.Join(", ", missing)}");
            }
        }

        [Test]
        public void AMapNameBecomesATableKeyOfLettersAndDigits()
        {
            Assert.AreEqual("Map_SciFiHangar", MapDefinition.LocalizationKey("Sci-Fi Hangar"));
            Assert.AreEqual("Map_VillageGreen", MapDefinition.LocalizationKey("Village Green"));
            Assert.AreEqual("Map_", MapDefinition.LocalizationKey(null));
        }

        [Test]
        public void TheTitleBoardCanWriteTheGreetingInEveryLanguage()
        {
            foreach (string code in LanguageChoice.Codes)
            {
                Dictionary<string, string> table = ScrubbleLocalizationSetup.ReadTable(code);
                Assume.That(table.ContainsKey("TitleWelcome"));
                string[] missing = table["TitleWelcome"].Where(letter => letter != ' ' && !Scrubble.Drawing.StrokeFont.HasGlyph(letter)).Select(letter => letter.ToString()).ToArray();
                Assert.IsEmpty(missing, $"{code}: the board font has no glyph for: {string.Join(" ", missing)}");
            }
        }

        [Test]
        public void TextOutsidePlayModeIsAlwaysEnglish()
        {
            Assert.AreEqual("Settings", Loc.Get("Settings"));
            Assert.AreEqual("Fallback", Loc.GetOr("NoSuchKeyAnywhere", "Fallback"));
            Assert.AreEqual("Settings", Loc.GetOr("Settings", "Fallback"));
        }

        // ---------- The pick-from-list control ----------

        private static ListPickerControl MakePicker(out GameObject owner)
        {
            owner = new GameObject("Picker", typeof(RectTransform));
            var label = new GameObject("Value", typeof(RectTransform)).AddComponent<TextMeshProUGUI>();
            label.transform.SetParent(owner.transform, false);
            var picker = owner.AddComponent<ListPickerControl>();
            var serialized = new SerializedObject(picker);
            serialized.FindProperty("valueText").objectReferenceValue = label;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            return picker;
        }

        [Test]
        public void PickingAnotherOptionChangesTheTextAndRaisesChangedOnce()
        {
            ListPickerControl picker = MakePicker(out GameObject owner);
            try
            {
                picker.SetOptions(new[] { "Native", "1920 x 1080", "1280 x 720" }, 0);
                var chosen = new List<int>();
                picker.Changed += chosen.Add;

                picker.Pick(2);
                Assert.AreEqual(2, picker.Index);
                Assert.AreEqual("1280 x 720", owner.GetComponentInChildren<TMP_Text>().text);
                CollectionAssert.AreEqual(new[] { 2 }, chosen);

                picker.Pick(2);
                Assert.AreEqual(1, chosen.Count, "Choosing the current option again changes nothing.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }

        [Test]
        public void SettingTheValueFromCodeIsSilentAndClamped()
        {
            ListPickerControl picker = MakePicker(out GameObject owner);
            try
            {
                picker.SetOptions(new[] { "English", "Deutsch" }, 0);
                int raised = 0;
                picker.Changed += _ => raised++;

                picker.SetValueWithoutNotify(1);
                Assert.AreEqual(1, picker.Index);
                picker.SetValueWithoutNotify(9);
                Assert.AreEqual(1, picker.Index);
                picker.Pick(-3);
                Assert.AreEqual(0, picker.Index, "Out of range picks the nearest option.");
                Assert.AreEqual(1, raised, "Only the pick raised the event.");
            }
            finally
            {
                Object.DestroyImmediate(owner);
            }
        }
    }
}
