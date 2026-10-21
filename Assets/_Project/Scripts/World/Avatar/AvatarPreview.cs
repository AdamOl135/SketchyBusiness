using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// A display-only avatar for the Customize panel: rendered by its own camera into a texture, turning slowly so
    /// accessories can be seen from every side. No networking.
    /// </summary>
    public sealed class AvatarPreview : MonoBehaviour
    {
        [SerializeField] private AvatarRig rig;
        [SerializeField] private AccessoryCatalog catalog;
        [Tooltip("Camera that renders the preview into a texture; only enabled while shown.")]
        [SerializeField] private Camera previewCamera;
        [SerializeField] private float turnDegreesPerSecond = 30f;

        private AvatarLook look;

        public RenderTexture Texture => previewCamera.targetTexture;

        private void Awake()
        {
            look = new AvatarLook(rig, catalog);
            previewCamera.enabled = false;
        }

        public void Show(Color color, byte accessory)
        {
            look.Apply(color, accessory);
            previewCamera.enabled = true;
        }

        public void Hide() => previewCamera.enabled = false;

        private void Update()
        {
            if (previewCamera.enabled)
                rig.transform.Rotate(0f, turnDegreesPerSecond * Time.deltaTime, 0f, Space.World);
        }
    }
}
