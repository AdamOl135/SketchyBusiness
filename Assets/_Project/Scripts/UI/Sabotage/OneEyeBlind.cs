using Scrubble.Gameplay;
using UnityEngine;
using UnityEngine.UI;

namespace Scrubble.UI
{
    /// <summary>
    /// A needle hit: one eye goes dark, so half the screen is black (with a soft edge) until the turn ends. Only the victim's
    /// own screen; the host decides which eye and sends it with the victim's ammo.
    /// </summary>
    public sealed class OneEyeBlind : MonoBehaviour
    {
        [SerializeField] private SabotageController sabotage;
        [Tooltip("Covers the left half of the screen (the left eye).")]
        [SerializeField] private GameObject leftHalf;
        [SerializeField] private GameObject rightHalf;
        [SerializeField] private Image leftEdge;
        [SerializeField] private Image rightEdge;

        private void Awake()
        {
            Sprite edge = SplatSprites.CreateHalfEdge();
            leftEdge.sprite = edge;
            rightEdge.sprite = edge;
            leftEdge.raycastTarget = false;
            rightEdge.raycastTarget = false;
            leftHalf.SetActive(false);
            rightHalf.SetActive(false);
        }

        private void Update()
        {
            byte eye = sabotage.IsSpawned && sabotage.Enabled ? sabotage.LocalAmmo.BlindEye : (byte)0;
            leftHalf.SetActive(eye == 1);
            rightHalf.SetActive(eye == 2);
        }
    }
}
