using NUnit.Framework;
using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Tests
{
    /// <summary>The Settings screen's rules: page switching, what a page's reset button touches, and the single Max FPS slider.</summary>
    public class SettingsScreenTests
    {
        private static PlayerSettings Changed()
        {
            return new PlayerSettings
            {
                MasterVolume = 0.2f, MusicVolume = 0.3f, EffectsVolume = 0.4f, UiVolume = 0.5f,
                MouseSensitivity = 2f, StickSensitivity = 2.5f, InvertY = true,
                WindowMode = FullScreenMode.Windowed, ResolutionWidth = 1280, ResolutionHeight = 720, VSync = true,
                FrameRateLimit = 120, UnlimitedFps = true, UiScale = 1.1f, ShowFps = false, QualityLevel = 1,
                FirstPersonFov = 90f, ScreenShake = false,
                Appearance = new PlayerAppearance(new Color32(10, 200, 30, 255), 6)
            };
        }

        [Test]
        public void ThePageListWrapsRoundInBothDirections()
        {
            Assert.AreEqual(SettingsPage.Audio, SettingsPages.Step(SettingsPage.Graphics, 1));
            Assert.AreEqual(SettingsPage.Graphics, SettingsPages.Step(SettingsPage.Gameplay, 1));
            Assert.AreEqual(SettingsPage.Gameplay, SettingsPages.Step(SettingsPage.Graphics, -1));
            Assert.AreEqual(SettingsPage.Controls, SettingsPages.Step(SettingsPage.Graphics, -6));
        }

        [Test]
        public void ResettingTheAudioPageOnlyResetsTheVolumes()
        {
            PlayerSettings before = Changed();
            PlayerSettings after = SettingsPages.Reset(before, SettingsPage.Audio);
            var defaults = new PlayerSettings();

            Assert.AreEqual(defaults.MasterVolume, after.MasterVolume);
            Assert.AreEqual(defaults.MusicVolume, after.MusicVolume);
            Assert.AreEqual(defaults.EffectsVolume, after.EffectsVolume);
            Assert.AreEqual(defaults.UiVolume, after.UiVolume);
            // Everything else stays as it was.
            Assert.AreEqual(before.MouseSensitivity, after.MouseSensitivity);
            Assert.AreEqual(before.WindowMode, after.WindowMode);
            Assert.AreEqual(before.FirstPersonFov, after.FirstPersonFov);
            Assert.AreEqual(before.ShowFps, after.ShowFps);
        }

        [Test]
        public void ResettingGraphicsResetsDisplayAndQualityButNotAudioOrControls()
        {
            PlayerSettings before = Changed();
            PlayerSettings after = SettingsPages.Reset(before, SettingsPage.Graphics);
            var defaults = new PlayerSettings();

            Assert.AreEqual(defaults.WindowMode, after.WindowMode);
            Assert.AreEqual(defaults.ResolutionWidth, after.ResolutionWidth);
            Assert.AreEqual(defaults.ResolutionHeight, after.ResolutionHeight);
            Assert.AreEqual(defaults.VSync, after.VSync);
            Assert.AreEqual(defaults.FrameRateLimit, after.FrameRateLimit);
            Assert.AreEqual(defaults.UnlimitedFps, after.UnlimitedFps);
            Assert.AreEqual(defaults.UiScale, after.UiScale);
            Assert.AreEqual(defaults.ShowFps, after.ShowFps);
            Assert.AreEqual(defaults.QualityLevel, after.QualityLevel);
            Assert.AreEqual(before.MasterVolume, after.MasterVolume);
            Assert.AreEqual(before.MouseSensitivity, after.MouseSensitivity);
            Assert.AreEqual(before.ScreenShake, after.ScreenShake);
        }

        [Test]
        public void ResettingControlsAndGameplayTouchOnlyTheirOwnSettings()
        {
            PlayerSettings before = Changed();
            PlayerSettings controls = SettingsPages.Reset(before, SettingsPage.Controls);
            Assert.AreEqual(1f, controls.MouseSensitivity);
            Assert.AreEqual(1f, controls.StickSensitivity);
            Assert.IsFalse(controls.InvertY);
            Assert.AreEqual(before.FirstPersonFov, controls.FirstPersonFov);

            PlayerSettings gameplay = SettingsPages.Reset(before, SettingsPage.Gameplay);
            Assert.IsTrue(gameplay.ScreenShake);
            Assert.AreEqual(75f, gameplay.FirstPersonFov);
            Assert.AreEqual(before.MouseSensitivity, gameplay.MouseSensitivity);
        }

        [Test]
        public void ResettingAPageKeepsTheAvatarLookAndDoesNotChangeTheOriginal()
        {
            PlayerSettings before = Changed();
            foreach (SettingsPage page in System.Enum.GetValues(typeof(SettingsPage)))
            {
                PlayerSettings after = SettingsPages.Reset(before, page);
                Assert.AreEqual(before.Appearance.Accessory, after.Appearance.Accessory, page.ToString());
                Assert.AreEqual(before.Appearance.ColorRgb, after.Appearance.ColorRgb, page.ToString());
            }
            Assert.AreEqual(0.2f, before.MasterVolume, "The settings that were passed in are not changed.");
        }

        [Test]
        public void TheMaxFpsSliderShowsALimitOrUnlimitedAtItsEnd()
        {
            var limited = new PlayerSettings { FrameRateLimit = 144, UnlimitedFps = false };
            Assert.AreEqual(144, SettingsPages.MaxFpsPosition(limited));

            var unlimited = new PlayerSettings { FrameRateLimit = 144, UnlimitedFps = true };
            Assert.AreEqual(SettingsPages.UnlimitedPosition, SettingsPages.MaxFpsPosition(unlimited));
            Assert.Greater(SettingsPages.UnlimitedPosition, SettingsPages.MaxFps, "Unlimited is one step past the highest limit.");
        }

        [Test]
        public void MovingTheMaxFpsSliderSetsTheLimitOrUnlimited()
        {
            var settings = new PlayerSettings { FrameRateLimit = 60, UnlimitedFps = false };

            SettingsPages.SetMaxFpsPosition(settings, 100);
            Assert.AreEqual(100, settings.FrameRateLimit);
            Assert.IsFalse(settings.UnlimitedFps);

            SettingsPages.SetMaxFpsPosition(settings, SettingsPages.UnlimitedPosition);
            Assert.IsTrue(settings.UnlimitedFps);
            Assert.AreEqual(100, settings.FrameRateLimit, "The last limit is remembered while unlimited.");

            SettingsPages.SetMaxFpsPosition(settings, SettingsPages.MaxFps);
            Assert.IsFalse(settings.UnlimitedFps);
            Assert.AreEqual(SettingsPages.MaxFps, settings.FrameRateLimit);

            SettingsPages.SetMaxFpsPosition(settings, 5);
            Assert.AreEqual(SettingsPages.MinFps, settings.FrameRateLimit, "Never below the lowest limit.");
        }

        [Test]
        public void TheMaxFpsSliderIsGreyedOutWhileVSyncIsOn()
        {
            Assert.IsTrue(SettingsPages.MaxFpsAdjustable(new PlayerSettings { VSync = false }));
            Assert.IsFalse(SettingsPages.MaxFpsAdjustable(new PlayerSettings { VSync = true }));
        }
    }
}
