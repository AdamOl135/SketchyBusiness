using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// Accessibility stand-in for the shake bomb: with Screen shake turned off, the victim sees a still, pulsing
    /// coloured edge for the shake's duration instead, so they know they were hit without any camera motion.
    /// </summary>
    public sealed class ShakePulse : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private Image vignette;
        [SerializeField] private Color color = new(0.72f, 0.32f, 0.96f, 0.85f);
        [SerializeField] private float pulsesPerSecond = 2.5f;

        private float remaining;
        private float duration;
        private float strength;

        private void Awake()
        {
            vignette.sprite = SplatSprites.CreateVignette();
            vignette.raycastTarget = false;
            vignette.enabled = false;
        }

        private void OnEnable() => sabotage.Impacted += HandleImpacted;

        private void OnDisable() => sabotage.Impacted -= HandleImpacted;

        private void HandleImpacted(ProjectileImpact impact)
        {
            if (!impact.Applied || impact.Target != sabotage.LocalPlayerId || impact.Projectile != SabotageKind.ShakeBomb)
                return;
            if (PlayerSettingsStore.Current.ScreenShake)
                return; // The camera shakes instead.

            duration = remaining = Mathf.Max(0.1f, impact.ShakeSeconds);
            strength = sabotage.Intensity;
        }

        private void Update()
        {
            if (remaining <= 0f)
            {
                vignette.enabled = false;
                return;
            }

            remaining -= Time.deltaTime;
            float elapsed = duration - remaining;
            float pulse = 0.5f + 0.5f * Mathf.Cos(elapsed * pulsesPerSecond * Mathf.PI * 2f);
            float fade = Mathf.Clamp01(remaining / (duration * 0.3f));
            Color tint = color;
            tint.a *= strength * fade * Mathf.Lerp(0.45f, 1f, pulse);
            vignette.color = tint;
            vignette.enabled = true;
        }
    }
}
