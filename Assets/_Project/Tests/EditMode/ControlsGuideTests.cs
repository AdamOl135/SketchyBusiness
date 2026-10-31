using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using Scrubble.EditorTools;
using Scrubble.UI;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;

namespace Scrubble.Tests
{
    /// <summary>The "what do I press" list on the Settings Controls page: key names, that every input action is listed, texts in both languages.</summary>
    public class ControlsGuideTests
    {
        private const string InputPath = "Assets/_Project/Input/Scrubble.inputactions";

        private static InputActionAsset Actions => AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputPath);

        [Test]
        public void KeysAreWrittenTheWayPlayersKnowThem()
        {
            Assert.AreEqual("W", ControlsGuide.KeyName("<Keyboard>/w"));
            Assert.AreEqual("F1", ControlsGuide.KeyName("<Keyboard>/f1"));
            Assert.AreEqual("Space", ControlsGuide.KeyName("<Keyboard>/space"));
            Assert.AreEqual("Shift", ControlsGuide.KeyName("<Keyboard>/leftShift"));
            Assert.AreEqual("[", ControlsGuide.KeyName("<Keyboard>/leftBracket"));
            Assert.AreEqual("Esc", ControlsGuide.KeyName("<Keyboard>/escape"));
            Assert.AreEqual("Enter", ControlsGuide.KeyName("<Keyboard>/numpadEnter"));
            Assert.AreEqual("Left click", ControlsGuide.KeyName("<Mouse>/leftButton"));
            Assert.AreEqual("Mouse wheel", ControlsGuide.KeyName("<Mouse>/scroll/y"));
            Assert.AreEqual("A", ControlsGuide.KeyName("<Gamepad>/buttonSouth"));
            Assert.AreEqual("Y", ControlsGuide.KeyName("<Gamepad>/buttonNorth"));
            Assert.AreEqual("RT", ControlsGuide.KeyName("<Gamepad>/rightTrigger"));
            Assert.AreEqual("L3", ControlsGuide.KeyName("<Gamepad>/leftStickPress"));
            Assert.AreEqual("D-pad up", ControlsGuide.KeyName("<Gamepad>/dpad/up"));
        }

        [Test]
        public void DevicesThatAreNotListedGiveNoName()
        {
            Assert.IsNull(ControlsGuide.KeyName("<Pen>/tip"));
            Assert.IsNull(ControlsGuide.KeyName(""));
            Assert.IsNull(ControlsGuide.KeyName(null));
            Assert.IsTrue(ControlsGuide.IsGamepad("<Gamepad>/start"));
            Assert.IsFalse(ControlsGuide.IsGamepad("<Keyboard>/tab"));
        }

        [Test]
        public void EveryRowPointsAtARealInputAction()
        {
            InputActionAsset actions = Actions;
            Assume.That(actions, Is.Not.Null);
            foreach (ControlSpec row in ControlsGuide.Rows)
            {
                foreach (string action in row.Actions)
                    Assert.IsNotNull(actions.FindAction(action), $"{row.LabelKey}: no input action '{action}'");
            }
        }

        [Test]
        public void EveryInputActionIsListedOrLeftOutOnPurpose()
        {
            InputActionAsset actions = Actions;
            Assume.That(actions, Is.Not.Null);
            var listed = new HashSet<string>(ControlsGuide.Rows.SelectMany(row => row.Actions));
            listed.UnionWith(ControlsGuide.Unlisted);

            var missing = new List<string>();
            foreach (InputActionMap map in actions.actionMaps)
            {
                foreach (InputAction action in map.actions)
                {
                    if (!listed.Contains($"{map.name}/{action.name}"))
                        missing.Add($"{map.name}/{action.name}");
                }
            }
            Assert.IsEmpty(missing, "Input actions missing from the controls list: " + string.Join(", ", missing));
        }

        [Test]
        public void EveryRowShowsSomethingForSomeDevice()
        {
            InputActionAsset actions = Actions;
            Assume.That(actions, Is.Not.Null);
            foreach (ControlSpec row in ControlsGuide.Rows)
            {
                bool shown = row.Keyboard != null || row.Gamepad != null;
                foreach (string name in row.Actions)
                {
                    InputAction action = actions.FindAction(name);
                    shown |= action.bindings.Any(binding => !binding.isComposite && ControlsGuide.KeyName(binding.path) != null);
                }
                Assert.IsTrue(shown, row.LabelKey);
            }
        }

        [Test]
        public void TheListTextsExistInEnglishAndGerman()
        {
            foreach (string code in new[] { "en", "de" })
            {
                Dictionary<string, string> table = ScrubbleLocalizationSetup.ReadTable(code);
                foreach (string key in ControlsGuide.TextKeys())
                    Assert.IsTrue(table.ContainsKey(key) && table[key].Length > 0, $"{code}: {key}");
            }
        }

        [Test]
        public void TheSettingsInBothScenesHaveTheListWired()
        {
            foreach (string path in new[] { "Assets/_Project/Scenes/Menu.unity", "Assets/_Project/Scenes/Game.unity" })
            {
                Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Additive);
                try
                {
                    int found = 0;
                    foreach (GameObject root in scene.GetRootGameObjects())
                    {
                        foreach (ControlsListView view in root.GetComponentsInChildren<ControlsListView>(true))
                        {
                            found++;
                            var serialized = new SerializedObject(view);
                            for (SerializedProperty property = serialized.GetIterator(); property.NextVisible(true);)
                            {
                                if (property.propertyType == SerializedPropertyType.ObjectReference && property.name != "m_Script")
                                    Assert.IsNotNull(property.objectReferenceValue, $"{path}: {property.propertyPath}");
                            }
                        }
                    }
                    Assert.AreEqual(1, found, path);
                }
                finally
                {
                    EditorSceneManager.CloseScene(scene, true);
                }
            }
        }
    }
}
