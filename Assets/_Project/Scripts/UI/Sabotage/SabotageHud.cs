using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using TMPro;
using UnityEngine;

namespace Scrubble.UI
{
    /// <summary>
    /// Sabotage HUD for the local player: crosshair while aiming, remaining throws and cooldown while a saboteur
    /// (or carried pickups otherwise), the pick-up prompt, and short feedback when a throw isn't possible.
    /// </summary>
    public sealed class SabotageHud : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private ThrowAim aim;
        [SerializeField] private PickupInput pickups;
        [SerializeField] private GameObject crosshair;
        [SerializeField] private ItemSelection items;
        [SerializeField] private GameObject ammoPanel;
        [SerializeField] private TMP_Text statusText;
        [SerializeField] private GameObject pickupPrompt;
        [SerializeField] private TMP_Text pickupText;
        [SerializeField] private TMP_Text feedbackText;
        [SerializeField] private float feedbackSeconds = 1.5f;

        private float feedbackRemaining;

        private void OnEnable()
        {
            aim.Blocked += ShowBlocked;
            sabotage.ThrowDenied += HandleDenied;
        }

        private void OnDisable()
        {
            aim.Blocked -= ShowBlocked;
            sabotage.ThrowDenied -= HandleDenied;
        }

        private void Update()
        {
            crosshair.SetActive(aim.ShowCrosshair);

            SabotageAmmo ammo = sabotage.LocalAmmo;
            bool inMatch = state.IsActive && state.Phase != MatchPhase.Lobby && state.Phase != MatchPhase.GameOver;
            bool carrying = inMatch && sabotage.Enabled && ammo.HeldKind.HasValue;
            // The drawer's toolbar sits where the item bar would float over the colours.
            bool drawing = state.IsActive && (state.Phase == MatchPhase.ChoosingWord || state.Phase == MatchPhase.Drawing) && state.Drawer == sabotage.LocalPlayerId;
            ammoPanel.SetActive((aim.CanAim || carrying) && !drawing);
            if (aim.CanAim)
            {
                bool bat = items.Selected == SabotageItem.Bat;
                double cooldownEnds = bat ? ammo.BatCooldownEndsAt : ammo.CooldownEndsAt;
                float cooldown = (float)(cooldownEnds - sabotage.ServerTime);
                if (ammo.Carrying)
                    statusText.text = InputPrompts.Pick(MatchText.CarryingHint, MatchText.CarryingHintGamepad);
                else if (ammo.SerumActive)
                    statusText.text = InputPrompts.Pick(MatchText.SerumActiveHint, MatchText.SerumActiveHintGamepad);
                else if (cooldown > 0f && items.Selected != SabotageItem.Serum)
                    statusText.text = MatchText.NextThrowIn(cooldown);
                else
                    statusText.text = items.Selected switch
                    {
                        SabotageItem.Bat => InputPrompts.Pick(MatchText.SwingHint, MatchText.SwingHintGamepad),
                        SabotageItem.Needle => InputPrompts.Pick(MatchText.NeedleHint, MatchText.NeedleHintGamepad),
                        SabotageItem.Chainsaw => InputPrompts.Pick(MatchText.ChainsawHint, MatchText.ChainsawHintGamepad),
                        SabotageItem.Serum => InputPrompts.Pick(MatchText.SerumHint, MatchText.SerumHintGamepad),
                        _ => InputPrompts.Pick(MatchText.ThrowHint, MatchText.ThrowHintGamepad)
                    };
            }
            else if (carrying)
            {
                statusText.text = MatchText.CarryHint;
            }

            bool nearPickup = pickups.NearestSlot >= 0;
            pickupPrompt.SetActive(nearPickup);
            if (nearPickup)
                pickupText.text = pickups.NeedsGuess ? MatchText.GuessToPickUp
                    : pickups.HandsFull ? MatchText.HandsFull
                    : MatchText.PickUpPromptFor(pickups.NearestVariant);

            if (feedbackRemaining > 0f)
            {
                feedbackRemaining -= Time.deltaTime;
                feedbackText.gameObject.SetActive(feedbackRemaining > 0f);
            }
        }

        private void HandleDenied(ushort requestId, SabotageDenial denial, SabotageKind kind) => ShowBlocked(denial, kind);

        private void ShowBlocked(SabotageDenial denial, SabotageKind kind)
        {
            string message = MatchText.ThrowBlocked(denial, kind);
            if (string.IsNullOrEmpty(message))
                return;
            feedbackText.text = message;
            feedbackText.gameObject.SetActive(true);
            feedbackRemaining = feedbackSeconds;
        }
    }
}
