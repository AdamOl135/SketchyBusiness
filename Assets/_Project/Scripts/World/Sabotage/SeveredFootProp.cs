using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.World
{
    /// <summary>
    /// A detached cartoon foot lying on the floor after a chainsaw hit: pops outward from the avatar, spins in the air,
    /// bounces onto the ground and settles until the victim's legs regrow. Purely visual, with no colliders.
    /// </summary>
    public sealed class SeveredFootProp : MonoBehaviour
    {
        private Vector3 velocity;
        private Vector3 angularVelocity;
        private float floorY;
        private bool settled;

        private const float Gravity = 14f;
        private const float Bounce = 0.35f;
        private const float Friction = 0.55f;

        /// <summary>Clones <paramref name="sourceFoot"/> into the world and launches it sideways.</summary>
        public static GameObject Spawn(Transform sourceFoot, Vector3 outwardDirection, float floorHeight)
        {
            GameObject clone = Instantiate(sourceFoot.gameObject, sourceFoot.position, sourceFoot.rotation);
            clone.name = sourceFoot.name + " (Severed)";
            clone.transform.localScale = sourceFoot.lossyScale;
            clone.SetActive(true);

            // Make sure the local first-person victim can see their own severed feet on the floor too.
            foreach (Renderer renderer in clone.GetComponentsInChildren<Renderer>(true))
            {
                renderer.enabled = true;
                renderer.shadowCastingMode = ShadowCastingMode.On;
            }
            foreach (Collider collider in clone.GetComponentsInChildren<Collider>(true))
                Destroy(collider);

            Vector3 horiz = new Vector3(outwardDirection.x, 0f, outwardDirection.z);
            if (horiz.sqrMagnitude < 1e-4f)
                horiz = Vector3.right;
            horiz.Normalize();
            Vector3 jitter = new Vector3(Random.Range(-0.4f, 0.4f), 0f, Random.Range(-0.4f, 0.4f));

            var prop = clone.AddComponent<SeveredFootProp>();
            prop.floorY = floorHeight + 0.04f;
            prop.velocity = (horiz + jitter) * Random.Range(1.2f, 1.8f) + Vector3.up * Random.Range(1.8f, 2.5f);
            prop.angularVelocity = new Vector3(Random.Range(320f, 540f), Random.Range(-220f, 220f), Random.Range(-480f, 480f));
            return clone;
        }

        private void Update()
        {
            if (settled)
                return;

            float dt = Time.deltaTime;
            velocity.y -= Gravity * dt;
            Vector3 pos = transform.position + velocity * dt;
            transform.Rotate(angularVelocity * dt, Space.World);

            if (pos.y <= floorY)
            {
                pos.y = floorY;
                if (Mathf.Abs(velocity.y) < 0.45f)
                {
                    velocity = Vector3.zero;
                    angularVelocity = Vector3.zero;
                    settled = true;
                }
                else
                {
                    velocity.y = -velocity.y * Bounce;
                    velocity.x *= Friction;
                    velocity.z *= Friction;
                    angularVelocity *= 0.5f;
                }
            }

            transform.position = pos;
        }
    }
}
