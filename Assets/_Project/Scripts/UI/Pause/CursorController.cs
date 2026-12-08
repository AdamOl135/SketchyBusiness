using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.UI
{
    /// <summary>
    /// Decides whether the game or the UI has the mouse, and applies it to the cursor.
    /// Locked (hidden, mouse-look and click-to-throw active) while playing; free while any of:
    /// <list type="bullet">
    /// <item>UI mode: Tab toggles it; the lobby starts in it, every other phase starts without it.</item>
    /// <item>typing in chat (Enter opens it), or a gamepad menu has focus;</item>
    /// <item>a dialog is open (pause menu, settings, customize, confirm, word choice);</item>
    /// <item>the camera is held on a pose (drawing at the podium, the game-over ceremony).</item>
    /// </list>
    /// Esc opens or closes the pause menu (unless chat or another dialog is using it).
    /// With a gamepad the cursor does not matter, so only typing, dialogs and held poses count.
    /// </summary>
    public sealed class CursorController : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private PauseMenu pauseMenu;
        [SerializeField] private InputActionReference toggleCursorAction;
        [SerializeField] private InputActionReference pauseAction;

        private bool uiMode = true;
        private bool wasTyping;
        private MatchPhase lastPhase = MatchPhase.GameOver;

        private void OnEnable()
        {
            toggleCursorAction.action.Enable();
            pauseAction.action.Enable();
        }

        private void OnDisable()
        {
            CursorPolicy.Locked = false;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        private void Update()
        {
            bool typing = TextInputFocus.IsTyping;
            bool dialogOpen = AnyModalOpen();

            if (state.IsActive && state.Phase != lastPhase)
            {
                lastPhase = state.Phase;
                uiMode = CursorPolicy.UiModeAtPhaseStart(state.Phase == MatchPhase.Lobby);
            }

            if (!typing && !wasTyping && toggleCursorAction.action.WasPressedThisFrame())
                uiMode = !uiMode;

            // Esc closes the pause menu, or opens it when nothing else wants Esc (chat closes itself on Esc; the Settings screen, opened from
            // the pause menu, closes itself and leaves the pause menu where it is).
            if (pauseAction.action.WasPressedThisFrame() && !wasTyping && !SettingsPanel.IsOpen && !SettingsPanel.ClosedThisFrame
                && !UiWindow.ClosedThisFrame && !ConfirmDialog.IsOpen && !ConfirmDialog.ClosedThisFrame
                && !ListPickerPopup.AnyOpen && !ListPickerPopup.ClosedThisFrame)
            {
                if (pauseMenu.IsOpen)
                    pauseMenu.Close();
                else if (!dialogOpen)
                    pauseMenu.Open();
                dialogOpen = AnyModalOpen();
            }
            wasTyping = typing;

            Apply(CursorPolicy.ShouldLock(uiMode, typing, dialogOpen, cameraController.IsHeld, InputPrompts.UsingGamepad));
        }

        private static bool AnyModalOpen()
        {
            foreach (FocusRoot root in FocusRoot.Active)
            {
                if (root.Modal)
                    return true;
            }
            return false;
        }

        private static void Apply(bool locked)
        {
            CursorPolicy.Locked = locked;
            CursorLockMode mode = locked ? CursorLockMode.Locked : CursorLockMode.None;
            if (Cursor.lockState != mode)
                Cursor.lockState = mode;
            if (Cursor.visible == locked)
                Cursor.visible = !locked;
        }
    }
}
