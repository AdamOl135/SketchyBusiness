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
        [SerializeField] private GameObject ammoPanel;
        [SerializeField] private TMP_Text ammoText;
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
            crosshair.SetActive(aim.IsAiming);

            SabotageAmmo ammo = sabotage.LocalAmmo;
            bool inMatch = state.IsActive && state.Phase != MatchPhase.Lobby && state.Phase != MatchPhase.GameOver;
            bool carrying = inMatch && sabotage.Enabled && ammo.Carried > 0;
            ammoPanel.SetActive(aim.CanAim || carrying);
            if (aim.CanAim)
            {
                ammoText.text = MatchText.SaboteurAmmo(ammo.Tomatoes, ammo.Carried, ammo.ShakeBombs);
                float cooldown = (float)(ammo.CooldownEndsAt - sabotage.ServerTime);
                statusText.text = cooldown > 0f
                    ? MatchText.NextThrowIn(cooldown)
                    : aim.IsAiming
                        ? InputPrompts.Pick(MatchText.ThrowHint, MatchText.ThrowHintGamepad)
                        : InputPrompts.Pick(MatchText.AimHint, MatchText.AimHintGamepad);
            }
            else if (carrying)
            {
                ammoText.text = MatchText.Carrying(ammo.Carried);
                statusText.text = MatchText.CarryHint;
            }

            bool nearPickup = pickups.NearestSlot >= 0;
            pickupPrompt.SetActive(nearPickup);
            if (nearPickup)
                pickupText.text = pickups.HandsFull ? MatchText.HandsFull : InputPrompts.Pick(MatchText.PickUpPrompt, MatchText.PickUpPromptGamepad);

            if (feedbackRemaining > 0f)
            {
                feedbackRemaining -= Time.deltaTime;
                feedbackText.gameObject.SetActive(feedbackRemaining > 0f);
            }
        }

        private void HandleDenied(ushort requestId, SabotageDenial denial) => ShowBlocked(denial, SabotageKind.Tomato);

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
