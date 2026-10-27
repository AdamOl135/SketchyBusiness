using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The Customize preview's turn: it spins by itself until the player turns it by hand (a drag or the right stick); from then on it stays
    /// where they put it until <see cref="Spin"/> starts it again. Pure maths on a yaw angle, so it is unit-testable.
    /// </summary>
    public sealed class PreviewTurntable
    {
        /// <summary>Degrees the character turns per pixel dragged: dragging across the 400 px wide preview is one full turn.</summary>
        public const float DegreesPerPixel = 0.9f;

        private readonly float autoDegreesPerSecond;

        public PreviewTurntable(float startYaw, float autoDegreesPerSecond)
        {
            Yaw = Wrap(startYaw);
            this.autoDegreesPerSecond = autoDegreesPerSecond;
        }

        /// <summary>The character's turn in degrees, 0 to 360.</summary>
        public float Yaw { get; private set; }

        /// <summary>It turns by itself.</summary>
        public bool AutoSpin { get; private set; } = true;

        public void Tick(float deltaSeconds)
        {
            if (AutoSpin)
                Yaw = Wrap(Yaw + autoDegreesPerSecond * deltaSeconds);
        }

        /// <summary>Turns it by hand by this many degrees; the automatic spin stops.</summary>
        public void Turn(float degrees)
        {
            AutoSpin = false;
            Yaw = Wrap(Yaw + degrees);
        }

        /// <summary>A drag of this many pixels to the right: the front of the character follows the pointer (the camera looks at its face).</summary>
        public void Drag(float pixelsRight) => Turn(-pixelsRight * DegreesPerPixel);

        /// <summary>Starts the automatic spin again.</summary>
        public void Spin() => AutoSpin = true;

        /// <summary>Back to a view and the automatic spin (the panel was opened).</summary>
        public void Reset(float yaw)
        {
            Yaw = Wrap(yaw);
            AutoSpin = true;
        }

        public static float Wrap(float degrees) => Mathf.Repeat(degrees, 360f);
    }
}
