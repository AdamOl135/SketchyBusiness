using System;
using System.Collections.Generic;
using Scrubble.World;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A "pick from a list" choice for long lists (screen resolution, language): shows the current option; clicking it, or pressing A /
    /// Enter, opens a <see cref="ListPickerPopup"/> under the row with every option. Short lists use the arrows of a
    /// <see cref="StepperControl"/> instead.
    /// </summary>
    public sealed class ListPickerControl : Selectable, ISubmitHandler, IPointerClickHandler
    {
        [SerializeField] private TMP_Text valueText;
        [Tooltip("The list this control opens (one shared popup per screen).")]
        [SerializeField] private ListPickerPopup popup;
        [Tooltip("The glow shown while the mouse is over the control or it is selected.")]
        [SerializeField] private GameObject focusFrame;

        private readonly List<string> options = new();
        private int index;

        /// <summary>The player picked another option (not raised by <see cref="SetValueWithoutNotify"/>).</summary>
        public event Action<int> Changed;

        public int Index => index;
        public int OptionCount => options.Count;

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

        /// <summary>Opens the list under this control.</summary>
        public void Open()
        {
            if (!IsInteractable() || options.Count == 0 || popup == null)
                return;
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(Sfx.UiClick, 0.8f);
            popup.Show(this, (RectTransform)transform, options, index, Pick);
        }

        /// <summary>Chooses option <paramref name="chosen"/> as if the player had clicked it in the list.</summary>
        public void Pick(int chosen)
        {
            if (options.Count == 0)
                return;
            chosen = Mathf.Clamp(chosen, 0, options.Count - 1);
            if (chosen == index)
                return;
            index = chosen;
            valueText.text = options[index];
            Changed?.Invoke(index);
        }

        public void OnPointerClick(PointerEventData eventData)
        {
            if (eventData.button == PointerEventData.InputButton.Left)
                Open();
        }

        public void OnSubmit(BaseEventData eventData) => Open();

        protected override void OnDisable()
        {
            base.OnDisable();
            if (popup != null)
                popup.CloseIfOpenFor(this);
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (focusFrame != null)
                focusFrame.SetActive(state == SelectionState.Highlighted || state == SelectionState.Selected || state == SelectionState.Pressed);
        }
    }
}
