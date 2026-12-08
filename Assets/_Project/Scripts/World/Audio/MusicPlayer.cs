using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The game's music: one track, looped from the moment the game starts and never interrupted by scene loads, so it runs through the
    /// title screen, the lobby and every stage of a match. Lives next to <see cref="SfxPlayer"/> in the Bootstrap scene. Its loudness
    /// is the track's own level times the player's Music volume setting (master volume is applied by the listener).
    /// </summary>
    public sealed class MusicPlayer : MonoBehaviour
    {
        [SerializeField] private AudioClip track;
        [Tooltip("The track's own level before the player's Music volume: keeps it under the sound effects.")]
        [Range(0f, 1f)]
        [SerializeField] private float baseVolume = 0.6f;
        [Tooltip("Seconds the music takes to fade in when the game starts.")]
        [SerializeField] private float fadeInSeconds = 2f;

        private AudioSource source;
        private float elapsed;

        public static MusicPlayer Instance { get; private set; }

        /// <summary>The volume of the music source: the track's level, the player's Music setting and the start-up fade-in together.</summary>
        public static float Level(float baseVolume, float musicSetting, float elapsed, float fadeSeconds)
        {
            float fade = fadeSeconds <= 0f ? 1f : Mathf.Clamp01(elapsed / fadeSeconds);
            return Mathf.Clamp01(baseVolume) * Mathf.Clamp01(musicSetting) * fade;
        }

        private void Awake()
        {
            // One player for the whole session, like the sound effects: it survives scene loads.
            if (Instance != null && Instance != this)
            {
                enabled = false;
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);

            source = new GameObject("Music Source").AddComponent<AudioSource>();
            source.transform.SetParent(transform, false);
            source.clip = track;
            source.loop = true;
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.volume = 0f;
        }

        private void Start()
        {
            if (Instance != this)
                return;

            if (track == null)
            {
                Debug.LogWarning("[Music] No track assigned.");
                enabled = false;
                return;
            }
            source.Play();
        }

        private void Update()
        {
            if (source == null)
                return;
            elapsed += Time.unscaledDeltaTime;
            source.volume = Level(baseVolume, PlayerSettingsStore.Current.MusicVolume, elapsed, fadeInSeconds);
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
