using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>Simple modal yes/cancel prompt.</summary>
    public sealed class ConfirmDialog : MonoBehaviour
    {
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

        public void Show(string text, Action confirmAction)
        {
            message.text = text;
            onConfirm = confirmAction;
            root.SetActive(true);
        }

        public void Hide()
        {
            root.SetActive(false);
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
