using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.World;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// What standing in a stink cloud does to you: a green tint and a dark green haze over the screen that grow with
    /// how deep in the cloud your camera is, and a cough every couple of seconds (a sound, a small jolt and a squash).
    /// The cloud's own smoke blocks the view from outside; this covers being inside it. Strength follows the lobby's
    /// sabotage intensity.
    /// </summary>
    public sealed class StinkExposure : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [SerializeField] private ScreenShake screenShake;
        [SerializeField] private Image tint;
        [SerializeField] private Image haze;
        [SerializeField] private Color tintColor = new(0.45f, 0.85f, 0.15f, 1f);
        [SerializeField] private Color hazeColor = new(0.12f, 0.26f, 0.05f, 1f);
        [Tooltip("Coughing starts once the air is at least this thick (0-1).")]
        [SerializeField] private float coughThreshold = 0.2f;

        private float nextCough;
        private float smoothed;

        private void Awake()
        {
            tint.raycastTarget = false;
            haze.raycastTarget = false;
        }

        private void Update()
        {
            float target = sabotage.Enabled ? ExposureAt(Camera.main) : 0f;
            smoothed = Mathf.MoveTowards(smoothed, target, Time.deltaTime * 2.5f);

            SabotageConfig config = sabotage.Config;
            float strength = sabotage.Intensity;
            tint.color = new Color(tintColor.r, tintColor.g, tintColor.b, smoothed * config.StinkTint * strength);
            haze.color = new Color(hazeColor.r, hazeColor.g, hazeColor.b, smoothed * config.StinkHaze * strength);

            if (smoothed < coughThreshold)
            {
                nextCough = Time.time + 0.6f; // A short pause before the first cough after walking in.
                return;
            }

            if (Time.time >= nextCough)
            {
                nextCough = Time.time + config.CoughIntervalSeconds * Random.Range(0.75f, 1.3f);
                Cough();
            }
        }

        private float ExposureAt(Camera viewer)
        {
            if (viewer == null || !sabotage.IsSpawned)
                return 0f;

            SabotageConfig config = sabotage.Config;
            double now = sabotage.ServerTime;
            float total = 0f;
            for (int i = 0; i < sabotage.CloudCount; i++)
            {
                CloudState cloud = sabotage.GetCloud(i);
                float strength = StinkCloudMath.Intensity(cloud.StartTime, cloud.EndTime, now, config.CloudFadeInSeconds, config.CloudFadeOutSeconds);
                total += strength * StinkCloudMath.Density(viewer.transform.position, cloud.Position, config.StinkRadius, config.StinkHeight);
            }
            return Mathf.Clamp01(total);
        }

        private void Cough()
        {
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.Play2D(Sfx.Cough, 0.9f);
            if (screenShake != null)
                screenShake.Shake(0.3f, 0.5f * sabotage.Intensity);
            if (PlayerAvatar.Local != null)
            {
                PlayerAvatar.Local.Animator.PlayCough();
                if (BurstEffects.Instance != null)
                {
                    Transform body = PlayerAvatar.Local.transform;
                    BurstEffects.Instance.Spawn(body.position + Vector3.up * 0.9f + body.forward * 0.35f, body.forward, new Color(0.55f, 0.85f, 0.25f), 12, 0.6f);
                }
            }
        }
    }
}
