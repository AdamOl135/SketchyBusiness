using System.Collections.Generic;
using Scrubble.Core;
using UnityEngine;

namespace Scrubble.Game
{
    /// <summary>The bat's geometry: who a swing reaches, and which way a hit sends them. Pure maths, unit-testable.</summary>
    public static class BatSwing
    {
        public readonly struct Candidate
        {
            public readonly PlayerId Player;
            public readonly Vector3 Position;

            public Candidate(PlayerId player, Vector3 position)
            {
                Player = player;
                Position = position;
            }
        }

        /// <summary>
        /// The nearest candidate within <paramref name="reach"/> metres (horizontally), within
        /// <paramref name="maxVerticalDistance"/> metres vertically, and within
        /// <paramref name="halfAngleDegrees"/> of <paramref name="forward"/> (horizontal). Returns false if the
        /// swing hits no one.
        /// </summary>
        public static bool TryPickTarget(Vector3 origin, Vector3 forward, IReadOnlyList<Candidate> candidates, float reach,
            float halfAngleDegrees, out PlayerId target, float maxVerticalDistance = 2.25f)
        {
            target = default;
            forward.y = 0f;
            if (forward.sqrMagnitude < 1e-6f)
                return false;
            forward.Normalize();

            float best = float.MaxValue;
            float minDot = Mathf.Cos(halfAngleDegrees * Mathf.Deg2Rad);
            foreach (Candidate candidate in candidates)
            {
                Vector3 offset = candidate.Position - origin;
                if (Mathf.Abs(offset.y) > maxVerticalDistance)
                    continue;
                offset.y = 0f;
                float distance = offset.magnitude;
                if (distance > reach || distance >= best)
                    continue;

                // Someone right next to the swinger counts even if the angle is off.
                bool inCone = distance < 0.35f || Vector3.Dot(offset / distance, forward) >= minDot;
                if (!inCone)
                    continue;

                best = distance;
                target = candidate.Player;
            }
            return target.IsValid;
        }

        /// <summary>A hit knocks the victim sideways: to the swinger's left (a right-handed swing sweeps that way).</summary>
        public static Vector3 KnockbackDirection(Vector3 swingerForward)
        {
            swingerForward.y = 0f;
            if (swingerForward.sqrMagnitude < 1e-6f)
                swingerForward = Vector3.forward;
            return Vector3.Cross(swingerForward.normalized, Vector3.up);
        }
    }
}
