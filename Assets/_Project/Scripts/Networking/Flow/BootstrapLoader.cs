using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scrubble.Networking
{
    /// <summary>
    /// Lives in the Bootstrap scene (build index 0), which holds the persistent NetworkManager prefab.
    /// Loading it once and then the menu avoids duplicate NetworkManagers when players return to the menu.
    /// </summary>
    public sealed class BootstrapLoader : MonoBehaviour
    {
        [SerializeField] private string firstScene = "Menu";

        private void Start()
        {
            SceneManager.LoadScene(firstScene);
        }
    }
}
