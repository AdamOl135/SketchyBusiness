using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A "< option >" choice: click the arrows, or move left / right with the stick, D-pad or arrow keys. Wraps round at the ends.
    /// Replaces dropdowns in the Settings screen (awkward with a controller).
    /// </summary>
    public sealed class StepperControl : Selectable, IMoveHandler
    {
        [SerializeField] private TMP_Text valueText;
        [SerializeField] private Button previousButton;
        [SerializeField] private Button nextButton;
        [Tooltip("The glow shown while the mouse is over the control or it is selected.")]
        [SerializeField] private GameObject focusFrame;

        private readonly List<string> options = new();
        private int index;

        /// <summary>The player picked another option (not raised by <see cref="SetValueWithoutNotify"/>).</summary>
        public event Action<int> Changed;

        public int Index => index;
        public int OptionCount => options.Count;

        protected override void Awake()
        {
            base.Awake();
            if (!Application.isPlaying)
                return;
            previousButton.onClick.AddListener(() => Step(-1));
            nextButton.onClick.AddListener(() => Step(1));
        }

        public void SetOptions(IReadOnlyList<string> labels, int selected)
        {
            options.Clear();
            options.AddRange(labels);
            SetValueWithoutNotify(selected);
        }

        public void SetValueWithoutNotify(int value)
        {
            index = options.Count == 0 ? 0 : Mathf.Clamp(value, 0, options.Count - 1);
            valueText.text = options.Count == 0 ? string.Empty : options[index];
        }

        /// <summary>Moves by <paramref name="delta"/> options (wrapping) and raises <see cref="Changed"/>.</summary>
        public void Step(int delta)
        {
            if (!IsInteractable() || options.Count == 0)
                return;
            index = ((index + delta) % options.Count + options.Count) % options.Count;
            valueText.text = options[index];
            Changed?.Invoke(index);
        }

        public override void OnMove(AxisEventData eventData)
        {
            switch (eventData.moveDir)
            {
                case MoveDirection.Left:
                    Step(-1);
                    eventData.Use();
                    break;
                case MoveDirection.Right:
                    Step(1);
                    eventData.Use();
                    break;
                default:
                    base.OnMove(eventData);
                    break;
            }
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (focusFrame != null)
                focusFrame.SetActive(state == SelectionState.Highlighted || state == SelectionState.Selected || state == SelectionState.Pressed);
        }
    }
}
