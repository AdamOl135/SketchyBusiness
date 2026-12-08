using UnityEngine;

namespace Scrubble.Networking
{
    /// <summary>
    /// The one access point to the session objects that live on the persistent NetworkManager prefab.
    /// Scene UI (menu, lobby, match) cannot hold inspector references across scenes, so it looks them up here.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class SessionServices : MonoBehaviour
    {
        [SerializeField] private NetworkSessionBehaviour session;
        [SerializeField] private LocalIdentityProviderBehaviour identity;
        [SerializeField] private SessionBrowserBehaviour browser;
        [SerializeField] private TransportConfiguratorBehaviour transport;
        [SerializeField] private SessionSceneFlow sceneFlow;
        [SerializeField] private CommandLineSessionLauncher launcher;
        [SerializeField] private SessionConfig config;

        public static SessionServices Instance { get; private set; }

        public NetworkSessionBehaviour Session => session;
        public LocalIdentityProviderBehaviour Identity => identity;
        public SessionBrowserBehaviour Browser => browser;
        public TransportConfiguratorBehaviour Transport => transport;
        public SessionSceneFlow SceneFlow => sceneFlow;
        public CommandLineSessionLauncher Launcher => launcher;
        public SessionConfig Config => config;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Debug.LogWarning("[SessionServices] Duplicate NetworkManager prefab found; destroying the newer one.");
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            Instance = this;
        }

        private void OnDestroy()
        {
            if (Instance == this)
                Instance = null;
        }
    }
}
