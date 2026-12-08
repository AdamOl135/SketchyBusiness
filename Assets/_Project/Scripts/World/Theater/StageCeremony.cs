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
    /// top three players moves their own avatar onto their podium place (owner-authoritative movement). The podium itself
    /// (<see cref="MapRoot.WinnersPodium"/>) only exists while the game is over. Back in the lobby, they return to the audience.
    /// </summary>
    public sealed class StageCeremony : MonoBehaviour
    {
        [SerializeField] private MatchNetworkState state;
        [SerializeField] private MatchRoster roster;
        [SerializeField] private CameraModeController cameraController;
        [SerializeField] private CameraRigConfig cameraConfig;
        [SerializeField] private MapLoader maps;

        private readonly List<(PlayerId, int)> scores = new();
        private NetworkSessionBehaviour session;
        private bool viewing;
        private int stagedPlace = -1;
        private bool checkedPodiumClear;

        private void OnEnable()
        {
            state.Changed += Refresh;
            roster.Changed += Refresh;
            PlayerAvatar.LocalSpawned += HandleLocalSpawned;
        }

        private void OnDisable()
        {
            state.Changed -= Refresh;
            roster.Changed -= Refresh;
            PlayerAvatar.LocalSpawned -= HandleLocalSpawned;
        }

        private void Start()
        {
            session = SessionServices.Instance != null ? SessionServices.Instance.Session : null;
            Refresh();
        }

        private void HandleLocalSpawned(PlayerAvatar _) => Refresh();

        /// <summary>The winners' podium stands from the end of the game until the next lobby.</summary>
        public static bool ShowsPodium(bool matchActive, MatchPhase phase) => matchActive && phase == MatchPhase.GameOver;

        private void Refresh()
        {
            bool gameOver = ShowsPodium(state.IsActive, state.Phase);
            ShowPodium(gameOver);
            if (!gameOver)
                checkedPodiumClear = false;

            if (gameOver && !viewing)
            {
                cameraController.HoldPose(maps.Current.CeremonyPose, cameraConfig.FollowFieldOfView);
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
            if (gameOver && place < 0 && !checkedPodiumClear)
            {
                checkedPodiumClear = true;
                if (maps.Current.WinnersPodium != null && IsOnPodium(local.transform.position))
                {
                    // Someone was standing where the podium rises (or spawned into it): back to the audience instead of inside a block.
                    SpawnArea audience = maps.Current.SpawnArea;
                    local.Motor.Teleport(audience.RandomPoint(), audience.FacingYaw);
                }
            }

            if (place >= 0 && place != stagedPlace)
            {
                TeleportZone spot = maps.Current.StagePlaces[place];
                local.Motor.Teleport(spot.Position, spot.FacingYaw);
                local.Motor.Locked = true;
                stagedPlace = place;
            }
            else if (place < 0 && stagedPlace >= 0)
            {
                local.Motor.Locked = false;
                SpawnArea spawnArea = maps.Current.SpawnArea;
                local.Motor.Teleport(spawnArea.RandomPoint(), spawnArea.FacingYaw);
                stagedPlace = -1;
            }
        }

        /// <summary>Raises or removes the map's podium; true when it has just appeared.</summary>
        private bool ShowPodium(bool shown)
        {
            GameObject podium = maps.Current.WinnersPodium;
            if (podium == null || podium.activeSelf == shown)
                return false;

            podium.SetActive(shown);
            return shown;
        }

        private bool IsOnPodium(Vector3 position)
        {
            foreach (Collider block in maps.Current.WinnersPodium.GetComponentsInChildren<Collider>())
            {
                Bounds bounds = block.bounds;
                bounds.Expand(Vector3.one); // An avatar's width on every side.
                if (bounds.Contains(position))
                    return true;
            }
            return false;
        }

        /// <summary>0-based podium place among the top finishers, or -1.</summary>
        private int PlaceOf(PlayerId player)
        {
            scores.Clear();
            foreach (RosterEntry entry in roster.Entries)
                scores.Add((entry.PlayerId, entry.Score));

            List<Standing> standings = ScoreBoard.Rank(scores);
            TeleportZone[] places = maps.Current.StagePlaces;
            for (int i = 0; i < standings.Count && i < places.Length; i++)
            {
                if (standings[i].Player == player)
                    return i;
            }
            return -1;
        }
    }
}
