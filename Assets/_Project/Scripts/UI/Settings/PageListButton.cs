using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A line in the Settings screen's page list. The open page is a solid accent box with dark text; the others are plain text that gets
    /// a faint box while the mouse is over them or the controller has selected them.
    /// </summary>
    public sealed class PageListButton : Button
    {
        [SerializeField] private Image box;
        [SerializeField] private TMP_Text label;
        [SerializeField] private SettingsStyle style;

        private bool current;
        private SelectionState lastState;

        /// <summary>Marks this line as the open page.</summary>
        public void SetCurrent(bool value)
        {
            current = value;
            Refresh();
        }

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            lastState = state;
            Refresh();
        }

        private void Refresh()
        {
            if (box == null || label == null || style == null)
                return;

            bool pointed = lastState == SelectionState.Highlighted || lastState == SelectionState.Selected || lastState == SelectionState.Pressed;
            Color accent = style.accent;
            accent.a = current ? 1f : pointed ? 0.35f : 0f;
            box.color = accent;
            label.color = current ? style.onAccent : style.text;
        }
    }
}
