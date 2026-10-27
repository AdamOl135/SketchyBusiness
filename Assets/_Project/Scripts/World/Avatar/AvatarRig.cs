using Scrubble.Core;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// References to the avatar's visual parts. The placeholder rig is built by the scene builder; the art
    /// pass can swap in a real model with the same part slots without touching animation or appearance code.
    /// </summary>
    public sealed class AvatarRig : MonoBehaviour
    {
        [Tooltip("Parent of all visuals; wobbles, bobs and squashes as a whole.")]
        [SerializeField] private Transform body;
        [SerializeField] private Transform leftArm;
        [SerializeField] private Transform rightArm;
        [SerializeField] private Transform leftFoot;
        [SerializeField] private Transform rightFoot;
        [Tooltip("Renderers tinted with the player's color (body, ears, arms).")]
        [SerializeField] private Renderer[] tintedRenderers;
        [Tooltip("Mecha trim in a darker shade of the player's color (crest, eye turrets).")]
        [SerializeField] private Renderer[] accentRenderers;
        [Tooltip("Where a hat sits (top of the head).")]
        [SerializeField] private Transform accessorySocket;
        [Tooltip("Front of the face between the eyes (glasses, a mask). Falls back to the head socket if empty.")]
        [SerializeField] private Transform faceSocket;
        [Tooltip("Child of the left arm, so a watch swings with it. Falls back to the head socket if empty.")]
        [SerializeField] private Transform leftWristSocket;
        [Tooltip("Front of the chest (a bow tie). Falls back to the head socket if empty.")]
        [SerializeField] private Transform chestSocket;

        public Transform Body => body;
        public Transform LeftArm => leftArm;
        public Transform RightArm => rightArm;
        public Transform LeftFoot => leftFoot;
        public Transform RightFoot => rightFoot;
        public Renderer[] TintedRenderers => tintedRenderers;
        public Renderer[] AccentRenderers => accentRenderers;
        public Transform AccessorySocket => accessorySocket;

        /// <summary>The socket for an accessory's place (the head socket when this rig has no socket there).</summary>
        public Transform SocketFor(Core.AccessorySocket place)
        {
            Transform socket = place switch
            {
                Core.AccessorySocket.Face => faceSocket,
                Core.AccessorySocket.LeftWrist => leftWristSocket,
                Core.AccessorySocket.Chest => chestSocket,
                _ => accessorySocket
            };
            return socket != null ? socket : accessorySocket;
        }
    }
}
