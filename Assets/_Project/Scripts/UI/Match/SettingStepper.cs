using System;
using Scrubble.Game;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>A "Label  < value >" row for one integer match setting: the arrows ask the host's controller for one step up or down.</summary>
    public sealed class SettingStepper : MonoBehaviour
    {
        [SerializeField] private MatchSettingField field;
        [SerializeField] private TMP_Text label;
        [SerializeField] private StepperControl stepper;

        private Action<int> onStep;

        public MatchSettingField Field => field;

        private void Awake() => stepper.Stepped += delta => onStep?.Invoke(delta);

        public void Bind(Action<int> stepAction) => onStep = stepAction;

        public void SetValue(int number)
        {
            label.text = MatchText.SettingLabel(field);
            stepper.SetOptions(new[] { number.ToString() }, 0);
        }

        public void SetEditable(bool editable)
        {
            stepper.interactable = editable;
            stepper.SetArrowsVisible(editable);
        }
    }
}
