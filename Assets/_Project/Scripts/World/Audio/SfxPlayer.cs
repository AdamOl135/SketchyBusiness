using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Plays one-shot sound effects from a small pool of audio sources: positional (in the theater) or flat (only for
    /// the local player, e.g. the plop when a tomato hits your own screen). Uses <see cref="PlaceholderClips"/> unless a
    /// clip is assigned in the inspector.
    /// </summary>
    public sealed class SfxPlayer : MonoBehaviour
    {
        [System.Serializable]
        private struct ClipOverride
        {
            public Sfx Sfx;
            public AudioClip Clip;
        }

        [SerializeField] private ClipOverride[] clips;
        [SerializeField] private int poolSize = 12;
        [SerializeField] private float minDistance = 2f;
        [SerializeField] private float maxDistance = 30f;

        private readonly List<AudioSource> pool = new();
        private int next;

        public static SfxPlayer Instance { get; private set; }

        private void Awake()
        {
            Instance = this;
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
            AudioSource source = pool[next];
            next = (next + 1) % pool.Count;
            source.transform.position = position;
            source.spatialBlend = spatialBlend;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.PlayOneShot(ClipFor(sfx), volume);
        }

        private AudioClip ClipFor(Sfx sfx)
        {
            if (clips != null)
            {
                foreach (ClipOverride entry in clips)
                {
                    if (entry.Sfx == sfx && entry.Clip != null)
                        return entry.Clip;
                }
            }
            return PlaceholderClips.Get(sfx);
        }
    }
}
