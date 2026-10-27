using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Applies a colour and an accessory to an <see cref="AvatarRig"/>. Shared by the networked avatar and the
    /// Customize preview, so both always look the same.
    /// </summary>
    public sealed class AvatarLook
    {
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        private readonly AvatarRig rig;
        private readonly AccessoryCatalog catalog;
        private readonly MaterialPropertyBlock properties = new();
        private GameObject accessoryInstance;
        private int accessoryShown = -1;

        /// <summary>How much darker the mecha trim is than the body.</summary>
        public const float AccentShade = 0.55f;

        public AvatarLook(AvatarRig rig, AccessoryCatalog catalog)
        {
            this.rig = rig;
            this.catalog = catalog;
        }

        public void Apply(Color color, byte accessory)
        {
            Tint(rig.TintedRenderers, color);
            Color accent = color * AccentShade;
            accent.a = 1f;
            Tint(rig.AccentRenderers, accent);
            ShowAccessory(accessory);
        }

        private void Tint(Renderer[] renderers, Color color)
        {
            if (renderers == null)
                return;
            properties.SetColor(BaseColorId, color);
            foreach (Renderer part in renderers)
            {
                if (part != null)
                    part.SetPropertyBlock(properties);
            }
        }

        private void ShowAccessory(byte accessory)
        {
            if (accessory == accessoryShown)
                return;

            accessoryShown = accessory;
            if (accessoryInstance != null)
                Object.Destroy(accessoryInstance);
            accessoryInstance = null;

            if (catalog == null || !catalog.TryGet(accessory, out AccessoryCatalog.Entry entry) || entry.Prefab == null)
                return;

            Transform socket = rig.SocketFor(entry.Socket);
            if (socket == null)
                return;

            accessoryInstance = Object.Instantiate(entry.Prefab, socket, false);
            SetLayer(accessoryInstance.transform, rig.gameObject.layer);
        }

        private static void SetLayer(Transform target, int layer)
        {
            target.gameObject.layer = layer;
            foreach (Transform child in target)
                SetLayer(child, layer);
        }
    }
}
