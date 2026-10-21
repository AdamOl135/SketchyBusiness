using UnityEngine;

namespace Scrubble.Gameplay
{
    /// <summary>
    /// Ballistic arc shared by the host's hit test and every client's visuals, so all machines see the same flight.
    /// </summary>
    public static class ThrowArc
    {
        public static Vector3 Position(Vector3 origin, Vector3 velocity, float gravity, float time) =>
            origin + velocity * time + 0.5f * gravity * time * time * Vector3.down;

        /// <summary>
        /// Launch velocity that lands exactly on <paramref name="target"/>. The flight time grows with horizontal
        /// distance (<paramref name="speed"/> m/s), clamped, so far throws lob higher and give the victim time to dodge.
        /// </summary>
        public static Vector3 Solve(Vector3 origin, Vector3 target, float gravity, float speed, float minFlightSeconds,
            float maxFlightSeconds, out float flightSeconds)
        {
            Vector3 delta = target - origin;
            float horizontal = new Vector2(delta.x, delta.z).magnitude;
            flightSeconds = Mathf.Clamp(horizontal / Mathf.Max(0.1f, speed), minFlightSeconds, maxFlightSeconds);
            return delta / flightSeconds + 0.5f * gravity * flightSeconds * Vector3.up;
        }
    }
}
