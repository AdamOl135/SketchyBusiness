using NUnit.Framework;
using Scrubble.Core;
using UnityEditor;
using UnityEngine;
using PlayerSettings = Scrubble.Core.PlayerSettings;

namespace Scrubble.Tests
{
    /// <summary>The Graphics page's quality options: presets, what they mean for the render pipeline, brightness and older settings files.</summary>
    public class GraphicsPresetTests
    {
        [Test]
        public void TheDefaultsAreTheHighPresetSoNothingChangesForExistingPlayers()
        {
            var defaults = new PlayerSettings();
            Assert.AreEqual(GraphicsPreset.High, GraphicsPresets.Detect(defaults));
            Assert.AreEqual(1f, defaults.RenderScale);
            Assert.AreEqual(1f, defaults.Brightness);
        }

        [Test]
        public void HighIsExactlyWhatTheProjectsRenderPipelineHadBeforeTheOptionsExisted()
        {
            var asset = AssetDatabase.LoadMainAssetAtPath("Assets/Settings/PC_RPAsset.asset");
            Assume.That(asset, Is.Not.Null);
            var serialized = new SerializedObject(asset);

            ShadowProfile high = GraphicsPresets.ShadowProfileFor(GraphicsPresets.ShadowHigh);
            Assert.AreEqual(serialized.FindProperty("m_MainLightShadowmapResolution").intValue, high.Resolution);
            Assert.AreEqual(serialized.FindProperty("m_ShadowDistance").floatValue, high.Distance, 1e-4f);
            Assert.AreEqual(serialized.FindProperty("m_ShadowCascadeCount").intValue, high.Cascades);
            Assert.AreEqual(serialized.FindProperty("m_MSAA").intValue, GraphicsPresets.MsaaSamples(new PlayerSettings().AntiAliasing));
            Assert.AreEqual(serialized.FindProperty("m_RenderScale").floatValue, new PlayerSettings().RenderScale, 1e-4f);
        }

        [Test]
        public void EachPresetSetsItsValuesAndIsRecognisedAgain()
        {
            foreach (GraphicsPreset preset in new[] { GraphicsPreset.Low, GraphicsPreset.Medium, GraphicsPreset.High })
            {
                var settings = new PlayerSettings { ShadowQuality = 1, AntiAliasing = 3, RenderScale = 1.2f };
                GraphicsPresets.Apply(settings, preset);
                Assert.AreEqual(preset, GraphicsPresets.Detect(settings), preset.ToString());
            }

            var low = new PlayerSettings();
            GraphicsPresets.Apply(low, GraphicsPreset.Low);
            Assert.AreEqual(GraphicsPresets.ShadowLow, low.ShadowQuality);
            Assert.AreEqual(GraphicsPresets.AntiAliasingOff, low.AntiAliasing);
            Assert.AreEqual(0.75f, low.RenderScale, 1e-4f);

            var medium = new PlayerSettings();
            GraphicsPresets.Apply(medium, GraphicsPreset.Medium);
            Assert.AreEqual(GraphicsPresets.ShadowMedium, medium.ShadowQuality);
            Assert.AreEqual(GraphicsPresets.AntiAliasingFxaa, medium.AntiAliasing);
            Assert.AreEqual(1f, medium.RenderScale, 1e-4f);
        }

        [Test]
        public void ChangingASingleOptionMakesItCustom()
        {
            var settings = new PlayerSettings();
            GraphicsPresets.Apply(settings, GraphicsPreset.Medium);
            settings.ShadowQuality = GraphicsPresets.ShadowHigh;
            Assert.AreEqual(GraphicsPreset.Custom, GraphicsPresets.Detect(settings));

            settings = new PlayerSettings();
            settings.RenderScale = 0.9f;
            Assert.AreEqual(GraphicsPreset.Custom, GraphicsPresets.Detect(settings));

            settings = new PlayerSettings();
            settings.AntiAliasing = GraphicsPresets.AntiAliasingMsaa4;
            Assert.AreEqual(GraphicsPreset.Custom, GraphicsPresets.Detect(settings));
        }

        [Test]
        public void ChoosingCustomChangesNothing()
        {
            var settings = new PlayerSettings { ShadowQuality = 0, AntiAliasing = 3, RenderScale = 1.1f };
            GraphicsPresets.Apply(settings, GraphicsPreset.Custom);
            Assert.AreEqual(0, settings.ShadowQuality);
            Assert.AreEqual(3, settings.AntiAliasing);
            Assert.AreEqual(1.1f, settings.RenderScale, 1e-4f);
        }

