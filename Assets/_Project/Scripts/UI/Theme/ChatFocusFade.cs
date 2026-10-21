using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Keeps the gameplay chat see-through so the theater shows behind it, and fades it in while the player types
    /// (or points at it to scroll).
    /// </summary>
    public sealed class ChatFocusFade : MonoBehaviour
    {
        [SerializeField] private UiTheme theme;
        [SerializeField] private Image background;
        [SerializeField] private TMP_InputField input;
        [SerializeField] private float fadeSpeed = 8f;

        private RectTransform rect;

        private void Awake()
        {
            rect = (RectTransform)transform;
        }

        private void Update()
        {
            bool active = input.isFocused || RectTransformUtility.RectangleContainsScreenPoint(rect, UnityEngine.InputSystem.Pointer.current?.position.ReadValue() ?? Vector2.negativeInfinity, null);
            Color target = theme.Get(active ? ThemeColor.HudPanel : ThemeColor.HudPanelIdle);
            background.color = Color.Lerp(background.color, target, 1f - Mathf.Exp(-fadeSpeed * Time.unscaledDeltaTime));
        }
    }
}
