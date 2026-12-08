using System;
using System.Collections;
using System.Reflection;
using NUnit.Framework;
using Scrubble.Core;
using Scrubble.Networking;
using Scrubble.UI;
using Scrubble.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UI;

namespace Scrubble.Tests
{
    /// <summary>
    /// End-to-end Play Mode checks for the real Bootstrap -> Menu -> Game UI stack (opening Settings from the in-game
    /// Pause Menu, layering order, and modal gameplay input gating).
    /// </summary>
    public class InGameUiPlayTests
    {
        private static IEnumerator WaitUntil(Func<bool> condition, float timeoutSeconds, string description)
        {
            float deadline = Time.realtimeSinceStartup + timeoutSeconds;
            while (!condition())
            {
                if (Time.realtimeSinceStartup > deadline)
                    Assert.Fail($"Timed out waiting for: {description}");
                yield return null;
            }
        }

        [UnityTest]
        public IEnumerator PauseMenu_OpensSettingsOnTopAndGatesGameplayInput()
        {
            PlayerSettings savedSettings = PlayerSettingsStore.Current.Clone();
            try
            {
                SceneManager.LoadScene("Bootstrap", LoadSceneMode.Single);
                yield return WaitUntil(
                    () => SessionServices.Instance != null && SceneManager.GetActiveScene().name == "Menu",
                    15f, "Bootstrap to load Menu scene");

                NetworkSessionBehaviour session = SessionServices.Instance.Session;
                Assert.IsTrue(session.Host(), "Host() must start cleanly from Menu.");

                yield return WaitUntil(
                    () => SceneManager.GetActiveScene().name == "Game" && PlayerAvatar.Local != null,
                    15f, "Host to load Game scene and spawn local avatar");

                yield return null;

                // Close the initial Lobby window so gameplay input is active (just like walking around the theater).
                LobbyPanel lobby = UnityEngine.Object.FindFirstObjectByType<LobbyPanel>(FindObjectsInactive.Include);
                Assert.IsNotNull(lobby, "LobbyPanel must exist in Game scene.");
                UiWindow lobbyWindow = lobby.GetComponentInChildren<UiWindow>(true);
                Assert.IsNotNull(lobbyWindow, "LobbyPanel UiWindow must exist.");
                lobbyWindow.Close();
                yield return null;

                Assert.IsFalse(TextInputFocus.GameplayPaused, "Gameplay input should be active once Lobby is closed.");

                PauseMenu pause = UnityEngine.Object.FindFirstObjectByType<PauseMenu>(FindObjectsInactive.Include);
                SettingsPanel settings = UnityEngine.Object.FindFirstObjectByType<SettingsPanel>(FindObjectsInactive.Include);
                Assert.IsNotNull(pause, "PauseMenu must exist in Game scene.");
                Assert.IsNotNull(settings, "SettingsPanel must exist in Game scene.");

                // Open Pause Menu and click its Settings button.
                pause.Open();
                yield return null;

                Assert.IsTrue(pause.IsOpen, "PauseMenu must be open.");
                Assert.IsTrue(TextInputFocus.GameplayPaused, "Gameplay input must pause while PauseMenu is open.");

                var settingsButtonField = typeof(PauseMenu).GetField("settingsButton", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(settingsButtonField);
                var settingsButton = settingsButtonField.GetValue(pause) as Button;
                Assert.IsNotNull(settingsButton, "PauseMenu.settingsButton must be wired.");

                settingsButton.onClick.Invoke();
                yield return null;

                Assert.IsTrue(SettingsPanel.IsOpen, "Clicking Settings from Pause Menu must open SettingsPanel.");
                Assert.Greater(settings.transform.GetSiblingIndex(), pause.transform.GetSiblingIndex(),
                    "SettingsPanel must render and raycast in front of PauseMenu.");
                Assert.IsTrue(TextInputFocus.GameplayPaused, "Gameplay input must remain paused while Settings is open.");

                // Close Settings: Pause Menu remains open and gameplay stays paused.
                settings.Close();
                yield return null;

                Assert.IsFalse(SettingsPanel.IsOpen, "SettingsPanel must close.");
                Assert.IsTrue(pause.IsOpen, "PauseMenu should remain open after closing Settings.");
                Assert.IsTrue(TextInputFocus.GameplayPaused, "Gameplay input must stay paused while PauseMenu is still open.");

                // Close Pause Menu: gameplay input resumes.
                pause.Close();
                yield return null;

                Assert.IsFalse(pause.IsOpen, "PauseMenu must close.");
                Assert.IsFalse(TextInputFocus.GameplayPaused, "Gameplay input must resume once all modals are closed.");

                // Leave cleanly back to Menu.
                session.Leave();
                yield return WaitUntil(
                    () => session.State == SessionState.Offline && SceneManager.GetActiveScene().name == "Menu",
                    15f, "Session.Leave to return cleanly to Menu");
            }
            finally
            {
                PlayerSettingsStore.Apply(savedSettings, persist: true);
                if (SessionServices.Instance != null && SessionServices.Instance.Session != null &&
                    SessionServices.Instance.Session.State != SessionState.Offline)
                {
                    SessionServices.Instance.Session.Leave();
                }
            }
        }
    }
}
