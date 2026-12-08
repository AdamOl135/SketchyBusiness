using System.Collections.Generic;
using Scrubble.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A panel the gamepad can drive (dialog, lobby, word choice, main menu). While active it registers with the
    /// <see cref="GamepadNavigator"/>, which focuses the highest-priority one. Modal panels take focus as soon as they
    /// open; others (the lobby) are entered with Start and left with B.
    /// </summary>
    public sealed class FocusRoot : MonoBehaviour
    {
        private static readonly List<FocusRoot> active = new();

        [Tooltip("Selected first when the panel gets focus (else its first interactable control).")]
        [SerializeField] private Selectable firstSelected;
        [Tooltip("Pressed by the gamepad's B button (optional).")]
        [SerializeField] private Button cancelButton;
        [Tooltip("Higher wins when several panels are open.")]
        [SerializeField] private int priority;
        [Tooltip("Takes focus immediately and pauses gameplay controls while open.")]
        [SerializeField] private bool modal = true;

        public static IReadOnlyList<FocusRoot> Active => active;
        public static bool AnyModalOpen => TextInputFocus.ModalOpen;
        public int Priority => priority;
        public bool Modal => modal;
        public Button CancelButton => cancelButton;

        public void Configure(Selectable first, Button cancel, int focusPriority, bool isModal)
        {
            firstSelected = first;
            cancelButton = cancel;
            priority = focusPriority;
            modal = isModal;
            RefreshModal();
        }

        /// <summary>Switches whether this active panel behaves as a modal dialog (e.g. WordChoice is modal for the drawer only).</summary>
        public void SetModal(bool isModal)
        {
            if (modal == isModal)
                return;
            modal = isModal;
            RefreshModal();
        }

        /// <summary>What to select when this panel gets focus.</summary>
        public Selectable FirstSelectable()
        {
            // IsInteractable also respects CanvasGroups (e.g. the drawing toolbar while someone else draws).
            if (firstSelected != null && firstSelected.isActiveAndEnabled && firstSelected.IsInteractable())
                return firstSelected;
            foreach (Selectable candidate in GetComponentsInChildren<Selectable>())
            {
                if (candidate.isActiveAndEnabled && candidate.IsInteractable())
                    return candidate;
            }
            return null;
        }

        private void OnEnable()
        {
            if (!active.Contains(this))
                active.Add(this);
            RefreshModal();
        }

        private void OnDisable()
        {
            active.Remove(this);
            RefreshModal();
        }

        private static void RefreshModal()
        {
            for (int i = 0; i < active.Count; i++)
            {
                if (active[i].modal)
                {
                    TextInputFocus.ModalOpen = true;
                    return;
                }
            }
            TextInputFocus.ModalOpen = false;
        }
    }
}
