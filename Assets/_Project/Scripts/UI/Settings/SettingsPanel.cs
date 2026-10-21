using Scrubble.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The player's own settings (menu and in-game): currently the Accessibility section with Screen shake.
    /// Changes save immediately to <see cref="PlayerSettingsStore"/>. The full settings menu builds on this later.
    /// </summary>
    public sealed class SettingsPanel : MonoBehaviour
    {
        [SerializeField] private Button openButton;
        [SerializeField] private GameObject root;
        [SerializeField] private Button closeButton;
        [SerializeField] private Toggle screenShakeToggle;

        private void Start()
        {
            root.SetActive(false);
            openButton.onClick.AddListener(Open);
            closeButton.onClick.AddListener(Close);
            screenShakeToggle.onValueChanged.AddListener(SetScreenShake);
        }

        public void Open()
        {
            screenShakeToggle.SetIsOnWithoutNotify(PlayerSettingsStore.Current.ScreenShake);
            root.SetActive(true);
        }

        public void Close() => root.SetActive(false);

        private static void SetScreenShake(bool enabled)
        {
            PlayerSettings settings = PlayerSettingsStore.Current.Clone();
            settings.ScreenShake = enabled;
            PlayerSettingsStore.Apply(settings);
        }
    }
}
