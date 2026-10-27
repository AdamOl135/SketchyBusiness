using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>A button that shows a glow behind it while the mouse is over it or the controller has selected it (the style of the Settings controls).</summary>
    public sealed class GlowButton : Button
    {
        [Tooltip("The glow shown while the mouse is over the button or it is selected.")]
        [SerializeField] private GameObject focusFrame;

        protected override void DoStateTransition(SelectionState state, bool instant)
        {
            if (focusFrame != null)
                focusFrame.SetActive(state == SelectionState.Highlighted || state == SelectionState.Selected || state == SelectionState.Pressed);
        }
    }
}
