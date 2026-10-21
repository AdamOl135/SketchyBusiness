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
        [Tooltip("Renderers tinted with the player's color (body, ears, arms, tail).")]
        [SerializeField] private Renderer[] tintedRenderers;
        [Tooltip("Mecha trim in a darker shade of the player's color (crest, eye turrets, tail tip).")]
        [SerializeField] private Renderer[] accentRenderers;
        [Tooltip("Sways side to side (may be empty).")]
        [SerializeField] private Transform tail;
        [Tooltip("Where the accessory sits (top of the head).")]
        [SerializeField] private Transform accessorySocket;

        public Transform Body => body;
        public Transform LeftArm => leftArm;
        public Transform RightArm => rightArm;
        public Transform LeftFoot => leftFoot;
        public Transform RightFoot => rightFoot;
        public Renderer[] TintedRenderers => tintedRenderers;
        public Renderer[] AccentRenderers => accentRenderers;
        public Transform Tail => tail;
        public Transform AccessorySocket => accessorySocket;
    }
}
