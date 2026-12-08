using System.Collections.Generic;
using Scrubble.Core;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>Marks the player as typing while this input field has focus, so gameplay hotkeys pause.</summary>
    [RequireComponent(typeof(TMP_InputField))]
    public sealed class TypingFocusTracker : MonoBehaviour
    {
        private static readonly HashSet<TypingFocusTracker> focused = new();

        private TMP_InputField field;

        private void Awake()
        {
            field = GetComponent<TMP_InputField>();
            field.onSelect.AddListener(HandleSelect);
            field.onDeselect.AddListener(HandleDeselect);
        }

        private void OnDisable()
        {
            if (focused.Remove(this))
                TextInputFocus.IsTyping = focused.Count > 0;
        }

        private void OnDestroy()
        {
            if (focused.Remove(this))
                TextInputFocus.IsTyping = focused.Count > 0;
            if (field != null)
            {
                field.onSelect.RemoveListener(HandleSelect);
                field.onDeselect.RemoveListener(HandleDeselect);
            }
        }

        private void HandleSelect(string _)
        {
            focused.Add(this);
            TextInputFocus.IsTyping = true;
        }

        private void HandleDeselect(string _)
        {
            focused.Remove(this);
            TextInputFocus.IsTyping = focused.Count > 0;
        }
    }
}
