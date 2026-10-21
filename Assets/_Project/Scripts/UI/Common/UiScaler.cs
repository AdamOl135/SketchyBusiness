using Scrubble.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>Applies the UI scale setting to this canvas (bigger scale = smaller reference resolution).</summary>
    [RequireComponent(typeof(CanvasScaler))]
    public sealed class UiScaler : MonoBehaviour
    {
        [SerializeField] private Vector2 baseReferenceResolution = new(1920f, 1080f);

        private CanvasScaler scaler;

        private void OnEnable()
        {
            scaler = GetComponent<CanvasScaler>();
            PlayerSettingsStore.Changed += Apply;
            Apply();
        }

        private void OnDisable() => PlayerSettingsStore.Changed -= Apply;

        private void Apply() => scaler.referenceResolution = baseReferenceResolution / Mathf.Max(0.5f, PlayerSettingsStore.Current.UiScale);
    }
}
