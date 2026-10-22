using System.Collections.Generic;
using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Plays one-shot sound effects from a small pool of audio sources: positional (in the theater) or flat (only for
    /// the local player, e.g. the plop when a tomato hits your own screen). Uses <see cref="PlaceholderClips"/> unless a
    /// clip is assigned in the inspector. Volumes follow the player's Effects / UI volume settings.
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        /// <summary>
        /// A clip for one sound, matched by the sound's NAME. (Matching by the enum's number broke whenever the enum changed between
        /// the saved scene and the running code: a stale copy of the project played the wrong sound, e.g. the poop hit for footsteps.)
        /// </summary>
        [System.Serializable]
        private struct ClipOverride
        {
            public string Name;
            public AudioClip Clip;
        }

        [SerializeField] private ClipOverride[] clips;
        [SerializeField] private int poolSize = 12;
        [SerializeField] private float minDistance = 2f;
        [SerializeField] private float maxDistance = 30f;

        private readonly List<AudioSource> pool = new();
        private readonly Dictionary<Sfx, AudioClip> assigned = new();
        private int next;

        public static SfxPlayer Instance { get; private set; }

        private void Awake()
        {
            // One player for the whole session: it lives in the Bootstrap scene and survives scene loads.
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            Instance = this;
            DontDestroyOnLoad(gameObject);
            if (clips != null)
            {
                foreach (ClipOverride entry in clips)
                {
                    if (entry.Clip != null && System.Enum.TryParse(entry.Name, out Sfx sfx))
                        assigned[sfx] = entry.Clip;
                }
            }
            for (int i = 0; i < poolSize; i++)
            {
                var source = new GameObject("Sfx Source " + i).AddComponent<AudioSource>();
                source.transform.SetParent(transform, false);
                source.playOnAwake = false;
                source.rolloffMode = AudioRolloffMode.Linear;
                source.minDistance = minDistance;
                source.maxDistance = maxDistance;
                pool.Add(source);
            }
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }

        public void PlayAt(Sfx sfx, Vector3 position, float volume = 1f) => Play(sfx, position, 1f, volume);

        public void Play2D(Sfx sfx, float volume = 1f) => Play(sfx, Vector3.zero, 0f, volume);

        private void Play(Sfx sfx, Vector3 position, float spatialBlend, float volume)
        {
            // Prefer a source that is not busy: changing the pitch or position of one still playing would bend its sound.
            AudioSource source = pool[next];
            for (int i = 0; i < pool.Count; i++)
            {
                AudioSource candidate = pool[(next + i) % pool.Count];
                if (!candidate.isPlaying)
                {
                    source = candidate;
                    break;
                }
            }
            next = (pool.IndexOf(source) + 1) % pool.Count;
            source.transform.position = position;
            source.spatialBlend = spatialBlend;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.PlayOneShot(ClipFor(sfx), volume * ChannelVolume(sfx));
        }

        /// <summary>The player's volume for this sound's channel (master volume is applied by the listener).</summary>
        private static float ChannelVolume(Sfx sfx)
        {
            PlayerSettings settings = PlayerSettingsStore.Current;
            return PlaceholderClips.IsInterface(sfx) ? settings.UiVolume : settings.EffectsVolume;
        }

        private AudioClip ClipFor(Sfx sfx)
        {
            return assigned.TryGetValue(sfx, out AudioClip clip) ? clip : PlaceholderClips.Get(sfx);
        }
    }
}
