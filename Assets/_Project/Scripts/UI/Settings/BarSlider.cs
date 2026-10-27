using System;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A slider drawn as a filled bar with its value written on it (no handle). The mouse drags it; the stick, D-pad or arrow keys move it
    /// in steps of a twentieth of its range, so a 30 to 250 slider is not 220 presses.
    /// </summary>
    public sealed class BarSlider : Slider
    {
        [SerializeField] private TMP_Text valueText;
        [Tooltip("The glow shown while the mouse is over the control or it is selected.")]
        [SerializeField] private GameObject focusFrame;
        [Tooltip("How far one stick / key step moves it, as a fraction of its range.")]
        [SerializeField, Range(0.01f, 0.2f)] private float stepFraction = 0.05f;

        private Func<float, string> format;

        /// <summary>The mouse button was released after a drag (volume sliders play a sample here).</summary>
        public event Action Released;

        /// <summary>How the value is written on the bar, e.g. "80%" or "Unlimited".</summary>
        public void SetFormat(Func<float, string> formatter)
        {
            format = formatter;
            RefreshText();
        }

        protected override void OnEnable()
        {
            base.OnEnable();
            onValueChanged.AddListener(OnValueChangedText);
            RefreshText();
        }

        protected override void OnDisable()
        {
            onValueChanged.RemoveListener(OnValueChangedText);
            base.OnDisable();
        }

        private void OnValueChangedText(float _) => RefreshText();

        public void RefreshText()
        {
            if (valueText != null)
                valueText.text = format != null ? format(value) : value.ToString("0.##");
        }

        public override void OnMove(AxisEventData eventData)
        {
            if (!IsActive() || !IsInteractable() || (eventData.moveDir != MoveDirection.Left && eventData.moveDir != MoveDirection.Right))
            {
                base.OnMove(eventData);
                return;
            }

            float step = Mathf.Max(wholeNumbers ? 1f : 0f, (maxValue - minValue) * stepFraction);
            value += eventData.moveDir == MoveDirection.Right ? step : -step;
            eventData.Use();
        }

        public override void OnPointerUp(PointerEventData eventData)
        {
            base.OnPointerUp(eventData);
            Released?.Invoke();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (focusFrame != null)
                focusFrame.SetActive(state == SelectionState.Highlighted || state == SelectionState.Selected || state == SelectionState.Pressed);
        }
    }
}
