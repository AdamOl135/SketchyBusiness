using System;
using System.Collections.Generic;
using Scrubble.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A big full-screen window in the Settings style (host, join, credits, customize, pause...). Opening shows the window's root (the dimmed
    /// background with the framed panel), closing hides it. The back button closes it, and so does Esc, but only for the window opened
    /// last, so one press never closes two windows. Screens drawn behind it can be hidden while it is open (the main menu's home screen).
    /// </summary>
    public sealed class UiWindow : MonoBehaviour
    {
        private static readonly List<UiWindow> openWindows = new();
        private static int closedFrame = -1;

        /// <summary>A window was closed earlier in this frame (so the same Esc press must not also close or open something else).</summary>
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;

        public static bool AnyOpen => openWindows.Count > 0;

        [Tooltip("The dimmed full-screen background with the window on it; switched on and off.")]
        [SerializeField] private GameObject root;
        [Tooltip("Closes the window (optional).")]
        [SerializeField] private Button backButton;
        [Tooltip("Screens drawn behind this one that are hidden while it is open.")]
        [SerializeField] private CanvasGroup[] hideWhileOpen;
        [Tooltip("Off for windows whose owner handles Esc itself (the pause menu).")]
        [SerializeField] private bool closeOnEscape = true;

        private bool isOpen;
        private bool wasTyping;

        public event Action Opened;
        public event Action Closed;

        public bool IsOpen => isOpen;
        public GameObject Root => root;

        private void Awake()
        {
            root.SetActive(false);
            if (backButton != null)
                backButton.onClick.AddListener(Close);
        }

        private void OnDisable() => openWindows.Remove(this);

        public void Open()
        {
            if (isOpen)
                return;
            isOpen = true;
            root.SetActive(true);
            ScrollToTop();
            openWindows.Add(this);
            SetBehindHidden(true);
            Opened?.Invoke();
        }

        /// <summary>Scrolls every scroll view in the window back to its top.</summary>
        public void ScrollToTop()
        {
            foreach (ScrollRect scroll in root.GetComponentsInChildren<ScrollRect>(true))
                scroll.verticalNormalizedPosition = 1f;
        }

        public void Close()
        {
            if (!isOpen)
                return;
            isOpen = false;
            root.SetActive(false);
            openWindows.Remove(this);
            SetBehindHidden(false);
            closedFrame = Time.frameCount;
            Closed?.Invoke();
        }

        private void Update()
        {
            bool typing = TextInputFocus.IsTyping;
            Keyboard keyboard = Keyboard.current;
            if (closeOnEscape && isOpen && keyboard != null && keyboard.escapeKey.wasPressedThisFrame && !typing && !wasTyping
                && openWindows.Count > 0 && openWindows[openWindows.Count - 1] == this && !ClosedThisFrame
                && !SettingsPanel.IsOpen && !SettingsPanel.ClosedThisFrame
                && !ConfirmDialog.IsOpen && !ConfirmDialog.ClosedThisFrame
                && !ListPickerPopup.AnyOpen && !ListPickerPopup.ClosedThisFrame)
                Close();
            wasTyping = typing;
        }

        private void SetBehindHidden(bool hidden)
        {
            if (hideWhileOpen == null)
                return;
            foreach (CanvasGroup group in hideWhileOpen)
            {
                if (group == null)
                    continue;
                group.alpha = hidden ? 0f : 1f;
                group.interactable = !hidden;
                group.blocksRaycasts = !hidden;
            }
        }
    }
}
