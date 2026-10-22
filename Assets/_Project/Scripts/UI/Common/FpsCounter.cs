using Scrubble.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A small frames-per-second readout in the top-right corner, just under the top bar (which holds Settings and Leave), on its
    /// own overlay canvas so it shows in the menu and in matches alike. Averaged over a short window so the number is readable.
    /// Settings > Display > Show FPS counter turns it off.
    /// </summary>
    public sealed class FpsCounter : MonoBehaviour
    {
        [SerializeField] private float averagingSeconds = 0.5f;
        [SerializeField] private float fontSize = 22f;
        [Tooltip("Distance from the top-right corner in reference pixels; the default clears the in-game top bar (12 + 56) and its margin.")]
        [SerializeField] private Vector2 cornerOffset = new(16f, 76f);
        [SerializeField] private int sortingOrder = 500;

        private TMP_Text label;
        private GameObject canvasObject;
        private float windowStart;
        private int frames;

        private void Awake()
        {
            canvasObject = new GameObject("FPS Counter", typeof(RectTransform));
            canvasObject.transform.SetParent(transform, false);
            var canvas = canvasObject.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            // Sized like every other canvas (1920 x 1080 reference, Settings > UI scale), so the offset above lines up with the top bar.
            var scaler = canvasObject.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasObject.AddComponent<UiScaler>();

            var textObject = new GameObject("Text", typeof(RectTransform));
            textObject.transform.SetParent(canvasObject.transform, false);
            label = textObject.AddComponent<TextMeshProUGUI>();
            label.fontSize = fontSize;
            label.fontStyle = FontStyles.Bold;
            label.alignment = TextAlignmentOptions.TopRight;
            label.color = new Color(1f, 1f, 1f, 0.85f);
            label.raycastTarget = false;
            label.textWrappingMode = TextWrappingModes.NoWrap;
            label.outlineWidth = 0.25f;
            label.outlineColor = new Color32(0, 0, 0, 220);

            var rect = label.rectTransform;
            rect.anchorMin = rect.anchorMax = rect.pivot = Vector2.one;
            rect.sizeDelta = new Vector2(200f, 40f);
            rect.anchoredPosition = new Vector2(-cornerOffset.x, -cornerOffset.y);
        }

        private void OnEnable()
        {
            PlayerSettingsStore.Changed += Apply;
            Apply();
        }

        private void OnDisable() => PlayerSettingsStore.Changed -= Apply;

        private void Apply()
        {
            canvasObject.SetActive(PlayerSettingsStore.Current.ShowFps);
            windowStart = Time.unscaledTime;
            frames = 0;
        }

        private void Update()
        {
            frames++;
            float elapsed = Time.unscaledTime - windowStart;
            if (elapsed < averagingSeconds)
                return;

            label.text = $"{frames / elapsed:0} FPS";
            windowStart = Time.unscaledTime;
            frames = 0;
        }
    }
}
