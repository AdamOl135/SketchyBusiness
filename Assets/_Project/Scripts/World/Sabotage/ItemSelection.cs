using System;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.World
{
    /// <summary>The saboteur's items, in the order of the number keys 1-4.</summary>
    public enum SabotageItem
    {
        Tomato = 0,
        Poop = 1,
        ShakeBomb = 2,
        Bat = 3
    }

    /// <summary>
    /// Which item the local saboteur has in hand: keys 1-4 pick one directly, Q (gamepad RB / LB) cycles. Picking up the
    /// bat selects it; when the bat is gone the selection falls back to tomatoes.
    /// </summary>
    public sealed class ItemSelection : MonoBehaviour
    {
        public const int ItemCount = 4;

        [SerializeField] private SabotageController sabotage;
        [SerializeField] private InputActionReference item1Action;
        [SerializeField] private InputActionReference item2Action;
        [SerializeField] private InputActionReference item3Action;
        [SerializeField] private InputActionReference item4Action;
        [SerializeField] private InputActionReference nextAction;
        [SerializeField] private InputActionReference previousAction;

        private bool hadBat;

        public SabotageItem Selected { get; private set; }

        public event Action Changed;

        private void OnEnable()
        {
            foreach (InputActionReference action in new[] { item1Action, item2Action, item3Action, item4Action, nextAction, previousAction })
                action.action.Enable();
            sabotage.LocalAmmoChanged += HandleAmmoChanged;
        }

        private void OnDisable()
        {
            sabotage.LocalAmmoChanged -= HandleAmmoChanged;
        }

        /// <summary>The thrown kind for a non-bat item.</summary>
        public static SabotageKind KindOf(SabotageItem item) => item switch
        {
            SabotageItem.Poop => SabotageKind.Poop,
            SabotageItem.ShakeBomb => SabotageKind.ShakeBomb,
            SabotageItem.Bat => SabotageKind.Bat,
            _ => SabotageKind.Tomato
        };

        /// <summary>How many of <paramref name="item"/> the player has (the bat counts its hits left).</summary>
        public static int CountOf(SabotageAmmo ammo, SabotageItem item) => item switch
        {
            SabotageItem.Poop => ammo.TotalPoop,
            SabotageItem.ShakeBomb => ammo.ShakeBombs,
            SabotageItem.Bat => ammo.BatHitsLeft,
            _ => ammo.TotalTomatoes
        };

        public void Select(SabotageItem item)
        {
            if (Selected == item)
                return;
            Selected = item;
            Changed?.Invoke();
        }

        private void Update()
        {
            if (TextInputFocus.IsTyping || !CursorPolicy.Locked)
                return;

            if (item1Action.action.WasPressedThisFrame())
                Select(SabotageItem.Tomato);
            else if (item2Action.action.WasPressedThisFrame())
                Select(SabotageItem.Poop);
            else if (item3Action.action.WasPressedThisFrame())
                Select(SabotageItem.ShakeBomb);
            else if (item4Action.action.WasPressedThisFrame())
                Select(SabotageItem.Bat);
            else if (nextAction.action.WasPressedThisFrame())
                Cycle(1);
            else if (previousAction.action.WasPressedThisFrame())
                Cycle(-1);
        }

        private void Cycle(int direction) => Select((SabotageItem)(((int)Selected + direction + ItemCount) % ItemCount));

        private void HandleAmmoChanged()
        {
            bool hasBat = sabotage.LocalAmmo.HasBat;
            if (hasBat && !hadBat)
                Select(SabotageItem.Bat);
            else if (!hasBat && Selected == SabotageItem.Bat)
                Select(SabotageItem.Tomato);
            hadBat = hasBat;
        }
    }
}
