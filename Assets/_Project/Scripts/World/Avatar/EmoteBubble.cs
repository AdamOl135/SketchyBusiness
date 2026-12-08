using System.Collections.Generic;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The icon that pops up above an avatar when it emotes: it springs in, floats a little, then fades. It faces the camera
    /// and follows the avatar; a new emote from the same avatar replaces the old bubble.
    /// </summary>
    public sealed class EmoteBubble : MonoBehaviour
    {
        private const float PopSeconds = 0.25f;
        private const float FadeSeconds = 0.4f;
        private const float FloatMetres = 0.25f;

        private static readonly Dictionary<PlayerAvatar, EmoteBubble> Live = new();

        private PlayerAvatar avatar;
        private SpriteRenderer sprite;
        private float height;
        private float size;
        private float seconds;
        private float age;

        public static void Show(PlayerAvatar avatar, Sprite icon, Material material, float height, float size, float seconds)
        {
            if (Live.TryGetValue(avatar, out EmoteBubble old) && old != null)
                Destroy(old.gameObject);

            var bubble = new GameObject("Emote Bubble").AddComponent<EmoteBubble>();
            bubble.avatar = avatar;
            bubble.height = height;
            bubble.size = size;
            bubble.seconds = seconds;
            bubble.sprite = bubble.gameObject.AddComponent<SpriteRenderer>();
            bubble.sprite.sprite = icon;
            bubble.sprite.sharedMaterial = material;
            bubble.sprite.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            bubble.sprite.receiveShadows = false;
            Live[avatar] = bubble;
            bubble.Place();
        }

        private void OnDestroy()
        {
            if (!ReferenceEquals(avatar, null) && Live.TryGetValue(avatar, out EmoteBubble current) && current == this)
                Live.Remove(avatar);
        }

        private void LateUpdate()
        {
            age += Time.deltaTime;
            if (avatar == null || age >= seconds)
            {
                Destroy(gameObject);
                return;
            }

            Place();
        }

        private void Place()
        {
            float pop = age < PopSeconds ? EaseOutBack(age / PopSeconds) : 1f;
            float fade = Mathf.Clamp01((seconds - age) / FadeSeconds);
            float rise = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(age / seconds)) * FloatMetres;

            transform.position = avatar.transform.position + Vector3.up * (height + rise);
            transform.localScale = Vector3.one * (size * pop);
            Color color = sprite.color;
            color.a = fade;
            sprite.color = color;

            Camera viewer = Camera.main;
            if (viewer != null)
                transform.rotation = Quaternion.LookRotation(transform.position - viewer.transform.position, Vector3.up);
        }

        /// <summary>0 to 1 with a small overshoot, so the bubble pops.</summary>
        private static float EaseOutBack(float t)
        {
            const float c1 = 2.2f;
            float u = Mathf.Clamp01(t) - 1f;
            return 1f + (c1 + 1f) * u * u * u + c1 * u * u;
        }
    }
}
