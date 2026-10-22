using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The serum's visible side, on every machine: big arms while the serum is active, arms overhead for whoever holds a
    /// player, the held player lying flat on top. The held player's own machine moves their avatar to the carrier's hands (movement is
    /// owner-authoritative) and launches them when they are thrown. Also plays the needle jab for other players.
    /// </summary>
    public sealed class CarryVisuals : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;

        // Players just released or thrown: ignore a stale carry entry for a moment (the list and the message can arrive in either order).
        private readonly Dictionary<PlayerId, float> released = new();

        private void OnEnable()
        {
            sabotage.PlayerThrownEvent += HandleThrown;
            sabotage.NeedleUsed += HandleNeedle;
        }

        private void OnDisable()
        {
            sabotage.PlayerThrownEvent -= HandleThrown;
            sabotage.NeedleUsed -= HandleNeedle;
        }

        private void Update()
        {
            if (!sabotage.IsSpawned)
                return;

            SabotageConfig config = sabotage.Config;
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                PlayerId id = avatar.PlayerId;
                if (!id.IsValid)
                    continue;

                avatar.Animator.SetArmScale(sabotage.HasSerum(id) ? config.SerumArmScale : 1f);
                avatar.Animator.SetCarrying(sabotage.CarriedBy(id).IsValid);

                PlayerId carrier = sabotage.CarrierOf(id);
                bool carried = carrier.IsValid && !JustReleased(id);
                avatar.Animator.SetCarriedHold(carried);
                if (!avatar.IsOwner)
                    continue;

                PlayerAvatar holder = carried ? PlayerAvatar.Find(carrier) : null;
                if (holder != null)
                {
                    avatar.Motor.BeginCarried();
                    avatar.Motor.SetCarriedPose(holder.transform.position + Vector3.up * config.CarryHeight, holder.transform.rotation);
                }
                else if (avatar.Motor.IsCarried)
                {
                    avatar.Motor.EndCarried(); // Put down (or the carrier is gone): drop from where we were held.
                }
            }
        }

        private bool JustReleased(PlayerId player) => released.TryGetValue(player, out float until) && Time.time < until;

        private void HandleThrown(PlayerThrown thrown)
        {
            PlayerAvatar target = PlayerAvatar.Find(thrown.Target);
            if (target == null)
                return;

            released[thrown.Target] = Time.time + 1.5f;
            float flight = target.Motor.LaunchFlightSeconds(thrown.Meters);
            target.Animator.SetCarriedHold(false);
            target.Animator.PlayTumble(thrown.Direction, flight + thrown.TumbleSeconds);
            if (target.IsOwner)
                target.Motor.Launch(thrown.Direction, thrown.Meters, thrown.TumbleSeconds);

            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.PlayAt(Sfx.Throw, target.transform.position, 0.9f);
        }

        private void HandleNeedle(NeedleResult result)
        {
            PlayerAvatar injector = PlayerAvatar.Find(result.Injector);
            if (injector == null)
                return;

            if (injector != PlayerAvatar.Local)
                injector.Animator.PlaySwing(); // Our own jab already played when we clicked.
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.PlayAt(Sfx.BatSwing, injector.transform.position + Vector3.up, 0.5f);
        }
    }
}
