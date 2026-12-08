using Scrubble.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.Drawing
{
    /// <summary>
    /// A screen-space cursor moved with the gamepad stick, so the drawer can draw without a mouse (RT draws through
    /// the normal Draw action). Takes over as soon as the stick moves and hands back when the mouse moves. Speed grows
    /// with stick deflection, so small tilts allow precise lines.
    /// </summary>
    public sealed class GamepadCursor : MonoBehaviour
    {
        [SerializeField] private InputActionReference moveAction;
        [Tooltip("Shown at the cursor position while in use (screen-space UI).")]
        [SerializeField] private RectTransform visual;
        [Tooltip("Pixels per second at full deflection, at 1080p (scaled with the screen height).")]
        [SerializeField] private float speed = 900f;
        [SerializeField] private float deadZone = 0.15f;

        private Vector2 position;

        /// <summary>The gamepad is driving the pointer right now.</summary>
        public bool InUse { get; private set; }

        /// <summary>Cursor position in screen pixels.</summary>
        public Vector2 Position => position;

        /// <summary>Only shown while it can actually draw (the drawing input turns this on for the drawer).</summary>
        public bool Visible { get; set; }

        private void OnEnable()
        {
            moveAction.action.Enable();
            position = new Vector2(Screen.width, Screen.height) * 0.5f;
        }

        private void Update()
        {
            if (!Visible || TextInputFocus.GameplayPaused)
            {
                if (visual != null && visual.gameObject.activeSelf)
                    visual.gameObject.SetActive(false);
                return;
            }

            Vector2 stick = moveAction.action.ReadValue<Vector2>();
            if (stick.magnitude > deadZone)
            {
                InUse = true;
                float scale = Screen.height / 1080f;
                Vector2 velocity = stick * stick.magnitude * speed * scale; // Squared response for fine control.
                position += velocity * Time.unscaledDeltaTime;
                position.x = Mathf.Clamp(position.x, 0f, Screen.width);
                position.y = Mathf.Clamp(position.y, 0f, Screen.height);
            }
            else if (Mouse.current != null && Mouse.current.delta.ReadValue().sqrMagnitude > 4f)
            {
                InUse = false;
            }

            if (visual != null)
            {
                bool show = InUse && Visible;
                if (visual.gameObject.activeSelf != show)
                    visual.gameObject.SetActive(show);
                if (show)
                    visual.position = position;
            }
        }
    }
}
