using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// How far a knocked-over avatar has fallen (0 standing, 1 flat on the ground) over a tumble: it falls quickly,
    /// lies there, and gets back up over the last stretch. Shared by the avatar's body animation, the owner's movement
    /// lock and the first-person camera, so they all agree.
    /// </summary>
    public static class TumbleCurve
    {
        public const float FallSeconds = 0.25f;
        public const float GetUpSeconds = 0.6f;

        public static float Blend(float elapsed, float total)
        {
            if (elapsed <= 0f || elapsed >= total)
                return 0f;

            float falling = Mathf.Clamp01(elapsed / FallSeconds);
            float rising = Mathf.Clamp01((total - elapsed) / GetUpSeconds);
            // Ease both ends: quick drop, slow settle when standing up.
            return Mathf.SmoothStep(0f, 1f, Mathf.Min(falling, rising));
        }
    }
}
