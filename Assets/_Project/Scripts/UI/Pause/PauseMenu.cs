using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The in-game pause menu (Esc / Start): Resume, Settings and Leave. The match keeps running (it is multiplayer);
    /// opening the menu only frees the cursor and takes the gamepad's focus. Opened and closed by
    /// <see cref="CursorController"/>, which also owns the cursor rules.
    /// </summary>
    public sealed class PauseMenu : MonoBehaviour
    {
        [SerializeField] private GameObject root;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button leaveButton;
        [SerializeField] private SettingsPanel settings;
        [SerializeField] private MatchHud hud;

        public bool IsOpen => root.activeSelf;

        private void Start()
        {
            root.SetActive(false);
            resumeButton.onClick.AddListener(Close);
            settingsButton.onClick.AddListener(settings.Open);
            leaveButton.onClick.AddListener(() =>
            {
                Close();
                hud.RequestLeave();
            });
        }

        public void Open() => root.SetActive(true);

        public void Close() => root.SetActive(false);

        public void Toggle()
        {
            if (IsOpen)
                Close();
            else
                Open();
        }
    }
}
