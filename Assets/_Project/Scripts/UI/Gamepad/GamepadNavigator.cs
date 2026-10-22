using Scrubble.Core;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Gamepad menu navigation on top of the EventSystem (stick / D-pad move, A selects):
    /// keeps a control selected in the focused <see cref="FocusRoot"/>, presses its cancel button on B,
    /// lets D-pad down enter non-modal panels (the lobby) and B leave them, and pauses gameplay controls while a menu has
    /// focus. Also tracks the last-used device for <see cref="InputPrompts"/>.
    /// </summary>
    public sealed class GamepadNavigator : MonoBehaviour
    {
        [Tooltip("Stick deflection that counts as using the gamepad.")]
        [SerializeField] private float stickThreshold = 0.4f;

        private bool enteredPanel;

        private void OnDisable()
        {
            TextInputFocus.MenuFocus = false;
        }

        private void Update()
        {
            TrackDevice();

            FocusRoot top = TopRoot();
            Gamepad pad = Gamepad.current;
            if (top == null)
                enteredPanel = false;
            else if (!top.Modal && pad != null && pad.dpad.down.wasPressedThisFrame)
                enteredPanel = true; // D-pad down opens the lobby panel / toolbar for the gamepad (B leaves).

            bool focused = top != null && (top.Modal || enteredPanel);
            TextInputFocus.MenuFocus = focused && InputPrompts.UsingGamepad;

            EventSystem events = EventSystem.current;
            if (events == null)
                return;

            if (!InputPrompts.UsingGamepad)
            {
                // Mouse and keyboard don't need a selection; clearing it keeps clicked buttons from staying tinted.
                GameObject current = events.currentSelectedGameObject;
                if (current != null && !current.TryGetComponent(out TMPro.TMP_InputField _))
                    events.SetSelectedGameObject(null);
                return;
            }

            if (!focused)
            {
                // Out of the menu: A jumps instead of pressing whatever button was last selected.
                if (events.currentSelectedGameObject != null && top != null && events.currentSelectedGameObject.transform.IsChildOf(top.transform))
                    events.SetSelectedGameObject(null);
                return;
            }

            if (pad != null && pad.buttonEast.wasPressedThisFrame)
            {
                if (top.CancelButton != null && top.CancelButton.isActiveAndEnabled)
                    top.CancelButton.onClick.Invoke();
                else if (!top.Modal)
                    enteredPanel = false;
                return;
            }

            GameObject selected = events.currentSelectedGameObject;
            if (selected == null || !selected.activeInHierarchy || !selected.transform.IsChildOf(top.transform))
            {
                Selectable first = top.FirstSelectable();
                if (first != null)
                    events.SetSelectedGameObject(first.gameObject);
            }
        }

        private void TrackDevice()
        {
            Gamepad pad = Gamepad.current;
            if (pad != null && pad.wasUpdatedThisFrame && GamepadActuated(pad))
            {
                InputPrompts.UsingGamepad = true;
                return;
            }

            Mouse mouse = Mouse.current;
            Keyboard keyboard = Keyboard.current;
            bool mouseUsed = mouse != null && (mouse.delta.ReadValue().sqrMagnitude > 4f || mouse.leftButton.wasPressedThisFrame || mouse.rightButton.wasPressedThisFrame);
            bool keyboardUsed = keyboard != null && keyboard.anyKey.wasPressedThisFrame;
            if (mouseUsed || keyboardUsed)
                InputPrompts.UsingGamepad = false;
        }

        private bool GamepadActuated(Gamepad pad) =>
            pad.leftStick.ReadValue().magnitude > stickThreshold || pad.rightStick.ReadValue().magnitude > stickThreshold ||
            pad.dpad.ReadValue().sqrMagnitude > 0.5f || pad.buttonSouth.isPressed || pad.buttonEast.isPressed ||
            pad.buttonWest.isPressed || pad.buttonNorth.isPressed || pad.startButton.isPressed || pad.selectButton.isPressed ||
            pad.leftTrigger.isPressed || pad.rightTrigger.isPressed || pad.leftShoulder.isPressed || pad.rightShoulder.isPressed;

        private static FocusRoot TopRoot()
        {
            FocusRoot best = null;
            foreach (FocusRoot root in FocusRoot.Active)
            {
                if ((best == null || root.Priority >= best.Priority) && root.FirstSelectable() != null)
                    best = root;
            }
            return best;
        }
    }
}
