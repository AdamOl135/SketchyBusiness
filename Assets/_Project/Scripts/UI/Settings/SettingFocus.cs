using System;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// On a setting's control: when the mouse points at it or the controller selects it, the screen shows the setting's help line, and
    /// when it was selected with the controller its row is scrolled into view.
    /// </summary>
    public sealed class SettingFocus : MonoBehaviour, IPointerEnterHandler, ISelectHandler
    {
        [Tooltip("Localization key of the one-line help.")]
        [SerializeField] private string helpKey;
        [Tooltip("The row that is scrolled into view (the control's parent when empty).")]
        [SerializeField] private RectTransform row;

        /// <summary>Raised with the help key when this setting is pointed at or selected.</summary>
        public static event Action<string> Focused;

        public void Configure(string key, RectTransform rowRect)
        {
            helpKey = key;
            row = rowRect;
        }

        public void OnPointerEnter(PointerEventData eventData) => Focused?.Invoke(helpKey);

        public void OnSelect(BaseEventData eventData)
        {
            Focused?.Invoke(helpKey);
            ScrollIntoView(row != null ? row : (RectTransform)transform.parent);
        }

        /// <summary>Scrolls the nearest scroll view just far enough that <paramref name="target"/> is fully visible.</summary>
        public static void ScrollIntoView(RectTransform target)
        {
            ScrollRect scroll = target.GetComponentInParent<ScrollRect>();
            if (scroll == null || scroll.content == null || scroll.viewport == null)
                return;

            var corners = new Vector3[4];
            target.GetWorldCorners(corners);
            Vector3 bottom = scroll.viewport.InverseTransformPoint(corners[0]);
            Vector3 top = scroll.viewport.InverseTransformPoint(corners[1]);
            float viewHeight = scroll.viewport.rect.height;
            float contentHeight = scroll.content.rect.height;
            if (contentHeight <= viewHeight)
                return;

            float below = scroll.viewport.rect.yMin - bottom.y;
            float above = top.y - scroll.viewport.rect.yMax;
            float move = below > 0f ? -below : above > 0f ? above : 0f;
            if (Mathf.Approximately(move, 0f))
                return;

            // Positive move = the content must go down on screen (scroll up).
            scroll.verticalNormalizedPosition = Mathf.Clamp01(scroll.verticalNormalizedPosition + move / (contentHeight - viewHeight));
        }
    }
}
