using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scrubble.Networking
{
    /// <summary>
    /// Development convenience: pressing Play in the Menu or Game scene without the Bootstrap scene
    /// loads Bootstrap first, so the persistent session objects always exist.
    /// </summary>
    [DefaultExecutionOrder(-1000)]
    public sealed class EnsureBootstrapped : MonoBehaviour
    {
        [SerializeField] private string bootstrapScene = "Bootstrap";

        private void Awake()
        {
            if (SessionServices.Instance == null)
                SceneManager.LoadScene(bootstrapScene);
        }
    }
}
