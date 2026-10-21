using Scrubble.Core;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>Marks the player as typing while this input field has focus, so gameplay hotkeys pause.</summary>
    [RequireComponent(typeof(TMP_InputField))]
    public sealed class TypingFocusTracker : MonoBehaviour
    {
        private TMP_InputField field;

        private void Awake()
        {
            field = GetComponent<TMP_InputField>();
            field.onSelect.AddListener(HandleSelect);
            field.onDeselect.AddListener(HandleDeselect);
        }

        private void OnDisable()
        {
            TextInputFocus.IsTyping = false;
        }

        private void OnDestroy()
        {
            field.onSelect.RemoveListener(HandleSelect);
            field.onDeselect.RemoveListener(HandleDeselect);
        }

        private void HandleSelect(string _) => TextInputFocus.IsTyping = true;

        private void HandleDeselect(string _) => TextInputFocus.IsTyping = false;
    }
}
