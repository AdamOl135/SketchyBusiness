using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.Tests
{
    public class StaminaTests
    {
        private static Stamina Create() => new(4f, 5f, 1f, 0.25f);

        [Test]
        public void SprintingDrainsAFullBarInFourSeconds_ThenLocksOut()
        {
            Stamina stamina = Create();
            for (int i = 0; i < 39; i++)
                Assert.IsTrue(stamina.Tick(0.1f, true), "Still sprinting at step " + i);
            Assert.IsFalse(stamina.Exhausted);
            stamina.Tick(0.11f, true);
            Assert.IsTrue(stamina.Exhausted);
            Assert.AreEqual(0f, stamina.Value, 1e-4f);
            Assert.IsFalse(stamina.Tick(0.1f, true), "Held shift does nothing while exhausted.");
        }

        [Test]
        public void RefillsAfterTheRestDelay_AndSprintingResumesPastTheThreshold()
        {
            Stamina stamina = Create();
            stamina.Tick(4.1f, true);
            Assert.IsTrue(stamina.Exhausted);

            stamina.Tick(0.9f, false);
            Assert.AreEqual(0f, stamina.Value, 1e-4f, "Still resting.");
            stamina.Tick(0.2f, false); // Delay over; 0.1 s of refill.
            Assert.Greater(stamina.Value, 0f);
            Assert.IsTrue(stamina.Exhausted, "Below the resume threshold.");

            stamina.Tick(1.1f, false); // About 1.2 s refilled = 24% .. then a bit more.
            stamina.Tick(0.2f, false);
            Assert.IsFalse(stamina.Exhausted);
            Assert.IsTrue(stamina.Tick(0.1f, true));
        }

        [Test]
        public void FullBarIsNotShown_PartialBarIs()
        {
            Stamina stamina = Create();
            Assert.IsFalse(stamina.InUse);
            stamina.Tick(0.5f, true);
            Assert.IsTrue(stamina.InUse);
            stamina.Tick(10f, false);
            Assert.IsTrue(stamina.IsFull);
        }

        [Test]
        public void NotWantingToSprint_NeverDrains()
        {
            Stamina stamina = Create();
            stamina.Tick(10f, false);
            Assert.AreEqual(1f, stamina.Value);
        }

        [Test]
        public void ResetRestoresEverything()
        {
            Stamina stamina = Create();
            stamina.Tick(5f, true);
            stamina.Reset();
            Assert.AreEqual(1f, stamina.Value);
            Assert.IsFalse(stamina.Exhausted);
            Assert.IsTrue(stamina.Tick(0.1f, true));
        }
    }

    public class CursorRuleTests
    {
        [Test]
        public void PlayingLocksTheCursor()
        {
            Assert.IsTrue(CursorPolicy.ShouldLock(uiMode: false, typing: false, dialogOpen: false, cameraHeld: false, usingGamepad: false));
        }

        [TestCase(true, false, false, false)]
        [TestCase(false, true, false, false)]
        [TestCase(false, false, true, false)]
        [TestCase(false, false, false, true)]
        public void EachReasonFreesTheCursor(bool uiMode, bool typing, bool dialog, bool held)
        {
            Assert.IsFalse(CursorPolicy.ShouldLock(uiMode, typing, dialog, held, usingGamepad: false));
        }

        [Test]
        public void GamepadPlayersIgnoreUiMode_ButNotDialogsOrTyping()
        {
            Assert.IsTrue(CursorPolicy.ShouldLock(uiMode: true, typing: false, dialogOpen: false, cameraHeld: false, usingGamepad: true));
            Assert.IsFalse(CursorPolicy.ShouldLock(uiMode: true, typing: false, dialogOpen: true, cameraHeld: false, usingGamepad: true));
            Assert.IsFalse(CursorPolicy.ShouldLock(uiMode: true, typing: true, dialogOpen: false, cameraHeld: false, usingGamepad: true));
        }

        [Test]
        public void OnlyTheLobbyStartsWithTheFreeCursor()
        {
            Assert.IsTrue(CursorPolicy.UiModeAtPhaseStart(true));
            Assert.IsFalse(CursorPolicy.UiModeAtPhaseStart(false));
        }
    }

    public class ViewModeTests
    {
        [Test]
        public void ThirdPersonIsTheDefault_AndCyclesBothWays()
        {
            Assert.AreEqual(ViewMode.ThirdPerson, default(ViewMode));
            Assert.AreEqual(ViewMode.FirstPerson, ViewModes.Next(ViewMode.ThirdPerson));
            Assert.AreEqual(ViewMode.ThirdPerson, ViewModes.Next(ViewMode.FirstPerson));
        }

        [Test]
        public void OldHostPreferences_LoadAsThirdPerson()
        {
            // Preferences saved before the view rule existed have no View field.
            MatchSettings settings = JsonUtility.FromJson<MatchSettings>("{\"Rounds\":3,\"DrawSeconds\":80}");
            Assert.AreEqual(ViewMode.ThirdPerson, settings.View);
        }

        [Test]
        public void TheRuleTravelsWithTheLobbySettings()
        {
            var settings = new MatchSettings { LanguageCode = "en", View = ViewMode.FirstPerson };
            Assert.AreEqual(ViewMode.FirstPerson, NetMatchSettings.From(settings).ToSettings().View);
            Assert.AreNotEqual(NetMatchSettings.From(settings), NetMatchSettings.From(new MatchSettings { LanguageCode = "en" }));
        }
    }
}
