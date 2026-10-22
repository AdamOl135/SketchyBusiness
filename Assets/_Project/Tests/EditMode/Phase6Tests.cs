using System;
using System.IO;
using System.Reflection;
using System.Text.RegularExpressions;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.UI;
using Scrubble.World;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Scrubble.Tests
{
    public class PlayerAppearanceTests
    {
        [TestCase("#1ABC9C", 0x1ABC9Cu)]
        [TestCase("1abc9c", 0x1ABC9Cu)]
        [TestCase("  #FFFFFF ", 0xFFFFFFu)]
        [TestCase("#000000", 0u)]
        public void ParsesHex(string text, uint expected)
        {
            Assert.IsTrue(PlayerAppearance.TryParseHex(text, out uint rgb));
            Assert.AreEqual(expected, rgb);
        }

        [TestCase("")]
        [TestCase("#12345")]
        [TestCase("#1234567")]
        [TestCase("GGGGGG")]
        [TestCase(null)]
        public void RejectsBadHex(string text)
        {
            Assert.IsFalse(PlayerAppearance.TryParseHex(text, out _));
        }

        [Test]
        public void PackAndUnpack_CoverTheFull24BitRange()
        {
            var color = new Color32(12, 200, 255, 255);
            uint packed = PlayerAppearance.Pack(color);
            Assert.AreEqual(color, PlayerAppearance.Unpack(packed));
            Assert.AreEqual("0CC8FF", PlayerAppearance.ToHex(packed));
            Assert.AreEqual(0xFFFFFFu, PlayerAppearance.Pack(new Color32(255, 255, 255, 255)));
        }

        [Test]
        public void WithoutAChosenColour_ThePlayerKeepsTheirDefault()
        {
            var player = new PlayerId(5);
            var appearance = new PlayerAppearance { HasColor = false, ColorRgb = 0x123456 };
            Assert.AreEqual(PlayerColors.For(player), appearance.ColorFor(player));
            Assert.AreEqual(new PlayerAppearance(), appearance, "The stored RGB is ignored until a colour is chosen.");
        }

        [Test]
        public void DarkColours_AreLiftedForText_BrightOnesAreKept()
        {
            Color dark = PlayerColors.Readable(new Color(0.05f, 0.02f, 0.1f));
            Assert.Greater(dark.r + dark.g + dark.b, 0.6f);
            Color bright = new(0.2f, 0.8f, 0.4f);
            Assert.AreEqual(bright, PlayerColors.Readable(bright));
        }
    }

    public class AccessoryCatalogTests
    {
        [Test]
        public void IndicesStartAtOne_ZeroIsNone()
        {
            var catalog = ScriptableObject.CreateInstance<AccessoryCatalog>();
            try
            {
                catalog.SetEntries(new[]
                {
                    new AccessoryCatalog.Entry { Id = "a", DisplayName = "A" },
                    new AccessoryCatalog.Entry { Id = "b", DisplayName = "B" }
                });
                Assert.IsTrue(catalog.IsValid(0));
                Assert.IsTrue(catalog.IsValid(2));
                Assert.IsFalse(catalog.IsValid(3));
                Assert.IsFalse(catalog.TryGet(0, out _));
                Assert.IsTrue(catalog.TryGet(2, out AccessoryCatalog.Entry entry));
                Assert.AreEqual("b", entry.Id);
            }
            finally
            {
                Object.DestroyImmediate(catalog);
            }
        }
    }

    public class PlayerSettingsTests
    {
        [Test]
        public void OlderSettingsFiles_KeepDefaultsForNewOptions()
        {
            PlayerSettings settings = PlayerSettingsStore.FromJson("{\"ScreenShake\": false}");
            Assert.IsFalse(settings.ScreenShake);
            Assert.AreEqual(1f, settings.MasterVolume);
            Assert.AreEqual(0.8f, settings.MusicVolume);
            Assert.AreEqual(1f, settings.MouseSensitivity);
            Assert.IsFalse(settings.VSync, "VSync is off by default so the frame rate limit applies.");
            Assert.AreEqual(60, settings.FrameRateLimit);
            Assert.AreEqual(75f, settings.FirstPersonFov);
            Assert.AreEqual(-1, settings.QualityLevel);
            Assert.AreEqual(FullScreenMode.FullScreenWindow, settings.WindowMode);
            Assert.IsFalse(settings.Appearance.HasColor);
        }

        [Test]
        public void HandEditedValues_AreClamped()
        {
            PlayerSettings settings = PlayerSettingsStore.FromJson("{\"MasterVolume\": 7, \"UiScale\": 0.1, \"MouseSensitivity\": -2, \"WindowMode\": 42}");
            Assert.AreEqual(1f, settings.MasterVolume);
            Assert.AreEqual(0.8f, settings.UiScale);
            Assert.AreEqual(0.25f, settings.MouseSensitivity);
            Assert.AreEqual(FullScreenMode.FullScreenWindow, settings.WindowMode);
        }

        [Test]
        public void EmptyOrBrokenText_GivesDefaults()
        {
            Assert.AreEqual(1f, PlayerSettingsStore.FromJson(string.Empty).EffectsVolume);
            Assert.IsTrue(PlayerSettingsStore.FromJson("   ").ScreenShake);
        }
    }

    public class EggMeshNormalTests
    {
        [Test]
        public void SurfaceFacesOutward()
        {
            EggMesh.Settings settings = EggMesh.Settings.Default;
            Mesh egg = EggMesh.Create(settings);
            try
            {
                Vector3[] vertices = egg.vertices;
                Vector3[] normals = egg.normals;
                var centre = new Vector3(0f, settings.Height * 0.5f, 0f);
                int inward = 0;
                for (int i = 0; i < vertices.Length; i++)
                {
                    if (Vector3.Dot(vertices[i] - centre, normals[i]) <= 0f)
                        inward++;
                }
                Assert.Less(inward, vertices.Length / 50, "Normals must point out of the body (back faces are culled).");
            }
            finally
            {
                Object.DestroyImmediate(egg);
            }
        }
    }

    public class ConeMeshTests
    {
        [Test]
        public void SideNormalsPointOutward()
        {
            Mesh cone = ConeMesh.Create(0.1f, 0.3f, 12);
            try
            {
                Vector3[] vertices = cone.vertices;
                Vector3[] normals = cone.normals;
                for (int i = 0; i < 12; i++)
                {
                    var radial = new Vector3(vertices[i].x, 0f, vertices[i].z);
                    Assert.Greater(Vector3.Dot(radial, normals[i]), 0f, $"Base ring vertex {i}");
                }
            }
            finally
            {
                Object.DestroyImmediate(cone);
            }
        }
    }

    /// <summary>Every piece of UI text resolves to an entry in the English "UI" string table.</summary>
    public class LocalizationTests
    {
        private static bool HasEntry(string key)
        {
            Loc.Get(key); // Makes sure a locale is selected outside Play Mode.
            var table = UnityEngine.Localization.Settings.LocalizationSettings.StringDatabase.GetTable(Loc.Table);
            return table != null && table.GetEntry(key) != null;
        }

        [Test]
        public void EveryTextProperty_HasATableEntry()
        {
            foreach (Type type in new[] { typeof(MatchText), typeof(SessionMessages) })
            {
                foreach (PropertyInfo property in type.GetProperties(BindingFlags.Public | BindingFlags.Static))
                {
                    if (property.PropertyType != typeof(string))
                        continue;
                    Assert.IsTrue(HasEntry(property.Name), $"{type.Name}.{property.Name} is missing from the table.");
                }
            }
        }

        [Test]
        public void EveryKeyUsedInCode_HasATableEntry()
        {
            string scripts = Path.Combine(Application.dataPath, "_Project", "Scripts");
            var usage = new Regex(@"Loc\.(?:Get|Format)\(""(\w+)""\s*[,)]"); // Literal keys only, not "Setting" + field.
            int checkedKeys = 0;
            foreach (string file in Directory.GetFiles(scripts, "*.cs", SearchOption.AllDirectories))
            {
                foreach (Match match in usage.Matches(File.ReadAllText(file)))
                {
                    string key = match.Groups[1].Value;
                    Assert.IsTrue(HasEntry(key), $"'{key}' (used in {Path.GetFileName(file)}) is missing from the table.");
                    checkedKeys++;
                }
            }
            Assert.Greater(checkedKeys, 30);
        }

        [Test]
        public void EnumDrivenText_IsComplete()
        {
            foreach (MatchSettingField field in Enum.GetValues(typeof(MatchSettingField)))
                Assert.IsTrue(HasEntry("Setting" + field), field.ToString());
            foreach (SabotageMode mode in Enum.GetValues(typeof(SabotageMode)))
                StringAssert.StartsWith("Sabotage", MatchText.SabotageButton(mode));
            Assert.AreEqual("Round 2 of 3", MatchText.RoundLabel(1, 3));
        }
    }
}
