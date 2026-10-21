using System;
using Scrubble.Game;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>"Label  [-] value [+]" row for one integer match setting.</summary>
    public sealed class SettingStepper : MonoBehaviour
    {
        [SerializeField] private MatchSettingField field;
        [SerializeField] private TMP_Text label;
        [SerializeField] private TMP_Text value;
        [SerializeField] private Button minusButton;
        [SerializeField] private Button plusButton;

        private Action<int> onStep;

        public MatchSettingField Field => field;

        private void Awake()
        {
            label.text = MatchText.SettingLabel(field);
            minusButton.onClick.AddListener(() => onStep?.Invoke(-1));
            plusButton.onClick.AddListener(() => onStep?.Invoke(1));
        }

        public void Bind(Action<int> stepAction) => onStep = stepAction;

        public void SetValue(int number) => value.text = number.ToString();

        public void SetEditable(bool editable)
        {
            minusButton.gameObject.SetActive(editable);
            plusButton.gameObject.SetActive(editable);
        }
    }
}
