using System.Collections.Generic;
using Scrubble.Core;
using Scrubble.Game;
using Scrubble.Gameplay;
using Scrubble.Networking;
using UnityEngine;

namespace Scrubble.World
{
    /// <summary>
    /// Game-over ceremony, run locally on every machine: everyone's camera faces the stage, and each of the
    /// top three players moves their own avatar onto their podium place (owner-authoritative movement).
    /// Back in the lobby, they return to the audience.
    /// </summary>
    public sealed class StageCeremony : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private CameraRigConfig cameraConfig;
        [Tooltip("Camera pose looking at the stage.")]
        [SerializeField] private Transform cameraPose;
        [Tooltip("1st, 2nd, 3rd place spots on the stage.")]
        [SerializeField] private TeleportZone[] places;
        [SerializeField] private SpawnArea spawnArea;

        private readonly List<(PlayerId, int)> scores = new();
        private NetworkSessionBehaviour session;
        private bool viewing;
        private bool onStage;

        private void OnEnable()
        {
            state.Changed += Refresh;
            roster.Changed += Refresh;
        }

        private void OnDisable()
        {
            state.Changed -= Refresh;
            roster.Changed -= Refresh;
        }

        private void Start()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
        }

        private void Refresh()
        {
            bool gameOver = state.IsActive && state.Phase == MatchPhase.GameOver;

            if (gameOver && !viewing)
            {
                cameraController.HoldPose(cameraPose, cameraConfig.FollowFieldOfView);
                viewing = true;
            }
            else if (!gameOver && viewing)
            {
                cameraController.ReleasePose();
                viewing = false;
            }

            PlayerAvatar local = PlayerAvatar.Local;
            if (local == null || session == null)
                return;

            int place = gameOver ? PlaceOf(session.LocalPlayerId) : -1;
            if (place >= 0 && !onStage)
            {
                local.Motor.Teleport(places[place].Position, places[place].FacingYaw);
                local.Motor.Locked = true;
                onStage = true;
            }
            else if (place < 0 && onStage)
            {
                local.Motor.Locked = false;
                local.Motor.Teleport(spawnArea.RandomPoint(), spawnArea.FacingYaw);
                onStage = false;
            }
        }

        /// <summary>0-based podium place among the top finishers, or -1.</summary>
        private int PlaceOf(PlayerId player)
        {
            scores.Clear();
            foreach (RosterEntry entry in roster.Entries)
                scores.Add((entry.PlayerId, entry.Score));

            List<Standing> standings = ScoreBoard.Rank(scores);
            for (int i = 0; i < standings.Count && i < places.Length; i++)
            {
                if (standings[i].Player == player)
                    return i;
            }
            return -1;
        }
    }
}
