using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.World
{
    /// <summary>
    /// Switches the scene's post-processing (bloom, colour grading, vignette) off on the lowest quality level, so slow machines and
    /// handhelds keep their frame rate. Follows the quality level from the Settings menu.
    /// </summary>
    [RequireComponent(typeof(Volume))]
    public sealed class PostProcessQuality : MonoBehaviour
    {
        [Tooltip("Quality levels at or above this index get post-processing (level 0 is the lightest).")]
        [SerializeField] private int minimumQualityLevel = 1;

        private Volume volume;
        private int appliedLevel = -1;

        private void Awake() => volume = GetComponent<Volume>();

        private void Update()
        {
            int level = QualitySettings.GetQualityLevel();
            if (level == appliedLevel)
                return;

            appliedLevel = level;
            volume.weight = level >= minimumQualityLevel ? 1f : 0f;
        }
    }
}
