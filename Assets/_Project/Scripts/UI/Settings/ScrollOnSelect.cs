using UnityEngine;
using UnityEngine.EventSystems;

namespace Scrubble.UI
{
    /// <summary>Scrolls the nearest scroll view to this control when it is selected (a controller moving down a long list).</summary>
    public sealed class ScrollOnSelect : MonoBehaviour, ISelectHandler
    {
        public void OnSelect(BaseEventData eventData) => SettingFocus.ScrollIntoView((RectTransform)transform);
    }
}
