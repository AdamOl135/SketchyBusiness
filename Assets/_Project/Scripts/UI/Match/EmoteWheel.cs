using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// The emote wheel: hold the emote key (or D-pad up), move the mouse or the right stick towards an icon, release to play it.
    /// While it is open the camera does not turn (the look input picks the slot instead). Releasing with nothing picked, or
    /// starting to type, cancels.
    /// </summary>
    public sealed class EmoteWheel : MonoBehaviour
    {
        [SerializeField] private EmoteController controller;
        [SerializeField] private InputActionReference emoteAction;
        [SerializeField] private InputActionReference lookAction;
        [SerializeField] private GameObject root;
        [Tooltip("One slot per EmoteKind in wheel order (top first, then clockwise).")]
        [SerializeField] private RectTransform[] slots;
        [SerializeField] private RectTransform pointerDot;
        [SerializeField] private TMP_Text label;
        [Tooltip("How far the mouse has to travel (screen pixels) to reach the edge of the wheel.")]
        [SerializeField] private float mouseRadius = 110f;
        [Tooltip("Fraction of the radius inside which nothing is picked.")]
        [SerializeField] private float deadZone = 0.35f;
        [SerializeField] private float hoveredScale = 1.3f;
        [Tooltip("How far (reference pixels) the pointer dot moves at full reach.")]
        [SerializeField] private float dotRadius = 90f;

        private Vector2 pointer;
        private int hovered = -1;
        private bool open;

        private void OnEnable()
        {
            emoteAction.action.Enable();
            lookAction.action.Enable();
            root.SetActive(false);
        }

        private void OnDisable() => Close();

        private void Update()
        {
            if (!open)
            {
                if (emoteAction.action.WasPressedThisFrame() && controller.IsSpawned && !TextInputFocus.GameplayPaused)
                    Open();
                return;
            }

            if (TextInputFocus.GameplayPaused)
            {
                Close();
                return;
            }

            if (!emoteAction.action.IsPressed())
            {
                if (hovered >= 0)
                    controller.Request((EmoteKind)hovered);
                Close();
                return;
            }

            ReadPointer();
            Refresh();
        }

        private void Open()
        {
            open = true;
            pointer = Vector2.zero;
            hovered = -1;
            CursorPolicy.LookSuppressed = true;
            root.SetActive(true);
            Refresh();
        }

        private void Close()
        {
            if (!open && !CursorPolicy.LookSuppressed)
                return;

            open = false;
            hovered = -1;
            CursorPolicy.LookSuppressed = false;
            if (root != null)
                root.SetActive(false);
        }

        private void ReadPointer()
        {
            Vector2 look = lookAction.action.ReadValue<Vector2>();
            if (lookAction.action.activeControl?.device is Gamepad)
                pointer = look * mouseRadius; // The stick's position is the pointer.
            else
                pointer = Vector2.ClampMagnitude(pointer + look, mouseRadius);

            hovered = pointer.magnitude >= mouseRadius * deadZone ? SlotAt(pointer) : -1;
        }

        /// <summary>The slot a pointer direction points at: slot 0 is straight up, the rest follow clockwise.</summary>
        public static int SlotAt(Vector2 direction)
        {
            float degrees = Mathf.Atan2(direction.x, direction.y) * Mathf.Rad2Deg;
            float step = 360f / Emotes.Count;
            return Mathf.RoundToInt(Mathf.Repeat(degrees, 360f) / step) % Emotes.Count;
        }

        private void Refresh()
        {
            for (int i = 0; i < slots.Length; i++)
                slots[i].localScale = Vector3.one * (i == hovered ? hoveredScale : 1f);

            if (pointerDot != null)
                pointerDot.anchoredPosition = pointer / Mathf.Max(1f, mouseRadius) * dotRadius;

            if (label != null)
                label.text = hovered >= 0 ? EmoteName((EmoteKind)hovered) : string.Empty;
        }

        public static string EmoteName(EmoteKind kind) => Loc.Get("Emote" + kind);
    }
}
