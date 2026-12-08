using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The list that opens under a <see cref="ListPickerControl"/>: a scrolling panel with one button per option, the current one in the
    /// accent colour. Clicking outside it or pressing Esc / B closes it without choosing. The popup object is also the full-screen click
    /// catcher behind the list and carries the <see cref="FocusRoot"/> that hands the controller to the list while it is open.
    /// </summary>
    public sealed class ListPickerPopup : MonoBehaviour
    {
        private static readonly List<ListPickerPopup> openPopups = new();
        private static int closedFrame = -1;

        public static bool AnyOpen => openPopups.Count > 0;
        public static bool ClosedThisFrame => closedFrame == Time.frameCount;
        // Shared with the scene builder, which sizes the template item and the frame around the list with them.
        public const float ItemHeight = 52f;
        public const float ItemSpacing = 4f;
        /// <summary>Border and padding around the list, top and bottom together.</summary>
        public const float Chrome = 20f;

        private const int MaxVisibleItems = 7;
        private const float Gap = 6f;
        private const float ScreenMargin = 24f;

        private sealed class Item
        {
            public GlowButton Button;
            public Image Back;
            public TMP_Text Label;
        }

        [SerializeField] private SettingsStyle style;
        [Tooltip("The invisible full-screen button behind the list: a click outside the list closes it.")]
        [SerializeField] private Button blocker;
        [SerializeField] private RectTransform panel;
        [SerializeField] private ScrollRect scroll;
        [Tooltip("An inactive item that is copied once per option.")]
        [SerializeField] private GlowButton itemTemplate;
        [SerializeField] private FocusRoot focusRoot;

        private readonly List<Item> items = new();
        private Selectable opener;
        private Action<int> picked;
        private bool open;

        public bool IsOpen => open;

        private void Awake() => blocker.onClick.AddListener(() => Close());

        private void OnDisable()
        {
            open = false;
            openPopups.Remove(this);
        }

        private void Update()
        {
            if (!open || openPopups.Count == 0 || openPopups[openPopups.Count - 1] != this)
                return;
            Keyboard keyboard = Keyboard.current;
            if (keyboard != null && keyboard.escapeKey.wasPressedThisFrame)
                Close();
        }

        /// <summary>Opens the list under <paramref name="anchor"/> (above it when there is no room below) with <paramref name="selected"/> highlighted.</summary>
        public void Show(Selectable owner, RectTransform anchor, IReadOnlyList<string> labels, int selected, Action<int> onPicked)
        {
            if (labels.Count == 0)
                return;

            gameObject.SetActive(true);
            open = true;
            if (!openPopups.Contains(this))
                openPopups.Add(this);
            opener = owner;
            picked = onPicked;
            selected = Mathf.Clamp(selected, 0, labels.Count - 1);

            while (items.Count < labels.Count)
                items.Add(CreateItem(items.Count));
            for (int i = 0; i < items.Count; i++)
            {
                Item item = items[i];
                bool used = i < labels.Count;
                item.Button.gameObject.SetActive(used);
                if (!used)
                    continue;
                bool current = i == selected;
                item.Label.text = labels[i];
                item.Label.color = current ? style.onAccent : style.text;
                item.Back.color = current ? style.accent : i % 2 == 0 ? style.rowA : style.rowB;
            }

            Place(anchor, labels.Count);
            Canvas.ForceUpdateCanvases();
            LayoutRebuilder.ForceRebuildLayoutImmediate(scroll.content);
            scroll.verticalNormalizedPosition = 1f;
            Canvas.ForceUpdateCanvases();
            SettingFocus.ScrollIntoView((RectTransform)items[selected].Button.transform);
            focusRoot.Configure(items[selected].Button, blocker, 37, true);
        }

        /// <summary>Closes the list without choosing anything; the controller's selection goes back to the control that opened it.</summary>
        public void Close()
        {
            if (!open)
                return;
            open = false;
            openPopups.Remove(this);
            closedFrame = Time.frameCount;
            Selectable back = opener;
            opener = null;
            picked = null;
            gameObject.SetActive(false);

            if (back != null && back.isActiveAndEnabled && InputPrompts.UsingGamepad && EventSystem.current != null)
                EventSystem.current.SetSelectedGameObject(back.gameObject);
        }

        public void CloseIfOpenFor(Selectable owner)
        {
            if (open && opener == owner)
                Close();
        }

        private void Choose(int index)
        {
            Action<int> callback = picked;
            Close();
            callback?.Invoke(index);
        }

        private Item CreateItem(int index)
        {
            GlowButton button = Instantiate(itemTemplate, scroll.content);
            button.name = $"Option {index}";
            button.onClick.AddListener(() => Choose(index));
            return new Item { Button = button, Back = (Image)button.targetGraphic, Label = button.GetComponentInChildren<TMP_Text>(true) };
        }

        private void Place(RectTransform anchor, int count)
        {
            var rootRect = (RectTransform)transform;
            var corners = new Vector3[4];
            anchor.GetWorldCorners(corners);
            Vector3 bottomLeft = rootRect.InverseTransformPoint(corners[0]);
            Vector3 topRight = rootRect.InverseTransformPoint(corners[2]);

            int visible = Mathf.Min(count, MaxVisibleItems);
            float wanted = visible * ItemHeight + (visible - 1) * ItemSpacing + Chrome;
            Rect bounds = rootRect.rect;
            float below = bottomLeft.y - Gap - (bounds.yMin + ScreenMargin);
            float above = bounds.yMax - ScreenMargin - (topRight.y + Gap);
            bool openDown = wanted <= below || below >= above;

            panel.anchorMin = panel.anchorMax = new Vector2(0.5f, 0.5f);
            panel.pivot = new Vector2(0f, openDown ? 1f : 0f);
            panel.sizeDelta = new Vector2(topRight.x - bottomLeft.x, Mathf.Min(wanted, openDown ? below : above));
            panel.anchoredPosition = new Vector2(bottomLeft.x, openDown ? bottomLeft.y - Gap : topRight.y + Gap);
        }
    }
}
