using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Tints the avatar with its player's color. Phase 4 adds the saboteur paint job and the art pass
    /// replaces this with the mecha-chameleon materials.
    /// </summary>
    public sealed class AvatarAppearance : MonoBehaviour
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        [SerializeField] private PlayerAvatar avatar;
        [SerializeField] private AvatarRig rig;

        private MaterialPropertyBlock properties;

        private void OnEnable()
        {
            avatar.IdentityChanged += Apply;
            Apply();
        }

        private void OnDisable()
        {
            avatar.IdentityChanged -= Apply;
        }

        private void Apply()
        {
            properties ??= new MaterialPropertyBlock();
            properties.SetColor(BaseColorId, PlayerColors.For(avatar.PlayerId));
            foreach (Renderer part in rig.TintedRenderers)
            {
                if (part != null)
                    part.SetPropertyBlock(properties);
            }
        }
    }
}
