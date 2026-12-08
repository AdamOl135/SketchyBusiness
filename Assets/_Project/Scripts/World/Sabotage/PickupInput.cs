using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Scrubble.World
{
    /// <summary>
    /// Local pickups: finds the nearest available pickup within reach of our avatar (never for the drawer at work)
    /// and asks the host for it when Pick up (E / X) is pressed. Coins are not asked for: walking over one collects it
    /// (once we have guessed the word). Plays a blip when our carried count goes up.
    /// </summary>
    public sealed class PickupInput : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private InputActionReference pickUpAction;

        private const float MaxVerticalReach = 2f;

        private int lastCarried;
        private float nextCoinRequest;

        /// <summary>The prop shown by the pickup in reach (see <see cref="PickupVariants"/>).</summary>
        public byte NearestVariant { get; private set; }

        /// <summary>Slot of the pickup in reach, or -1.</summary>
        public int NearestSlot { get; private set; } = -1;

        /// <summary>A pickup is in reach but the single slot is taken by something else (or is at its limit).</summary>
        public bool HandsFull { get; private set; }

        /// <summary>A pickup is in reach but we have not guessed the word yet (pickups are for players who have).</summary>
        public bool NeedsGuess { get; private set; }

        private void OnEnable()
        {
            pickUpAction.action.Enable();
            sabotage.LocalAmmoChanged += HandleAmmoChanged;
        }

        private void OnDisable()
        {
            sabotage.LocalAmmoChanged -= HandleAmmoChanged;
        }

        private void Update()
        {
            NearestSlot = FindNearest();
            CollectCoins();
            NearestVariant = NearestSlot >= 0 ? sabotage.GetPickup(NearestSlot).Variant : (byte)0;
            NeedsGuess = NearestSlot >= 0 && !(roster.TryGet(sabotage.LocalPlayerId, out RosterEntry entry) && entry.Saboteur);
            HandsFull = NearestSlot >= 0 && !NeedsGuess && IsFull(PickupVariants.KindOf(NearestVariant));

            PlayerAvatar local = PlayerAvatar.Local;
            bool canAct = local != null && !TextInputFocus.GameplayPaused && !local.Motor.IsTumbling && !local.Motor.IsCarried && !local.Motor.IsLaunched;
            bool pressed = canAct && pickUpAction.action.WasPressedThisFrame();
            SabotageAmmo ammo = sabotage.LocalAmmo;
            if (pressed && ammo.Carrying)
            {
                sabotage.RequestPutDown(); // E while holding a player puts them down.
                return;
            }
            if (pressed && ammo.SerumActive && PlayerInReach())
            {
                sabotage.RequestGrab(); // With the serum active, E near a player lifts them.
                return;
            }

            if (NearestSlot >= 0 && !NeedsGuess && !HandsFull && pressed)
                sabotage.RequestPickUp(NearestSlot);
        }

        /// <summary>Another player is within grabbing reach of our avatar (the host decides who exactly).</summary>
        public bool PlayerInReach()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            if (local == null)
                return false;

            float reach = sabotage.Config.GrabReach;
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                if (avatar == local || !avatar.PlayerId.IsValid)
                    continue;
                Vector3 offset = avatar.transform.position - local.transform.position;
                if (Mathf.Abs(offset.y) > MaxVerticalReach)
                    continue;
                offset.y = 0f;
                if (offset.sqrMagnitude <= reach * reach)
                    return true;
            }
            return false;
        }

        /// <summary>Can't take this kind of pickup right now: the slot holds something else, it is at the carry limit, or someone (maybe us) already has the bat.</summary>
        private bool IsFull(PickupKind kind)
        {
            SabotageAmmo ammo = sabotage.LocalAmmo;
            if (ammo.HeldKind.HasValue && ammo.HeldKind.Value != kind)
                return true;
            SabotageRules rules = sabotage.Config.Rules;
            return kind switch
            {
                PickupKind.Poop => ammo.CarriedPoop >= rules.MaxCarriedPoop,
                PickupKind.Bat => sabotage.BatHolder.IsValid,
                PickupKind.ShakeBomb => ammo.CarriedBombs >= rules.MaxCarriedBombs,
                PickupKind.Needle => ammo.Needles >= rules.MaxCarriedNeedles,
                PickupKind.Serum => ammo.Serum >= rules.MaxSerum,
                PickupKind.NeckBomb => ammo.NeckBombs >= rules.MaxCarriedNeckBombs,
                PickupKind.Potion => ammo.Potions >= rules.MaxCarriedPotions,
                PickupKind.Chainsaw => ammo.HasChainsaw,
                _ => ammo.Carried >= rules.MaxCarried
            };
        }

        /// <summary>Walking over a coin picks it up (only after guessing the word; the host checks that too).</summary>
        private void CollectCoins()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            if (local == null || !sabotage.IsSpawned || !sabotage.Enabled || Time.time < nextCoinRequest)
                return;
            if (local.Motor.IsTumbling || local.Motor.IsCarried || local.Motor.IsLaunched)
                return;
            if (!(roster.TryGet(sabotage.LocalPlayerId, out RosterEntry entry) && entry.Saboteur))
                return;

            float reach = sabotage.Config.PickupRadius;
            Vector3 position = local.transform.position;
            for (int slot = sabotage.Config.FirstCoinSlot; slot < sabotage.Config.BatSlot && slot < sabotage.PickupCount; slot++)
            {
                PickupState pickup = sabotage.GetPickup(slot);
                if (!pickup.Available)
                    continue;

                Vector3 offset = pickup.Position - position;
                if (Mathf.Abs(offset.y) > MaxVerticalReach)
                    continue;
                offset.y = 0f;
                if (offset.sqrMagnitude <= reach * reach)
                {
                    sabotage.RequestPickUp(slot);
                    nextCoinRequest = Time.time + 0.25f;
                    return;
                }
            }
        }

        private int FindNearest()
        {
            PlayerAvatar local = PlayerAvatar.Local;
            if (local == null || !sabotage.IsSpawned || !sabotage.Enabled)
                return -1;
            if (local.Motor.IsTumbling || local.Motor.IsCarried || local.Motor.IsLaunched)
                return -1;
            if (state.Phase == MatchPhase.Drawing && state.Drawer == sabotage.LocalPlayerId)
                return -1;

            float reach = sabotage.Config.PickupRadius;
            float best = reach * reach;
            int nearest = -1;
            Vector3 position = local.transform.position;
            for (int slot = 0; slot < sabotage.PickupCount; slot++)
            {
                PickupState pickup = sabotage.GetPickup(slot);
                if (!pickup.Available || pickup.Variant == PickupVariants.Coin)
                    continue;

                Vector3 offset = pickup.Position - position;
                if (Mathf.Abs(offset.y) > MaxVerticalReach)
                    continue;
                offset.y = 0f;
                if (offset.sqrMagnitude <= best)
                {
                    best = offset.sqrMagnitude;
                    nearest = slot;
                }
            }
            return nearest;
        }

        private void HandleAmmoChanged()
        {
            SabotageAmmo ammo = sabotage.LocalAmmo;
            int carried = ammo.Carried + ammo.CarriedPoop + ammo.CarriedBombs + ammo.Needles + ammo.Serum + ammo.NeckBombs + ammo.Potions + (ammo.HasBat ? 1 : 0) + (ammo.HasChainsaw ? 1 : 0);
            if (carried > lastCarried && SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(Sfx.PickUp, 0.8f);
            lastCarried = carried;
        }
    }
}
