using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Local side of "it's your turn to draw": moves your avatar onto the podium, locks movement and switches
    /// the camera to the screen while you choose and draw; sends you back to the audience afterwards.
    /// The owner moves its own avatar (owner-authoritative movement), so this runs on the drawer's machine.
    /// </summary>
    public sealed class DrawerStation : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MapLoader maps;
        [SerializeField] private CameraModeController cameraController;

        private NetworkSessionBehaviour session;
        private bool atStation;

        private void OnEnable()
        {
            state.Changed += Refresh;
            PlayerAvatar.LocalSpawned += HandleLocalSpawned;
        }

        private void OnDisable()
        {
            state.Changed -= Refresh;
            PlayerAvatar.LocalSpawned -= HandleLocalSpawned;
        }

        private void Start()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            Refresh();
        }

        private void HandleLocalSpawned(PlayerAvatar avatar) => Refresh();

        private void Refresh()
        {
            PlayerAvatar avatar = PlayerAvatar.Local;
            if (avatar == null || session == null)
                return;

            bool shouldDraw = state.IsActive && state.Drawer == session.LocalPlayerId &&
                              (state.Phase == MatchPhase.ChoosingWord || state.Phase == MatchPhase.Drawing);

            if (shouldDraw && !atStation)
            {
                DrawingPodium podium = maps.Current.Podium;
                Transform stand = podium.StandPoint;
                avatar.Motor.Teleport(stand.position, stand.eulerAngles.y);
                avatar.Motor.Locked = true;
                cameraController.EnterDrawing(podium.CameraPose);
                atStation = true;
            }
            else if (!shouldDraw && atStation)
            {
                avatar.Motor.Locked = false;
                SpawnArea spawnArea = maps.Current.SpawnArea;
                avatar.Motor.Teleport(spawnArea.RandomPoint(), spawnArea.FacingYaw);
                cameraController.ExitDrawing();
                atStation = false;
            }
        }
    }
}
