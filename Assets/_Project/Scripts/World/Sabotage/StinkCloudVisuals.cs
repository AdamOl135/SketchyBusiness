using System.Collections.Generic;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Draws every live stink cloud (the host's replicated list) as green smoke rising from where the poop landed.
    /// Each cloud is one small particle system cloned from a template: it fades in, plays at full strength, then
    /// stops emitting so the last puffs drift away. Soft overlapping puffs make the middle thick enough to hide
    /// what's behind it. Low sabotage intensity thins the smoke.
    /// </summary>
    public sealed class StinkCloudVisuals : MonoBehaviour
    {
        private sealed class View
        {
            public ParticleSystem System;
            public CloudState State;
        }

        [SerializeField] private SabotageController sabotage;
        [Tooltip("Inactive template with a ParticleSystem; cloned for every cloud.")]
        [SerializeField] private ParticleSystem template;
        [SerializeField] private Color smokeColor = new(0.42f, 0.78f, 0.2f, 0.75f);

        private readonly Dictionary<int, View> views = new();
        private readonly List<int> gone = new();
        private readonly HashSet<int> seen = new();

        private void OnEnable()
        {
            sabotage.CloudsChanged += Refresh;
            Refresh();
        }

        private void OnDisable()
        {
            sabotage.CloudsChanged -= Refresh;
        }

        private void Refresh()
        {
            seen.Clear();
            for (int i = 0; sabotage.IsSpawned && i < sabotage.CloudCount; i++)
            {
                CloudState cloud = sabotage.GetCloud(i);
                seen.Add(cloud.Id);
                if (!views.TryGetValue(cloud.Id, out View view))
                {
                    view = new View { System = Create(cloud) };
                    views.Add(cloud.Id, view);
                }
                view.State = cloud;
            }

            // Clouds that left the list (turn over, pruned) stop emitting and drift away.
            foreach (KeyValuePair<int, View> pair in views)
            {
                if (!seen.Contains(pair.Key))
                    pair.Value.State.EndTime = 0d;
            }
        }

        private ParticleSystem Create(CloudState cloud)
        {
            ParticleSystem instance = Instantiate(template, cloud.Position, Quaternion.identity, transform);
            instance.gameObject.name = "Stink Cloud " + cloud.Id;
            instance.gameObject.SetActive(true);

            SabotageConfig config = sabotage.Config;
            ParticleSystem.ShapeModule shape = instance.shape;
            shape.radius = config.StinkRadius * 0.45f;
            ParticleSystem.MainModule main = instance.main;
            Color color = smokeColor;
            color.a *= Mathf.Lerp(0.5f, 1f, sabotage.Intensity);
            main.startColor = new ParticleSystem.MinMaxGradient(color * 0.85f, color);
            main.startSize = new ParticleSystem.MinMaxCurve(config.StinkRadius * 0.6f, config.StinkRadius * 1.1f);
            // Rise through the whole height over the particles' life.
            main.startLifetime = new ParticleSystem.MinMaxCurve(3.2f, 4.4f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(config.StinkHeight / 4f * 0.7f, config.StinkHeight / 4f * 1.1f);
            instance.Play();
            return instance;
        }

        private void Update()
        {
            if (views.Count == 0)
                return;

            SabotageConfig config = sabotage.Config;
            double now = sabotage.ServerTime;
            gone.Clear();
            foreach (KeyValuePair<int, View> pair in views)
            {
                View view = pair.Value;
                float intensity = StinkCloudMath.Intensity(view.State.StartTime, view.State.EndTime, now, config.CloudFadeInSeconds,
                    config.CloudFadeOutSeconds);

                ParticleSystem.EmissionModule emission = view.System.emission;
                emission.rateOverTime = config.CloudParticlesPerSecond * intensity * Mathf.Lerp(0.5f, 1f, sabotage.Intensity);

                if (now >= view.State.EndTime && view.System.particleCount == 0)
                    gone.Add(pair.Key);
            }

            foreach (int id in gone)
            {
                Destroy(views[id].System.gameObject);
                views.Remove(id);
            }
        }
    }
}
