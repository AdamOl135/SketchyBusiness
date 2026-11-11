using System;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>The kinds of item a saboteur can hold.</summary>
    public enum SabotageItem
    {
        Tomato = 0,
        Poop = 1,
        ShakeBomb = 2,
        Bat = 3,
        Needle = 4,
        Serum = 5,
        NeckBomb = 6,
        Potion = 7,
        Chainsaw = 8
    }

    /// <summary>
    /// What the local saboteur has in hand. There is a single slot, so nothing is selected by hand: <see cref="Selected"/> is simply
    /// the kind being held (tomatoes when the hands are empty, so the aim and hints have something to talk about).
    /// </summary>
    public sealed class ItemSelection : MonoBehaviour
    {
        public const int ItemCount = 9;

        [SerializeField] private SabotageController sabotage;

        public SabotageItem Selected { get; private set; }

        /// <summary>The hands are empty.</summary>
        public bool IsEmpty { get; private set; } = true;

        public event Action Changed;

        private void OnEnable()
        {
            sabotage.LocalAmmoChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            sabotage.LocalAmmoChanged -= Refresh;
        }

        /// <summary>The thrown kind for a non-bat item.</summary>
        public static SabotageKind KindOf(SabotageItem item) => item switch
        {
            SabotageItem.Poop => SabotageKind.Poop,
            SabotageItem.ShakeBomb => SabotageKind.ShakeBomb,
            SabotageItem.Bat => SabotageKind.Bat,
            SabotageItem.Needle => SabotageKind.Needle,
            SabotageItem.Serum => SabotageKind.Serum,
            SabotageItem.NeckBomb => SabotageKind.NeckBomb,
            SabotageItem.Potion => SabotageKind.Potion,
            SabotageItem.Chainsaw => SabotageKind.Chainsaw,
            _ => SabotageKind.Tomato
        };

        /// <summary>How many of <paramref name="item"/> the player has (the bat counts its hits left, the chainsaw its chops of fuel).</summary>
        public static int CountOf(SabotageAmmo ammo, SabotageItem item) => item switch
        {
            SabotageItem.Poop => ammo.TotalPoop,
            SabotageItem.ShakeBomb => ammo.TotalBombs,
            SabotageItem.Bat => ammo.BatHitsLeft,
            SabotageItem.Needle => ammo.Needles,
            SabotageItem.Serum => ammo.Serum,
            SabotageItem.NeckBomb => ammo.NeckBombs,
            SabotageItem.Potion => ammo.Potions,
            SabotageItem.Chainsaw => ammo.Chainsaw,
            _ => ammo.TotalTomatoes
        };

        /// <summary>The held kind as an item, or null with empty hands.</summary>
        public static SabotageItem? ItemOf(PickupKind? held) => held switch
        {
            PickupKind.Poop => SabotageItem.Poop,
            PickupKind.ShakeBomb => SabotageItem.ShakeBomb,
            PickupKind.Bat => SabotageItem.Bat,
            PickupKind.Needle => SabotageItem.Needle,
            PickupKind.Serum => SabotageItem.Serum,
            PickupKind.NeckBomb => SabotageItem.NeckBomb,
            PickupKind.Potion => SabotageItem.Potion,
            PickupKind.Chainsaw => SabotageItem.Chainsaw,
            PickupKind.Tomato => SabotageItem.Tomato,
            _ => null
        };

        private void Refresh()
        {
            SabotageItem? held = ItemOf(sabotage.LocalAmmo.HeldKind);
            SabotageItem next = held ?? SabotageItem.Tomato;
            bool empty = !held.HasValue;
            if (next == Selected && empty == IsEmpty)
                return;

            Selected = next;
            IsEmpty = empty;
            Changed?.Invoke();
        }
    }
}
