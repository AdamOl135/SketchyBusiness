using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>Shows every emote on its avatar (on every machine): the body animation and the icon bubble above the head.</summary>
    public sealed class EmoteDirector : MonoBehaviour
    {
        [SerializeField] private EmoteController controller;
        [Tooltip("One icon per EmoteKind, in wheel order.")]
        [SerializeField] private Sprite[] icons;
        [Tooltip("An unlit transparent sprite material.")]
        [SerializeField] private Material spriteMaterial;
        [Tooltip("Metres above the avatar's feet (the name tag floats a little lower).")]
        [SerializeField] private float bubbleHeight = 2.5f;
        [SerializeField] private float bubbleSize = 0.9f;
        [SerializeField] private AvatarConfig avatarConfig;

        private void OnEnable() => controller.Emoted += HandleEmoted;

        private void OnDisable() => controller.Emoted -= HandleEmoted;

        private void HandleEmoted(PlayerId player, EmoteKind kind)
        {
            PlayerAvatar avatar = PlayerAvatar.Find(player);
            if (avatar == null)
                return;

            avatar.Animator.PlayEmote(kind);
            int index = (int)kind;
            if (icons != null && index < icons.Length && icons[index] != null)
                EmoteBubble.Show(avatar, icons[index], spriteMaterial, bubbleHeight, bubbleSize, avatarConfig.EmoteSeconds);
        }
    }
}
