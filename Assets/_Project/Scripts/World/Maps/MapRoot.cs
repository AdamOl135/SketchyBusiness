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
        [Tooltip("Where pickups may appear (weighted by area).")]
        [SerializeField] private PickupSpawnSurface[] pickupSurfaces;

        [Header("Ambient light")]
        [SerializeField] private Color ambientSky = new(0.45f, 0.42f, 0.55f);
        [SerializeField] private Color ambientEquator = new(0.32f, 0.28f, 0.33f);
        [SerializeField] private Color ambientGround = new(0.18f, 0.14f, 0.12f);

        public Transform Screen => screen;
        public CanvasScreenDisplay ScreenDisplay => screenDisplay;
        public DrawingPodium Podium => podium;
        public SpawnArea SpawnArea => spawnArea;
        public TheaterBounds Bounds => bounds;
        public Transform OverviewPose => overviewPose;
        public TeleportZone[] StagePlaces => stagePlaces;
        public Transform CeremonyPose => ceremonyPose;
        public PickupSpawnSurface[] PickupSurfaces => pickupSurfaces;

        /// <summary>Sets the scene's ambient lighting to this map's.</summary>
        public void ApplyAmbient()
        {
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = ambientSky;
            RenderSettings.ambientEquatorColor = ambientEquator;
            RenderSettings.ambientGroundColor = ambientGround;
        }
    }
}
