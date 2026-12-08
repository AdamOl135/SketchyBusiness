using System.Collections.Generic;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Draws every projectile in flight and its impact, on every machine, from the host's launch and impact messages.
    /// Flights follow the shared <see cref="ThrowArc"/> on the server clock, so everyone (the victim included) sees the
    /// tomato coming. The thrower's own projectile starts instantly (predicted) and is matched to the host's launch.
    /// </summary>
    public sealed class ProjectileVisuals : MonoBehaviour
    {
        private sealed class Flight
        {
            public ushort Id;
            public ushort RequestId;
            /// <summary>Spawned locally before the host confirmed it.</summary>
            public bool Predicted;
            public bool Confirmed;
            public SabotageKind Kind;
            public Vector3 Origin;
            public Vector3 Velocity;
            /// <summary>Launch time on the local clock (predicted) or the server clock (everyone else).</summary>
            public double StartTime;
            /// <summary>Predicted flights wait at their aim point for the host's impact instead of overshooting.</summary>
            public float MaxTime;
            public GameObject View;
        }

        private sealed class Splat
        {
            public GameObject View;
            public GameObject Template;
            public Vector3 Scale;
            public float Age;
            public float Lifetime;
        }

        [SerializeField] private SabotageController sabotage;
        [Tooltip("Inactive templates, cloned and pooled.")]
        [SerializeField] private GameObject tomatoTemplate;
        [SerializeField] private GameObject shakeBombTemplate;
        [SerializeField] private GameObject tomatoSplatTemplate;
        [SerializeField] private GameObject shakePuffTemplate;
        [SerializeField] private GameObject poopTemplate;
        [SerializeField] private GameObject poopSplatTemplate;
        [SerializeField] private GameObject neckBombTemplate;
        [SerializeField] private GameObject neckBlastTemplate;
        [SerializeField] private GameObject potionTemplate;
        [SerializeField] private GameObject potionSplatTemplate;
        [SerializeField] private BurstEffects bursts;
        [SerializeField] private float splatSeconds = 3f;
        [Tooltip("The neck bomb's blast flash is short.")]
        [SerializeField] private float blastSeconds = 0.7f;
        [SerializeField] private float spinDegreesPerSecond = 540f;

        private readonly List<Flight> flights = new();
        private readonly List<Splat> splats = new();
        private readonly Dictionary<GameObject, Stack<GameObject>> pools = new();

        private void OnEnable()
        {
            sabotage.Launched += HandleLaunched;
            sabotage.Impacted += HandleImpacted;
            sabotage.ThrowDenied += HandleDenied;
        }

        private void OnDisable()
        {
            sabotage.Launched -= HandleLaunched;
            sabotage.Impacted -= HandleImpacted;
            sabotage.ThrowDenied -= HandleDenied;
        }

        /// <summary>Our own throw, shown before the host confirms it.</summary>
        public void SpawnPredicted(ushort requestId, SabotageKind kind, Vector3 origin, Vector3 velocity, float flightSeconds)
        {
            flights.Add(new Flight
            {
                RequestId = requestId,
                Predicted = true,
                Kind = kind,
                Origin = origin,
                Velocity = velocity,
                StartTime = Time.timeAsDouble,
                MaxTime = flightSeconds,
                View = Take(TemplateFor(kind), origin)
            });
            Play(Sfx.Throw, origin, 0.6f);
        }

        private void HandleLaunched(ProjectileLaunch launch)
        {
            if (launch.Thrower == sabotage.LocalPlayerId)
            {
                foreach (Flight flight in flights)
                {
                    if (flight.Predicted && !flight.Confirmed && flight.RequestId == launch.RequestId)
                    {
                        flight.Id = launch.Id;
                        flight.Confirmed = true;
                        return;
                    }
                }
            }

            flights.Add(new Flight
            {
                Id = launch.Id,
                Kind = launch.Kind,
                Origin = launch.Origin,
                Velocity = launch.Velocity,
                StartTime = launch.LaunchTime,
                MaxTime = sabotage.Config.MaxFlightLifetime,
                View = Take(TemplateFor(launch.Kind), launch.Origin)
            });
            Play(Sfx.Throw, launch.Origin, 0.6f);

            PlayerAvatar thrower = PlayerAvatar.Find(launch.Thrower);
            if (thrower != null && thrower != PlayerAvatar.Local)
                thrower.Animator.PlayThrow();
        }

        private void HandleImpacted(ProjectileImpact impact)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                bool matches = flight.Id == impact.Id && (!flight.Predicted || flight.Confirmed);
                if (!matches)
                    continue;
                Release(TemplateFor(flight.Kind), flight.View);
                flights.RemoveAt(i);
                break;
            }

            if (impact.Kind == ImpactKind.Expired)
                return;

            GameObject splatTemplate = impact.Projectile switch
            {
                SabotageKind.Tomato => tomatoSplatTemplate,
                SabotageKind.Poop => poopSplatTemplate,
                SabotageKind.NeckBomb => neckBlastTemplate,
                SabotageKind.Potion => potionSplatTemplate,
                _ => shakePuffTemplate
            };
            Sfx impactSound = impact.Projectile switch
            {
                SabotageKind.Tomato => impact.Kind == ImpactKind.Avatar ? Sfx.TomatoHit : Sfx.TomatoPlop,
                SabotageKind.Poop => impact.Kind == ImpactKind.Avatar ? Sfx.PoopHit : Sfx.PoopSplat,
                SabotageKind.Potion => Sfx.PotionSplash,
                _ => Sfx.ShakeBoom
            };
            Transform parent = null;
            if (impact.Kind == ImpactKind.Avatar && impact.Projectile != SabotageKind.NeckBomb)
            {
                PlayerAvatar avatar = PlayerAvatar.Find(impact.Target);
                if (avatar != null && !avatar.BodyHidden)
                    parent = avatar.transform;
                else if (avatar != null && avatar.BodyHidden)
                    parent = null; // First-person victim already gets the 2D screen splat; keep the 3D splat off their hidden body.
            }
            if (impact.Kind != ImpactKind.Avatar || parent != null || impact.Projectile == SabotageKind.NeckBomb)
                SpawnSplat(splatTemplate, impact.Point, impact.Normal, parent);
            Play(impactSound, impact.Point, 1f);

            if (bursts != null)
            {
                (Color color, int count, float speed) = impact.Projectile switch
                {
                    SabotageKind.Tomato => (new Color(0.88f, 0.14f, 0.1f), 22, 1f),
                    SabotageKind.Poop => (new Color(0.45f, 0.27f, 0.11f), 20, 0.9f),
                    SabotageKind.NeckBomb => (new Color(1f, 0.55f, 0.12f), 46, 2.4f),
                    SabotageKind.Potion => (new Color(0.45f, 0.9f, 0.3f), 34, 1.5f),
                    _ => (new Color(0.68f, 0.42f, 0.95f), 26, 1.6f)
                };
                bursts.Spawn(impact.Point, impact.Normal, color, count, speed);
            }
        }

        private void HandleDenied(ushort requestId, SabotageDenial denial, SabotageKind kind)
        {
            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                if (!flight.Predicted || flight.Confirmed || flight.RequestId != requestId)
                    continue;
                Release(TemplateFor(flight.Kind), flight.View);
                flights.RemoveAt(i);
                return;
            }
        }

        private void Update()
        {
            SabotageConfig config = sabotage.Config;
            double serverNow = sabotage.ServerTime;
            double localNow = Time.timeAsDouble;
            float spin = spinDegreesPerSecond * Time.deltaTime;

            for (int i = flights.Count - 1; i >= 0; i--)
            {
                Flight flight = flights[i];
                float time = (float)((flight.Predicted ? localNow : serverNow) - flight.StartTime);
                // Lost messages or a turn ending mid-flight: never leave a projectile hanging around.
                if (time > config.MaxFlightLifetime + 1f)
                {
                    Release(TemplateFor(flight.Kind), flight.View);
                    flights.RemoveAt(i);
                    continue;
                }

                time = Mathf.Clamp(time, 0f, flight.MaxTime);
                flight.View.transform.position = ThrowArc.Position(flight.Origin, flight.Velocity, config.Gravity, time);
                flight.View.transform.Rotate(spin, spin * 0.6f, 0f, Space.Self);
            }

            for (int i = splats.Count - 1; i >= 0; i--)
            {
                Splat splat = splats[i];
                splat.Age += Time.deltaTime;
                if (splat.Age >= splat.Lifetime || splat.View == null)
                {
                    if (splat.View != null)
                        Release(splat.Template, splat.View);
                    splats.RemoveAt(i);
                    continue;
                }

                // Pop in fast, then shrink away.
                float t = splat.Age / splat.Lifetime;
                float size = t < 0.08f ? t / 0.08f : 1f - Mathf.SmoothStep(0f, 1f, (t - 0.6f) / 0.4f);
                splat.View.transform.localScale = splat.Scale * Mathf.Max(0.01f, size);
            }
        }

        private void SpawnSplat(GameObject template, Vector3 point, Vector3 normal, Transform parent)
        {
            GameObject view = Take(template, point);
            if (normal.sqrMagnitude > 0.001f)
                view.transform.rotation = Quaternion.LookRotation(normal);
            view.transform.SetParent(parent != null ? parent : transform, true);
            splats.Add(new Splat { View = view, Template = template, Scale = template.transform.localScale, Age = 0f, Lifetime = template == neckBlastTemplate ? blastSeconds : splatSeconds });
        }

        private GameObject TemplateFor(SabotageKind kind) => kind switch
        {
            SabotageKind.ShakeBomb => shakeBombTemplate,
            SabotageKind.Poop => poopTemplate,
            SabotageKind.NeckBomb => neckBombTemplate,
            SabotageKind.Potion => potionTemplate,
            _ => tomatoTemplate
        };

        private GameObject Take(GameObject template, Vector3 position)
        {
            if (!pools.TryGetValue(template, out Stack<GameObject> pool))
                pools[template] = pool = new Stack<GameObject>();

            GameObject view = pool.Count > 0 ? pool.Pop() : Instantiate(template, transform);
            view.transform.SetParent(transform, false);
            view.transform.SetPositionAndRotation(position, Quaternion.identity);
            view.transform.localScale = template.transform.localScale;
            view.SetActive(true);
            return view;
        }

        private void Release(GameObject template, GameObject view)
        {
            if (view == null)
                return;
            foreach (Renderer r in view.GetComponentsInChildren<Renderer>(true))
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.On;
            view.SetActive(false);
            view.transform.SetParent(transform, false);
            pools[template].Push(view);
        }

        private static void Play(Sfx sfx, Vector3 position, float volume)
        {
            if (SfxPlayer.Instance != null)
                SfxPlayer.Instance.PlayAt(sfx, position, volume);
        }
    }
}
