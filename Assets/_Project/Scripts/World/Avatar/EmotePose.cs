using Scrubble.Game;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// The body language of each emote as pure maths: offsets and rotations to add on top of the avatar's normal pose at time
    /// <c>t</c> of an emote lasting <c>duration</c> seconds. Everything eases in and out (the dance spins exactly twice), so an
    /// emote starts and ends at the rest pose. Arm angles are local Euler rotations applied after the normal arm pose
    /// (negative X raises an arm forward and up, Z spreads it away from the body).
    /// </summary>
    public struct EmotePose
    {
        public Vector3 BodyOffset;
        public Vector3 BodyEuler;
        public Vector3 BodyScale;
        public Vector3 LeftArmEuler;
        public Vector3 RightArmEuler;

        public static readonly EmotePose Rest = new() { BodyScale = Vector3.one };

        private const float EaseIn = 0.15f;
        private const float EaseOut = 0.3f;

        /// <summary>0 at the ends, 1 in the middle (smooth).</summary>
        public static float Envelope(float t, float duration)
        {
            if (duration <= 0f || t <= 0f || t >= duration)
                return 0f;
            float e = Mathf.Min(t / EaseIn, (duration - t) / EaseOut);
            return Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(e));
        }

        public static EmotePose Evaluate(EmoteKind kind, float t, float duration)
        {
            float e = Envelope(t, duration);
            EmotePose pose = Rest;
            if (e <= 0f)
                return pose;

            switch (kind)
            {
                case EmoteKind.Hello: // Right arm up, waving.
                    // Raised and out to the side, so the wave reads from the front too (a straight-ahead arm points at the viewer and hides).
                    pose.RightArmEuler = new Vector3(-150f + 18f * Mathf.Sin(t * 16f), 0f, 40f) * e;
                    pose.BodyEuler = new Vector3(0f, 0f, Mathf.Sin(t * 3f) * 3f * e);
                    break;
                case EmoteKind.Laugh: // Shaking with laughter.
                    pose.BodyOffset = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 17f)) * 0.1f * e, 0f);
                    pose.BodyEuler = new Vector3(0f, 0f, Mathf.Sin(t * 17f) * 5f * e);
                    pose.LeftArmEuler = new Vector3(-25f, 0f, 10f) * e;
                    pose.RightArmEuler = new Vector3(-25f, 0f, -10f) * e;
                    break;
                case EmoteKind.Love: // A hug and a heartbeat.
                    pose.BodyScale = Vector3.one * (1f + 0.07f * Mathf.Sin(t * 9f) * e);
                    pose.LeftArmEuler = new Vector3(-70f, 0f, -35f) * e;
                    pose.RightArmEuler = new Vector3(-70f, 0f, 35f) * e;
                    break;
                case EmoteKind.Cheer: // Both arms up, hopping.
                    pose.BodyOffset = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 7f)) * 0.18f * e, 0f);
                    pose.LeftArmEuler = new Vector3(-165f + 15f * Mathf.Sin(t * 10f), 0f, 12f) * e;
                    pose.RightArmEuler = new Vector3(-165f - 15f * Mathf.Sin(t * 10f), 0f, -12f) * e;
                    break;
                case EmoteKind.Sad: // Slumped, swaying slowly.
                    pose.BodyOffset = new Vector3(0f, -0.03f * e, 0f);
                    pose.BodyEuler = new Vector3(16f * e, 0f, Mathf.Sin(t * 2.2f) * 3f * e);
                    pose.BodyScale = new Vector3(1f, 1f - 0.07f * e, 1f);
                    pose.LeftArmEuler = new Vector3(8f, 0f, 12f) * e;
                    pose.RightArmEuler = new Vector3(8f, 0f, -12f) * e;
                    break;
                case EmoteKind.Angry: // Trembling with fists out.
                    pose.BodyOffset = new Vector3(Mathf.Sin(t * 45f) * 0.015f * e, 0f, 0f);
                    pose.BodyEuler = new Vector3(0f, 0f, Mathf.Sin(t * 22f) * 4f * e);
                    pose.BodyScale = Vector3.one * (1f + 0.05f * Mathf.Abs(Mathf.Sin(t * 10f)) * e);
                    pose.LeftArmEuler = new Vector3(-35f, 0f, 25f) * e;
                    pose.RightArmEuler = new Vector3(-35f, 0f, -25f) * e;
                    break;
                case EmoteKind.Huh: // Puzzled: tilting from side to side, a hand to the chin.
                    pose.BodyEuler = new Vector3(0f, Mathf.Sin(t * 1.6f) * 20f * e, Mathf.Sin(t * 3.2f) * 13f * e);
                    pose.RightArmEuler = new Vector3(-100f, 0f, -10f) * e;
                    break;
                case EmoteKind.Dance: // Two full spins with a bounce and swinging arms.
                    pose.BodyEuler = new Vector3(0f, Mathf.SmoothStep(0f, 720f, Mathf.Clamp01(t / duration)), 0f);
                    pose.BodyOffset = new Vector3(0f, Mathf.Abs(Mathf.Sin(t * 9f)) * 0.12f * e, 0f);
                    pose.LeftArmEuler = new Vector3(-120f + 40f * Mathf.Sin(t * 9f), 0f, 15f) * e;
                    pose.RightArmEuler = new Vector3(-120f - 40f * Mathf.Sin(t * 9f), 0f, -15f) * e;
                    break;
            }
            return pose;
        }
    }
}
