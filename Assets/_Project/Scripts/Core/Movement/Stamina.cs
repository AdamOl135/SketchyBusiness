using UnityEngine;

namespace Scrubble.Core
{
    /// <summary>
    /// Sprint stamina (0..1). Sprinting drains it; after a short rest it refills. Once it runs out, sprinting stays
    /// locked until it has refilled past a threshold, so players can't flicker on and off at zero.
    /// Pure logic with explicit time steps, so it is unit-testable.
    /// </summary>
    public sealed class Stamina
    {
        private readonly float drainPerSecond;
        private readonly float refillPerSecond;
        private readonly float refillDelaySeconds;
        private readonly float resumeThreshold;
        private float untilRefill;

        /// <param name="sprintSeconds">How long a full bar lasts while sprinting.</param>
        /// <param name="refillSeconds">How long an empty bar takes to fill once refilling has started.</param>
        /// <param name="refillDelaySeconds">Rest time after sprinting before the bar starts refilling.</param>
        /// <param name="resumeThreshold">After running out, the bar must reach this much before sprinting is allowed again.</param>
        public Stamina(float sprintSeconds, float refillSeconds, float refillDelaySeconds, float resumeThreshold)
        {
            drainPerSecond = 1f / Mathf.Max(0.01f, sprintSeconds);
            refillPerSecond = 1f / Mathf.Max(0.01f, refillSeconds);
            this.refillDelaySeconds = Mathf.Max(0f, refillDelaySeconds);
            this.resumeThreshold = Mathf.Clamp01(resumeThreshold);
            Value = 1f;
        }

        /// <summary>Current stamina from 0 (empty) to 1 (full).</summary>
        public float Value { get; private set; }

        /// <summary>Ran out and has not yet refilled past the threshold.</summary>
        public bool Exhausted { get; private set; }

        public bool IsFull => Value >= 1f;

        /// <summary>True while the bar is in use (below full or draining), for showing it on the HUD.</summary>
        public bool InUse => Value < 1f;

        public bool CanSprint => !Exhausted && Value > 0f;

        /// <summary>Advances by <paramref name="deltaSeconds"/>. Returns true if the player is sprinting this step.</summary>
        public bool Tick(float deltaSeconds, bool wantsSprint)
        {
            bool sprinting = wantsSprint && CanSprint;
            if (sprinting)
            {
                Value = Mathf.Max(0f, Value - drainPerSecond * deltaSeconds);
                untilRefill = refillDelaySeconds;
                if (Value <= 0f)
                    Exhausted = true;
                return true;
            }

            if (untilRefill > 0f)
            {
                // Time beyond the rest delay (a long frame) still counts towards refilling.
                float resting = Mathf.Min(untilRefill, deltaSeconds);
                untilRefill -= resting;
                deltaSeconds -= resting;
                if (deltaSeconds <= 0f)
                    return false;
            }

            Value = Mathf.Min(1f, Value + refillPerSecond * deltaSeconds);
            if (Exhausted && Value >= resumeThreshold)
                Exhausted = false;
            return false;
        }

        /// <summary>Full bar and no lockout (a new turn, a teleport to the podium).</summary>
        public void Reset()
        {
            Value = 1f;
            Exhausted = false;
            untilRefill = 0f;
        }
    }
}
