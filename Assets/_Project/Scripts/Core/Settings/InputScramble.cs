using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// Reversed controls (a confusion potion hit the local player): movement and look are inverted and the drawing pointer is mirrored
    /// through the middle of the screen. Switched on and off by the world's confusion visuals; every place that reads those inputs passes
    /// them through here.
    /// </summary>
    public static class InputScramble
    {
        public static bool Active { get; set; }

        public static Vector2 Move(Vector2 value) => Active ? -value : value;

        public static Vector2 Look(Vector2 value) => Active ? -value : value;

        /// <summary>A screen position (pixels): mirrored about the centre of the screen.</summary>
        public static Vector2 Pointer(Vector2 position) => Active ? new Vector2(Screen.width - position.x, Screen.height - position.y) : position;
    }
}
