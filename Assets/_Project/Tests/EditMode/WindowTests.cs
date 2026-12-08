using System.Collections.Generic;
using NUnit.Framework;
using Scrubble.EditorTools;
using Scrubble.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

namespace Scrubble.Tests
{
    /// <summary>The big windows (host, join, credits, customize, pause) are generated and wired by the scene builder: every reference must be set.</summary>
    public class WindowTests
    {
        private const string MenuScene = "Assets/_Project/Scenes/Menu.unity";
        private const string GameScene = "Assets/_Project/Scenes/Game.unity";

        private static List<string> MissingReferences<T>(string scenePath) where T : Component
        {
            Scene scene = EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Additive);
            try
            {
                var missing = new List<string>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (T component in root.GetComponentsInChildren<T>(true))
                    {
                        var serialized = new SerializedObject(component);
                        for (SerializedProperty property = serialized.GetIterator(); property.NextVisible(true);)
                        {
                            if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script"
                                && property.objectReferenceValue == null)
                                missing.Add($"{typeof(T).Name}.{property.propertyPath}");
                        }
                    }
                }
                return missing;
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TheMenuScreenIsFullyWired()
        {
            Assert.IsEmpty(MissingReferences<MenuScreen>(MenuScene));
        }

        [Test]
        public void EveryWindowInTheMenuIsWired()
        {
            Assert.IsEmpty(MissingReferences<UiWindow>(MenuScene));
            Assert.IsEmpty(MissingReferences<CustomizePanel>(MenuScene));
        }

        [Test]
        public void ThePauseWindowAndTheCustomizeWindowInTheGameAreWired()
        {
            Assert.IsEmpty(MissingReferences<PauseMenu>(GameScene));
            Assert.IsEmpty(MissingReferences<CustomizePanel>(GameScene));
            Assert.IsEmpty(MissingReferences<ListPickerPopup>(GameScene));
        }

        [Test]
        public void TheLobbyWindowIsFullyWired()
        {
            Assert.IsEmpty(MissingReferences<LobbyPanel>(GameScene));
            Assert.IsEmpty(MissingReferences<LobbySettingsView>(GameScene));
            Assert.IsEmpty(MissingReferences<SettingStepper>(GameScene));
            Assert.IsEmpty(MissingReferences<WordChoicePanel>(GameScene));
            Assert.IsEmpty(MissingReferences<PhaseBannerPanel>(GameScene));
        }

        [Test]
        public void TheMenuHasHostJoinCreditsAndCustomizeWindows()
        {
            Scene scene = EditorSceneManager.OpenScene(MenuScene, OpenSceneMode.Additive);
            try
            {
                var names = new List<string>();
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    foreach (UiWindow window in root.GetComponentsInChildren<UiWindow>(true))
                        names.Add(window.name);
                }
                CollectionAssert.IsSupersetOf(names, new[] { "Host Window", "Join Window", "Credits Window", "Customize Panel" });
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void TheNewWindowTextsExistInEnglishAndGerman()
        {
            foreach (string code in new[] { "en", "de" })
            {
                Dictionary<string, string> table = ScrubbleLocalizationSetup.ReadTable(code);
                foreach (string key in new[] { "CameraView", "ViewOptionThird", "ViewOptionFirst", "ColourPresets", "LobbyRules", "HideLobby", "OpenLobby", "SabotageRow", "SabotageOptionNormal", "SabotageOptionLow", "SabotageOptionOff", "MapRow", "CustomWordsRow", "LobbyAddress", "PublicIpLabel" })
                    Assert.IsTrue(table.ContainsKey(key) && table[key].Length > 0, $"{code}: {key}");
            }
        }

        [Test]
        public void GameCanvasLayering_PutsSettingsAbovePauseAndOverlaysAboveHud()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            try
            {
                Transform hud = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    if (root.name == "Game HUD")
                    {
                        hud = root.transform;
                        break;
                    }
                }
                Assert.IsNotNull(hud, "Game HUD canvas root must exist.");

                Transform stamina = hud.Find("Stamina Bar");
                Transform emotes = hud.Find("Emote Wheel");
                Transform overlays = hud.Find("Overlays");
                Transform pause = hud.Find("Pause Menu");
                Transform settings = hud.Find("Settings Panel");
                Transform confirm = hud.Find("Confirm Dialog");

                Assert.IsNotNull(stamina);
                Assert.IsNotNull(emotes);
                Assert.IsNotNull(overlays);
                Assert.IsNotNull(pause);
                Assert.IsNotNull(settings);
                Assert.IsNotNull(confirm);

                Assert.Less(stamina.GetSiblingIndex(), overlays.GetSiblingIndex(), "Stamina bar must sit under Overlays.");
                Assert.Less(emotes.GetSiblingIndex(), overlays.GetSiblingIndex(), "Emote wheel must sit under Overlays.");
                Assert.Less(pause.GetSiblingIndex(), settings.GetSiblingIndex(), "Settings Panel must draw and raycast above Pause Menu.");
                Assert.Less(settings.GetSiblingIndex(), confirm.GetSiblingIndex(), "Confirm Dialog must sit above Settings Panel.");

                Image settingsDim = settings.Find("Dim")?.GetComponent<Image>();
                Assert.IsNotNull(settingsDim);
                Assert.AreEqual(1f, settingsDim.color.a, 1e-4f, "In-game Settings backdrop must be opaque.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }

        [Test]
        public void WordChoicePanel_StartsNonModalWithFocusRoot()
        {
            Scene scene = EditorSceneManager.OpenScene(GameScene, OpenSceneMode.Additive);
            try
            {
                WordChoicePanel panel = null;
                foreach (GameObject root in scene.GetRootGameObjects())
                {
                    panel = root.GetComponentInChildren<WordChoicePanel>(true);
                    if (panel != null)
                        break;
                }
                Assert.IsNotNull(panel);
                var serialized = new SerializedObject(panel);
                var focusRoot = serialized.FindProperty("focusRoot").objectReferenceValue as FocusRoot;
                Assert.IsNotNull(focusRoot, "WordChoicePanel.focusRoot must be wired.");
                Assert.IsFalse(focusRoot.Modal, "WordChoicePanel must start non-modal so guessers keep camera control.");
            }
            finally
            {
                EditorSceneManager.CloseScene(scene, true);
            }
        }
    }
}
