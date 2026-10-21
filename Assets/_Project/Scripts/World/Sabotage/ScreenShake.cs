using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Shakes the local camera when a sabotage effect lands on this player: a strong 1–2 s shake from a shake bomb,
    /// a short jolt from a tomato. Only the victim's own view moves; the canvas itself is never touched.
    /// Respects the Screen shake accessibility setting (the UI shows a still pulse instead).
    /// </summary>
    public sealed class ScreenShake : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private CameraModeController cameraController;

        private float remaining;
        private float duration;
        private float strength;
        private float seed;

        private void OnEnable()
        {
            sabotage.Impacted += HandleImpacted;
            state.Changed += HandleStateChanged;
        }

        private void OnDisable()
        {
            sabotage.Impacted -= HandleImpacted;
            state.Changed -= HandleStateChanged;
            Stop();
        }

        /// <summary>Starts (or strengthens) a shake. <paramref name="intensity"/> 1 = full strength.</summary>
        public void Shake(float seconds, float intensity)
        {
            if (!PlayerSettingsStore.Current.ScreenShake || seconds <= 0f || intensity <= 0f)
                return;

            if (remaining <= 0f || intensity >= strength)
            {
                strength = intensity;
                duration = seconds;
                remaining = seconds;
                seed = Random.value * 100f;
            }
            else
            {
                remaining = Mathf.Max(remaining, seconds);
            }
        }

        private void HandleImpacted(ProjectileImpact impact)
        {
            if (!impact.Applied || impact.Target != sabotage.LocalPlayerId)
                return;

            SabotageConfig config = sabotage.Config;
            if (impact.Projectile == SabotageKind.ShakeBomb)
                Shake(impact.ShakeSeconds, sabotage.Intensity);
            else
                Shake(config.JoltSeconds, config.JoltStrength * sabotage.Intensity);
        }

        private void HandleStateChanged()
        {
            if (state.Phase != MatchPhase.Drawing)
                Stop();
        }

        private void Update()
        {
            if (remaining <= 0f)
                return;

            remaining -= Time.deltaTime;
            if (remaining <= 0f)
            {
                Stop();
                return;
            }

            SabotageConfig config = sabotage.Config;
            // Fade out over the last part so it settles instead of snapping still.
            float fade = Mathf.Clamp01(remaining / Mathf.Max(0.01f, duration * 0.35f));
            float amount = strength * fade;
            float t = Time.time * config.ShakeFrequency;
            Vector3 position = new Vector3(Noise(t, 0f), Noise(t, 1f), 0f) * (config.ShakePositionAmplitude * amount);
            Vector3 euler = new Vector3(Noise(t, 2f), Noise(t, 3f), Noise(t, 4f) * 1.5f) * (config.ShakeRotationAmplitude * amount);
            cameraController.SetShake(position, euler);
        }

        private float Noise(float t, float channel) => Mathf.PerlinNoise(t, seed + channel * 17.3f) * 2f - 1f;

        private void Stop()
        {
            remaining = 0f;
            cameraController.SetShake(Vector3.zero, Vector3.zero);
        }
    }
}
