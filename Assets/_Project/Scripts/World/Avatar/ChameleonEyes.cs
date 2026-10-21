using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Chameleon-style turret eyes: each eye swivels on its own to a new random direction every so often.
    /// Purely cosmetic and local (no network traffic), so every machine sees its own wandering gaze.
    /// </summary>
    public sealed class ChameleonEyes : MonoBehaviour
    {
        [SerializeField] private Transform leftEye;
        [SerializeField] private Transform rightEye;
        [SerializeField] private Vector2 yawRange = new(-35f, 35f);
        [SerializeField] private Vector2 pitchRange = new(-18f, 15f);
        [Tooltip("Seconds between glances (random in this range).")]
        [SerializeField] private Vector2 glanceInterval = new(0.6f, 2.2f);
        [SerializeField] private float turnSpeed = 10f;

        private Eye left;
        private Eye right;

        private struct Eye
        {
            public Transform Pivot;
            public Quaternion Rest;
            public Quaternion Target;
            public float NextGlance;
        }

        private void Awake()
        {
            left = Create(leftEye);
            right = Create(rightEye);
        }

        private Eye Create(Transform pivot) => new()
        {
            Pivot = pivot,
            Rest = pivot != null ? pivot.localRotation : Quaternion.identity,
            Target = Quaternion.identity,
            NextGlance = Random.Range(0f, glanceInterval.y)
        };

        private void Update()
        {
            Step(ref left, -1f);
            Step(ref right, 1f);
        }

        private void Step(ref Eye eye, float side)
        {
            if (eye.Pivot == null)
                return;

            if (Time.time >= eye.NextGlance)
            {
                eye.NextGlance = Time.time + Random.Range(glanceInterval.x, glanceInterval.y);
                // Each eye favours its own side, like a chameleon scanning both ways at once.
                float yaw = Random.Range(yawRange.x, yawRange.y) * 0.7f + side * yawRange.y * 0.3f;
                eye.Target = Quaternion.Euler(Random.Range(pitchRange.x, pitchRange.y), yaw, 0f);
            }

            float t = 1f - Mathf.Exp(-turnSpeed * Time.deltaTime);
            eye.Pivot.localRotation = Quaternion.Slerp(eye.Pivot.localRotation, eye.Rest * eye.Target, t);
        }
    }
}
