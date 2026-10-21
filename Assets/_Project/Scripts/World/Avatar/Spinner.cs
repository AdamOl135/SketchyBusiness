using UnityEngine;

namespace Scrubble.World
{
    /// <summary>Spins a part around its local axis (accessory propellers and the like).</summary>
    public sealed class Spinner : MonoBehaviour
    {
        [SerializeField] private Vector3 axis = Vector3.up;
        [SerializeField] private float degreesPerSecond = 540f;

        private void Update() => transform.Rotate(axis, degreesPerSecond * Time.deltaTime, Space.Self);
    }
}
