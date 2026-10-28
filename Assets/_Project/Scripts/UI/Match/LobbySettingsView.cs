using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// Match settings in the lobby window: editable by the host, read-only for everyone else.
    /// The host's edits go straight to the <see cref="MatchController"/>, which clamps and replicates them.
    /// </summary>
    public sealed class LobbySettingsView : MonoBehaviour
    {
        [SerializeField] private MatchController controller;
        [SerializeField] private SettingStepper[] steppers;
        [SerializeField] private SwitchControl customWordsOnlySwitch;
        [SerializeField] private SwitchControl chatFilterSwitch;
        [SerializeField] private StepperControl sabotageStepper;
        [SerializeField] private StepperControl viewStepper;
        [Tooltip("Picks the map (shown only when there is more than one).")]
        [SerializeField] private MapCatalog maps;
        [SerializeField] private StepperControl mapStepper;
        [SerializeField] private GameObject mapRow;
        [SerializeField] private GameObject customWordsGroup;
        [SerializeField] private TMP_InputField customWordsField;
        [SerializeField] private TMP_Text customWordCountText;

        private bool customWordsLoaded;
        private bool hasRendered;
        private MatchSettings lastSettings;
        private int lastCustomWordCount;
        private bool lastEditable;

        private void Start()
        {
            foreach (SettingStepper stepper in steppers)
            {
                MatchSettingField field = stepper.Field;
                stepper.Bind(direction => controller.StepSetting(field, direction));
            }

            customWordsOnlySwitch.Changed += controller.SetCustomWordsOnly;
            chatFilterSwitch.Changed += controller.SetChatFilterEnabled;
            sabotageStepper.Changed += index => controller.SetSabotageMode((SabotageMode)index);
            viewStepper.Changed += index => controller.SetViewMode((ViewMode)index);
            mapStepper.Changed += index => controller.SetMap(index < maps.Count ? index : MapChoice.Random);
            mapRow.SetActive(maps.Count > 1); // Nothing to choose with a single map.
            customWordsField.onEndEdit.AddListener(text => controller.SetCustomWords(text));
            Loc.LanguageChanged += Rerender;
        }

        private void OnDestroy() => Loc.LanguageChanged -= Rerender;

        private void Rerender()
        {
            if (hasRendered)
                Render(lastSettings, lastCustomWordCount, lastEditable);
        }

        public void Render(MatchSettings settings, int customWordCount, bool editable)
        {
            hasRendered = true;
            lastSettings = settings;
            lastCustomWordCount = customWordCount;
            lastEditable = editable;

            foreach (SettingStepper stepper in steppers)
            {
                stepper.SetValue(MatchSettingsAccess.Get(settings, stepper.Field));
                stepper.SetEditable(editable);
            }

            customWordsOnlySwitch.SetValueWithoutNotify(settings.CustomWordsOnly);
            customWordsOnlySwitch.interactable = editable;
            chatFilterSwitch.SetValueWithoutNotify(settings.ChatFilterEnabled);
            chatFilterSwitch.interactable = editable;

            SetChoice(sabotageStepper, new[]
            {
                MatchText.SabotageOption(SabotageMode.Normal), MatchText.SabotageOption(SabotageMode.Low), MatchText.SabotageOption(SabotageMode.Off)
            }, (int)settings.Sabotage, editable);
            SetChoice(viewStepper, new[] { MatchText.ViewOption(ViewMode.ThirdPerson), MatchText.ViewOption(ViewMode.FirstPerson) }, (int)settings.View, editable);

            var mapNames = new List<string>();
            for (int i = 0; i < maps.Count; i++)
                mapNames.Add(MatchText.MapOption(maps.NameOf(i)));
            if (maps.Count > 1)
                mapNames.Add(MatchText.MapOption(null));
            int mapChoice = MapChoice.Clamp(settings.Map, maps.Count);
            SetChoice(mapStepper, mapNames, mapChoice == MapChoice.Random ? maps.Count : mapChoice, editable);

            // Custom words stay private to the host; others only see how many there are.
            customWordsGroup.SetActive(editable);
            if (editable && !customWordsLoaded)
            {
                customWordsField.SetTextWithoutNotify(controller.CustomWordsRaw);
                customWordsLoaded = true;
            }
            customWordCountText.text = string.Format(MatchText.CustomWordCount, customWordCount);
        }

        private static void SetChoice(StepperControl stepper, IReadOnlyList<string> labels, int selected, bool editable)
        {
            stepper.SetOptions(labels, selected);
            stepper.interactable = editable;
            stepper.SetArrowsVisible(editable);
        }
    }
}
