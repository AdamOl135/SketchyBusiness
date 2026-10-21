using UnityEngine;

namespace Scrubble.World
{
    /// <summary>A box on the floor where avatars spawn and return to (the audience area).</summary>
    public sealed class SpawnArea : MonoBehaviour
    {
        [Tooltip("Size of the area in metres (X width, Z depth), centred on this transform.")]
        [SerializeField] private Vector2 size = new(10f, 6f);
        [Tooltip("Yaw that spawned avatars face (towards the screen).")]
        [SerializeField] private float facingYaw;

        public float FacingYaw => facingYaw;

        public Vector3 RandomPoint(System.Random random)
        {
            float x = ((float)random.NextDouble() - 0.5f) * size.x;
            float z = ((float)random.NextDouble() - 0.5f) * size.y;
            return transform.TransformPoint(new Vector3(x, 0.05f, z));
        }

        public Vector3 RandomPoint() => RandomPoint(new System.Random(Random.Range(int.MinValue, int.MaxValue)));

        public bool Contains(Vector3 worldPoint)
        {
            Vector3 local = transform.InverseTransformPoint(worldPoint);
            return Mathf.Abs(local.x) <= size.x * 0.5f && Mathf.Abs(local.z) <= size.y * 0.5f;
        }

        private void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.2f, 0.8f, 0.4f, 0.4f);
            Gizmos.matrix = transform.localToWorldMatrix;
            Gizmos.DrawCube(Vector3.zero, new Vector3(size.x, 0.05f, size.y));
        }
    }
}
