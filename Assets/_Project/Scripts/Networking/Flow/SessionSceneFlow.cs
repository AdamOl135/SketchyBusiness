using Unity.Netcode;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Scrubble.Networking
{
    /// <summary>
    /// Moves between the offline menu and the networked game scene. The host loads the game scene through
    /// Netcode's scene management, which also pulls every joining client (including mid-round joiners) into
    /// it; when a session ends for any reason, everyone returns to the menu locally.
    /// </summary>
    public sealed class SessionSceneFlow : MonoBehaviour
    {
        [SerializeField] private NetworkSessionBehaviour session;
        [SerializeField] private NetworkManager networkManager;
        [SerializeField] private string menuScene = "Menu";
        [SerializeField] private string gameScene = "Game";

        private bool isQuitting;

        public string MenuScene => menuScene;

        private void OnEnable()
        {
            session.StateChanged += HandleStateChanged;
            session.SessionEnded += HandleSessionEnded;
        }

        private void OnDisable()
        {
            session.StateChanged -= HandleStateChanged;
            session.SessionEnded -= HandleSessionEnded;
        }

        private void OnApplicationQuit() => isQuitting = true;

        private void HandleStateChanged(SessionState state)
        {
            if (state != SessionState.Connected || !session.IsHost)
                return;

            SceneEventProgressStatus status = networkManager.SceneManager.LoadScene(gameScene, LoadSceneMode.Single);
            if (status != SceneEventProgressStatus.Started)
            {
                Debug.LogError($"[SceneFlow] Could not load '{gameScene}': {status}");
                session.Leave();
            }
        }

        private void HandleSessionEnded(SessionEndInfo info)
        {
            if (isQuitting)
                return;

            if (SceneManager.GetActiveScene().name != menuScene)
                SceneManager.LoadScene(menuScene);
        }
    }
}
