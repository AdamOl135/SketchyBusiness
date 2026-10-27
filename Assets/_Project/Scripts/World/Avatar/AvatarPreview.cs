using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// A display-only avatar for the Customize panel: rendered by its own camera into a texture. It turns slowly by itself so accessories
    /// can be seen from every side, and the player can turn it by hand through a full 360 degrees (the spin then stops, see
    /// <see cref="PreviewTurntable"/>). No networking.
    /// </summary>
    public sealed class AvatarPreview : MonoBehaviour
    {
        [SerializeField] private AvatarRig rig;
        [SerializeField] private AccessoryCatalog catalog;
        [Tooltip("Camera that renders the preview into a texture; only enabled while shown.")]
        [SerializeField] private Camera previewCamera;
        [SerializeField] private float turnDegreesPerSecond = 30f;

        private AvatarLook look;
        private PreviewTurntable turntable;
        private float startYaw;

        public RenderTexture Texture => previewCamera.targetTexture;

        /// <summary>The character turns by itself (until it is turned by hand).</summary>
        public bool AutoSpin => turntable.AutoSpin;

        private void Awake()
        {
            look = new AvatarLook(rig, catalog);
            previewCamera.enabled = false;
            startYaw = rig.transform.localEulerAngles.y; // The builder's three-quarter view of the face.
            turntable = new PreviewTurntable(startYaw, turnDegreesPerSecond);
        }

        public void Show(Color color, byte accessory)
        {
            look.Apply(color, accessory);
            previewCamera.enabled = true;
        }

        public void Hide() => previewCamera.enabled = false;

        /// <summary>Back to the first view, turning by itself (when the panel opens).</summary>
        public void ResetView()
        {
            turntable.Reset(startYaw);
            ApplyYaw();
        }

        /// <summary>The player drags the preview: stops the spin and turns the character.</summary>
        public void Drag(float pixelsRight)
        {
            turntable.Drag(pixelsRight);
            ApplyYaw();
        }

        /// <summary>The player turns the preview with a stick (positive = the front moves to the right).</summary>
        public void TurnWithStick(float amount, float deltaSeconds)
        {
            turntable.Turn(-amount * 180f * deltaSeconds);
            ApplyYaw();
        }

        /// <summary>The Spin button: the character turns by itself again.</summary>
        public void Spin() => turntable.Spin();

        private void Update()
        {
            if (!previewCamera.enabled)
                return;

            turntable.Tick(Time.deltaTime);
            ApplyYaw();
        }

        private void ApplyYaw() => rig.transform.localRotation = Quaternion.Euler(0f, turntable.Yaw, 0f);
    }
}
