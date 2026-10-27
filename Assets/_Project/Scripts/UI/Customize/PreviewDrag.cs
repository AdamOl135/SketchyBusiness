using Scrubble.World;
using UnityEngine;
using UnityEngine.EventSystems;

namespace Scrubble.UI
{
    /// <summary>Put on the Customize preview picture: dragging across it with the mouse (or a finger) turns the character.</summary>
    public sealed class PreviewDrag : MonoBehaviour, IDragHandler
    {
        [SerializeField] private AvatarPreview preview;

        public void OnDrag(PointerEventData eventData) => preview.Drag(eventData.delta.x);
    }
}
