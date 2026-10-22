using Scrubble.Game;
using Scrubble.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Match settings in the lobby: editable by the host, read-only for everyone else.
    /// The host's edits go straight to the <see cref="MatchController"/>, which clamps and replicates them.
    /// </summary>
    public sealed class LobbySettingsView : MonoBehaviour
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private SettingStepper[] steppers;
        [SerializeField] private Toggle customWordsOnlyToggle;
        [SerializeField] private Toggle chatFilterToggle;
        [Tooltip("Cycles Sabotage: Normal → Low → Off.")]
        [SerializeField] private Button sabotageButton;
        [SerializeField] private TMP_Text sabotageLabel;
        [Tooltip("Cycles the camera rule: third / first person.")]
        [SerializeField] private Button viewButton;
        [SerializeField] private TMP_Text viewLabel;
        [Tooltip("Cycles the map (shown only when there is more than one).")]
        [SerializeField] private MapCatalog maps;
        [SerializeField] private Button mapButton;
        [SerializeField] private TMP_Text mapLabel;
        [SerializeField] private GameObject customWordsGroup;
        [SerializeField] private TMP_InputField customWordsField;
        [SerializeField] private TMP_Text customWordCountText;

        private bool customWordsLoaded;

        private void Start()
        {
            foreach (SettingStepper stepper in steppers)
            {
                MatchSettingField field = stepper.Field;
                stepper.Bind(direction => controller.StepSetting(field, direction));
            }

            customWordsOnlyToggle.onValueChanged.AddListener(controller.SetCustomWordsOnly);
            chatFilterToggle.onValueChanged.AddListener(controller.SetChatFilterEnabled);
            sabotageButton.onClick.AddListener(controller.CycleSabotageMode);
            viewButton.onClick.AddListener(controller.CycleViewMode);
            mapButton.onClick.AddListener(controller.CycleMap);
            mapButton.transform.parent.gameObject.SetActive(maps.Count > 1); // Nothing to choose with a single map.
            customWordsField.onEndEdit.AddListener(text => controller.SetCustomWords(text));
        }

        public void Render(MatchSettings settings, int customWordCount, bool editable)
        {
            foreach (SettingStepper stepper in steppers)
            {
                stepper.SetValue(MatchSettingsAccess.Get(settings, stepper.Field));
                stepper.SetEditable(editable);
            }

            customWordsOnlyToggle.SetIsOnWithoutNotify(settings.CustomWordsOnly);
            customWordsOnlyToggle.interactable = editable;
            chatFilterToggle.SetIsOnWithoutNotify(settings.ChatFilterEnabled);
            chatFilterToggle.interactable = editable;
            sabotageLabel.text = MatchText.SabotageButton(settings.Sabotage);
            sabotageButton.interactable = editable;
            viewLabel.text = MatchText.ViewButton(settings.View);
            viewButton.interactable = editable;
            mapLabel.text = MatchText.MapButton(maps.NameOf(MapChoice.Clamp(settings.Map, maps.Count)));
            mapButton.interactable = editable;

            // Custom words stay private to the host; others only see how many there are.
            customWordsGroup.SetActive(editable);
            if (editable && !customWordsLoaded)
            {
                customWordsField.SetTextWithoutNotify(controller.CustomWordsRaw);
                customWordsLoaded = true;
            }
            customWordCountText.text = string.Format(MatchText.CustomWordCount, customWordCount);
        }
    }
}
