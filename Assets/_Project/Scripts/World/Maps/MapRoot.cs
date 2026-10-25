using Scrubble.Drawing;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.World
{
    /// <summary>
    /// The root of a map prefab: points the rest of the game at the map's key places (the canvas screen, the drawing podium,
    /// where players spawn, the playable bounds, the game-over stage...). The <see cref="MapLoader"/> reads these after
    /// instantiating the map; nothing outside the prefab references its contents directly.
    /// </summary>
    public sealed class MapRoot : MonoBehaviour
    {
        [Header("Canvas")]
        [Tooltip("The quad showing the canvas. Unity's quad spans -0.5..0.5 in local X and Y.")]
        [SerializeField] private Transform screen;
        [SerializeField] private CanvasScreenDisplay screenDisplay;

        [Header("Places")]
        [SerializeField] private DrawingPodium podium;
        [SerializeField] private SpawnArea spawnArea;
        [SerializeField] private TheaterBounds bounds;
        [Tooltip("Where the camera floats before anything else claims it.")]
        [SerializeField] private Transform overviewPose;
        [Tooltip("1st, 2nd and 3rd place spots at game over.")]
        [SerializeField] private TeleportZone[] stagePlaces;
        [SerializeField] private Transform ceremonyPose;
        [Tooltip("The winners' blocks and their colliders: switched on when the game ends and off again afterwards.")]
        [SerializeField] private GameObject winnersPodium;
        [Tooltip("Where pickups may appear (weighted by area).")]
        [SerializeField] private PickupSpawnSurface[] pickupSurfaces;

        [Header("Ambient light")]
        [SerializeField] private Color ambientSky = new(0.45f, 0.42f, 0.55f);
        [SerializeField] private Color ambientEquator = new(0.32f, 0.28f, 0.33f);
        [SerializeField] private Color ambientGround = new(0.18f, 0.14f, 0.12f);

        [Header("Sky (optional)")]
        [Tooltip("A skybox for open-air maps (the ship). Empty for indoor maps, which keep the camera's plain background.")]
        [SerializeField] private Material skybox;

        public Transform Screen => screen;
        public CanvasScreenDisplay ScreenDisplay => screenDisplay;
        public DrawingPodium Podium => podium;
        public SpawnArea SpawnArea => spawnArea;
        public TheaterBounds Bounds => bounds;
        public Transform OverviewPose => overviewPose;
        public TeleportZone[] StagePlaces => stagePlaces;
        public Transform CeremonyPose => ceremonyPose;
        public GameObject WinnersPodium => winnersPodium;
        public PickupSpawnSurface[] PickupSurfaces => pickupSurfaces;

        /// <summary>The map has an open sea around it (players can be knocked into the water).</summary>
        public bool HasWater => GetComponentInChildren<WaterFollow>(true) != null;

        // The game camera's background before any map showed a sky (restored for maps without one).
        private static bool hasCameraDefaults;
        private static CameraClearFlags defaultClearFlags;
        private static Color defaultBackground;

        /// <summary>Sets the scene's ambient lighting (and sky, if the map has one) to this map's.</summary>
        public void ApplyAmbient()
        {
            RenderSettings.skybox = skybox;
            if (skybox != null)
            {
                // Open sky: light and reflections come from the skybox itself.
                RenderSettings.ambientMode = AmbientMode.Skybox;
                RenderSettings.defaultReflectionMode = DefaultReflectionMode.Skybox;
            }
            else
            {
                RenderSettings.ambientMode = AmbientMode.Trilight;
                RenderSettings.ambientSkyColor = ambientSky;
                RenderSettings.ambientEquatorColor = ambientEquator;
                RenderSettings.ambientGroundColor = ambientGround;
            }

            Camera camera = Camera.main;
            if (camera != null)
            {
                if (!hasCameraDefaults)
                {
                    hasCameraDefaults = true;
                    defaultClearFlags = camera.clearFlags;
                    defaultBackground = camera.backgroundColor;
                }
                camera.clearFlags = skybox != null ? CameraClearFlags.Skybox : defaultClearFlags;
                camera.backgroundColor = defaultBackground;
            }

            if (skybox != null)
                DynamicGI.UpdateEnvironment();
        }
    }
}
