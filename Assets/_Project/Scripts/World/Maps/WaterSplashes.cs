using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// A splash of droplets where any avatar drops through the water surface (on every machine). The host's bounds guard then puts the
    /// swimmer back on the ship; this is only the show.
    /// </summary>
    public sealed class WaterSplashes : MonoBehaviour
    {
        [Tooltip("World height of the water surface.")]
        [SerializeField] private float waterHeight = -4.8f;
        [SerializeField] private Color splashColor = new(0.85f, 0.95f, 1f, 1f);
        [SerializeField] private int droplets = 40;

        private readonly Dictionary<PlayerAvatar, float> lastHeights = new();
        private readonly List<PlayerAvatar> gone = new();

        public float WaterHeight => waterHeight;

        private void Update()
        {
            foreach (PlayerAvatar avatar in PlayerAvatar.Active)
            {
                float height = avatar.transform.position.y;
                if (lastHeights.TryGetValue(avatar, out float previous) && previous >= waterHeight && height < waterHeight && BurstEffects.Instance != null)
                {
                    Vector3 point = new(avatar.transform.position.x, waterHeight, avatar.transform.position.z);
                    BurstEffects.Instance.Spawn(point, Vector3.up, splashColor, droplets, 1.6f);
                }
                lastHeights[avatar] = height;
            }

            if (lastHeights.Count > PlayerAvatar.Active.Count)
            {
                gone.Clear();
                foreach (PlayerAvatar avatar in lastHeights.Keys)
                {
                    if (avatar == null)
                        gone.Add(avatar);
                }
                foreach (PlayerAvatar avatar in gone)
                    lastHeights.Remove(avatar);
            }
        }
    }
}