        [Test]
        public void BetterShadowLevelsAreNeverSmallerOrCloser()
        {
            ShadowProfile low = GraphicsPresets.ShadowProfileFor(GraphicsPresets.ShadowLow);
            ShadowProfile medium = GraphicsPresets.ShadowProfileFor(GraphicsPresets.ShadowMedium);
            ShadowProfile high = GraphicsPresets.ShadowProfileFor(GraphicsPresets.ShadowHigh);
            Assert.LessOrEqual(low.Resolution, medium.Resolution);
            Assert.LessOrEqual(medium.Resolution, high.Resolution);
            Assert.Less(low.Distance, medium.Distance);
            Assert.Less(medium.Distance, high.Distance);
            Assert.LessOrEqual(low.Cascades, high.Cascades);
            Assert.AreEqual(high.Resolution, GraphicsPresets.ShadowProfileFor(99).Resolution, "Out of range means the best level.");
            Assert.AreEqual(low.Resolution, GraphicsPresets.ShadowProfileFor(-3).Resolution, "Out of range means the lowest level.");
        }

        [Test]
        public void AntiAliasingChoicesMapToMsaaSamplesOrFxaa()
        {
            Assert.AreEqual(1, GraphicsPresets.MsaaSamples(GraphicsPresets.AntiAliasingOff));
            Assert.AreEqual(1, GraphicsPresets.MsaaSamples(GraphicsPresets.AntiAliasingFxaa));
            Assert.AreEqual(2, GraphicsPresets.MsaaSamples(GraphicsPresets.AntiAliasingMsaa2));
            Assert.AreEqual(4, GraphicsPresets.MsaaSamples(GraphicsPresets.AntiAliasingMsaa4));
            Assert.IsTrue(GraphicsPresets.UsesFxaa(GraphicsPresets.AntiAliasingFxaa));
            Assert.IsFalse(GraphicsPresets.UsesFxaa(GraphicsPresets.AntiAliasingMsaa2));
            Assert.IsFalse(GraphicsPresets.UsesFxaa(GraphicsPresets.AntiAliasingOff));
        }

        [Test]
        public void BrightnessChangesNothingAtOneAndLiftsOrDarkensAroundIt()
        {
            Assert.AreEqual(0f, GraphicsPresets.BrightnessToGamma(1f), 1e-6f);
            Assert.Greater(GraphicsPresets.BrightnessToGamma(1.3f), 0f);
            Assert.Less(GraphicsPresets.BrightnessToGamma(0.7f), 0f);
            Assert.Greater(GraphicsPresets.BrightnessToGamma(1.5f), GraphicsPresets.BrightnessToGamma(1.2f));
            Assert.AreEqual(GraphicsPresets.BrightnessToGamma(1.5f), GraphicsPresets.BrightnessToGamma(5f), 1e-6f, "Beyond the range is the end of the range.");
            Assert.AreEqual(GraphicsPresets.BrightnessToGamma(0.5f), GraphicsPresets.BrightnessToGamma(-2f), 1e-6f);
        }

        [Test]
        public void ValuesFromAHandEditedFileAreKeptInRange()
        {
            PlayerSettings settings = PlayerSettingsStore.FromJson("{\"Brightness\": 9, \"ShadowQuality\": 7, \"AntiAliasing\": -4, \"RenderScale\": 0.01}");
            Assert.AreEqual(GraphicsPresets.MaxBrightness, settings.Brightness);
            Assert.AreEqual(GraphicsPresets.ShadowHigh, settings.ShadowQuality);
            Assert.AreEqual(GraphicsPresets.AntiAliasingOff, settings.AntiAliasing);
            Assert.AreEqual(GraphicsPresets.MinRenderScale, settings.RenderScale);
        }

        [Test]
        public void AnOlderSettingsFileKeepsTheLookItHadAndIsMigrated()
        {
            // No new fields at all: the High look, as before.
            PlayerSettings older = PlayerSettingsStore.FromJson("{\"MasterVolume\": 0.5}");
            Assert.AreEqual(GraphicsPreset.High, GraphicsPresets.Detect(older));
            Assert.AreEqual(1f, older.Brightness);

            // The PC quality level stays; the old light "Mobile" level becomes the Low preset.
            Assert.AreEqual(1, PlayerSettingsStore.FromJson("{\"QualityLevel\": 1}").QualityLevel);
            PlayerSettings mobile = PlayerSettingsStore.FromJson("{\"QualityLevel\": 0}");
            Assert.AreEqual(GraphicsPreset.Low, GraphicsPresets.Detect(mobile));
            Assert.AreEqual(-1, mobile.QualityLevel);
        }

        [Test]
        public void ResettingTheGraphicsPageAlsoResetsTheQualityOptionsButNotOtherPages()
        {
            var settings = new PlayerSettings { Brightness = 1.4f, ShadowQuality = 0, AntiAliasing = 3, RenderScale = 0.6f, MasterVolume = 0.1f };
            PlayerSettings after = SettingsPages.Reset(settings, SettingsPage.Graphics);
            Assert.AreEqual(1f, after.Brightness);
            Assert.AreEqual(GraphicsPreset.High, GraphicsPresets.Detect(after));
            Assert.AreEqual(0.1f, after.MasterVolume, 1e-6f);

            // Another page's reset leaves the picture settings alone.
            PlayerSettings audio = SettingsPages.Reset(settings, SettingsPage.Audio);
            Assert.AreEqual(1.4f, audio.Brightness, 1e-6f);
            Assert.AreEqual(0.6f, audio.RenderScale, 1e-6f);
        }
    }
}
