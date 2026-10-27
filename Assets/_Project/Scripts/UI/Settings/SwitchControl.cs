using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// An "ON | OFF" switch: click a side, press A / Enter to flip it, or move left (ON) / right (OFF). Replaces checkboxes in the
    /// Settings screen.
    /// </summary>
    public sealed class SwitchControl : Selectable, IMoveHandler, ISubmitHandler
    {
        [SerializeField] private Button onButton;
        [SerializeField] private Button offButton;
        [SerializeField] private Image onBack;
        [SerializeField] private Image offBack;
        [SerializeField] private TMP_Text onLabel;
        [SerializeField] private TMP_Text offLabel;
        [SerializeField] private SettingsStyle style;
        [Tooltip("The glow shown while the mouse is over the control or it is selected.")]
        [SerializeField] private GameObject focusFrame;

        private bool value;

        /// <summary>The player flipped the switch (not raised by <see cref="SetValueWithoutNotify"/>).</summary>
        public event Action<bool> Changed;

        public bool Value => value;

        protected override void Awake()
        {
            base.Awake();
            if (!Application.isPlaying)
                return;
            onButton.onClick.AddListener(() => Set(true));
            offButton.onClick.AddListener(() => Set(false));
        }

        public void SetValueWithoutNotify(bool on)
        {
            value = on;
            Refresh();
        }

        private void Set(bool on)
        {
            if (!IsInteractable() || on == value)
                return;
            value = on;
            Refresh();
            Changed?.Invoke(value);
        }

        private void Refresh()
        {
            onBack.color = value ? style.accent : Color.clear;
            offBack.color = value ? Color.clear : style.accent;
            onLabel.color = value ? style.onAccent : style.mutedText;
            offLabel.color = value ? style.mutedText : style.onAccent;
        }

        public override void OnMove(AxisEventData eventData)
        {
            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    Set(true);
                    eventData.Use();
                    break;
                case MoveDirection.Right:
                    Set(false);
                    eventData.Use();
                    break;
                default:
                    base.OnMove(eventData);
                    break;
            }
        }

        public void OnSubmit(BaseEventData eventData) => Set(!value);

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (focusFrame != null)
                focusFrame.SetActive(state == SelectionState.Highlighted || state == SelectionState.Selected || state == SelectionState.Pressed);
        }
    }
}
