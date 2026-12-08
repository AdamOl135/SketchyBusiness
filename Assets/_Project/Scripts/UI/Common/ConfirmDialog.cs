using System;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>Simple modal yes/cancel prompt. Esc cancels it without letting other dialogs react to the same key press.</summary>
    public sealed class ConfirmDialog : MonoBehaviour
    {
        private static int closedFrame = -1;

        public static bool IsOpen { get; private set; }
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;

        [SerializeField] private GameObject root;
        [SerializeField] private TMP_Text message;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button cancelButton;

        private Action onConfirm;

        private void Awake()
        {
            confirmButton.onClick.AddListener(Confirm);
            cancelButton.onClick.AddListener(Hide);
            root.SetActive(false);
        }

        private void OnDisable()
        {
            if (root != null && root.activeSelf)
                IsOpen = false;
        }

        private void Update()
        {
            if (!root.activeSelf)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Hide();
        }

        public void Show(string text, Action confirmAction)
        {
            message.text = text;
            onConfirm = confirmAction;
            root.SetActive(true);
            IsOpen = true;
        }

        public void Hide()
        {
            if (root.activeSelf)
                closedFrame = Time.frameCount;
            root.SetActive(false);
            IsOpen = false;
            onConfirm = null;
        }

        private void Confirm()
        {
            Action action = onConfirm;
            Hide();
            action?.Invoke();
        }
    }
}
