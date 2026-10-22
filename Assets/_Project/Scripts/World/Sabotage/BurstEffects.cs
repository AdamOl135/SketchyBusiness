using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Short one-shot particle bursts: droplets flying off a tomato or poop hit, the shake bomb's puff, a cough. One inactive
    /// template is cloned per burst and removed once its particles are gone.
    /// </summary>
    public sealed class BurstEffects : MonoBehaviour
    {
        public static BurstEffects Instance { get; private set; }

        [SerializeField] private ParticleSystem template;
        [SerializeField] private float lifetimeSeconds = 2f;

        private void Awake() => Instance = this;

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        /// <summary>Sprays <paramref name="count"/> particles of <paramref name="color"/> from <paramref name="point"/> along <paramref name="direction"/>.</summary>
        public void Spawn(Vector3 point, Vector3 direction, Color color, int count = 18, float speedScale = 1f)
        {
            Quaternion rotation = direction.sqrMagnitude > 1e-4f ? Quaternion.LookRotation(direction) : Quaternion.identity;
            ParticleSystem burst = Instantiate(template, point, rotation, transform);
            burst.gameObject.SetActive(true);

            ParticleSystem.MainModule main = burst.main;
            main.startColor = color;
            main.startSpeedMultiplier *= speedScale;
            burst.emission.SetBursts(new[] { new ParticleSystem.Burst(0f, (short)Mathf.Clamp(count, 1, 60)) });
            burst.Play();
            Destroy(burst.gameObject, lifetimeSeconds);
        }
    }
}
