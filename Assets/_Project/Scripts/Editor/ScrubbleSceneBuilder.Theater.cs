using Scrubble.Drawing;
using Scrubble.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Placeholder theater built from boxes: floor, walls, stage, the big canvas screen, the drawing podium,
    /// and benches along the sides of the audience floor. Units are metres; the screen is at +Z facing the
    /// audience at -Z.
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const float RoomWidth = 24f;
        private const float RoomDepth = 30f;
        private const float WallHeight = 10f;
        private const float StageHeight = 1f;
        private const float StageDepth = 5f;
        private const float ScreenWidth = 9.6f;
        private const float ScreenHeight = 7.2f;
        private const float ScreenCenterY = 5.2f;
        private const float ScreenZ = 14.6f;
        private const float PodiumZ = 6.4f;
        /// <summary>Matches CameraRigConfig's first-person eye height, so the drawer's view is their avatar's eyes.</summary>
        private const float DrawerEyeHeight = 1f;

        private struct TheaterRefs
        {
            public Transform Screen;
            public DrawingPodium Podium;
            public SpawnArea SpawnArea;
            public TheaterBounds Bounds;
            public Transform OverviewPose;
            public TeleportZone[] StagePlaces;
            public Transform CeremonyPose;
            public PickupSpawnSurface[] PickupSurfaces;
            public int EnvironmentLayer;
        }

        private static TheaterRefs BuildTheater(CanvasSurface surface)
        {
            int environmentLayer = EnsureLayer(EnvironmentLayerName);
            Material floor = ToonMaterial("Toon_Floor", new Color(0.36f, 0.27f, 0.22f));
            Material wall = ToonMaterial("Toon_Wall", new Color(0.24f, 0.2f, 0.3f));
            Material stage = ToonMaterial("Toon_Stage", new Color(0.45f, 0.18f, 0.2f));
            Material wood = ToonMaterial("Toon_Wood", new Color(0.55f, 0.38f, 0.24f));
            Material frame = ToonMaterial("Toon_Frame", new Color(0.1f, 0.1f, 0.12f));

            var root = new GameObject("Theater").transform;

            // Room shell.
            Box("Floor", root, new Vector3(0f, -0.1f, 0f), new Vector3(RoomWidth, 0.2f, RoomDepth), floor);
            Box("Back Wall", root, new Vector3(0f, WallHeight * 0.5f, RoomDepth * 0.5f), new Vector3(RoomWidth, WallHeight, 0.4f), wall);
            Box("Front Wall", root, new Vector3(0f, WallHeight * 0.5f, -RoomDepth * 0.5f), new Vector3(RoomWidth, WallHeight, 0.4f), wall);
            Box("Left Wall", root, new Vector3(-RoomWidth * 0.5f, WallHeight * 0.5f, 0f), new Vector3(0.4f, WallHeight, RoomDepth), wall);
            Box("Right Wall", root, new Vector3(RoomWidth * 0.5f, WallHeight * 0.5f, 0f), new Vector3(0.4f, WallHeight, RoomDepth), wall);
            Box("Ceiling", root, new Vector3(0f, WallHeight, 0f), new Vector3(RoomWidth, 0.2f, RoomDepth), wall);

            // Stage and screen.
            float stageZ = RoomDepth * 0.5f - StageDepth * 0.5f;
            Box("Stage", root, new Vector3(0f, StageHeight * 0.5f, stageZ), new Vector3(16f, StageHeight, StageDepth), stage);
            Box("Screen Frame", root, new Vector3(0f, ScreenCenterY, ScreenZ + 0.12f), new Vector3(ScreenWidth + 0.6f, ScreenHeight + 0.6f, 0.15f), frame);

            GameObject screen = GameObject.CreatePrimitive(PrimitiveType.Quad);
            screen.name = "Canvas Screen";
            Object.DestroyImmediate(screen.GetComponent<Collider>());
            screen.transform.SetParent(root, false);
            screen.transform.localPosition = new Vector3(0f, ScreenCenterY, ScreenZ);
            screen.transform.localScale = new Vector3(ScreenWidth, ScreenHeight, 1f);
            var screenRenderer = screen.GetComponent<MeshRenderer>();
            screenRenderer.sharedMaterial = ScreenMaterial();
            screenRenderer.shadowCastingMode = ShadowCastingMode.Off;
            var display = screen.AddComponent<CanvasScreenDisplay>();
            Wire(display, ("surface", surface));

            // Winners' podium on the stage: 1st in the middle (tallest), 2nd left, 3rd right, facing the audience.
            Material gold = ToonMaterial("Toon_PodiumGold", new Color(0.92f, 0.75f, 0.25f));
            Material silver = ToonMaterial("Toon_PodiumSilver", new Color(0.75f, 0.78f, 0.82f));
            Material bronze = ToonMaterial("Toon_PodiumBronze", new Color(0.72f, 0.45f, 0.25f));
            var places = new TeleportZone[3];
            (float x, float height, Material material)[] blocks = { (0f, 0.6f, gold), (-2.2f, 0.4f, silver), (2.2f, 0.2f, bronze) };
            for (int i = 0; i < blocks.Length; i++)
            {
                (float x, float height, Material material) = blocks[i];
                const float placeZ = 11.5f;
                Box($"Place {i + 1} Block", root, new Vector3(x, StageHeight + height * 0.5f, placeZ), new Vector3(1.6f, height, 1.6f), material);
                var place = new GameObject($"Place {i + 1}").AddComponent<TeleportZone>();
                place.transform.SetParent(root, false);
                place.transform.localPosition = new Vector3(x, StageHeight + height + 0.05f, placeZ);
                place.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                places[i] = place;
            }
            // Aimed below the podium so the winners sit in the upper half, above the standings banner.
            Transform ceremonyPose = Pivot("Ceremony Pose", root, new Vector3(0f, 2.6f, 5f));
            ceremonyPose.LookAt(new Vector3(0f, -0.4f, 11.5f));

            // Podium: the drawer stands here; the camera frames the screen from just above.
            var podium = new GameObject("Drawing Podium").AddComponent<DrawingPodium>();
            podium.transform.SetParent(root, false);
            podium.transform.localPosition = new Vector3(0f, 0f, PodiumZ);
            Transform stand = Pivot("Stand Point", podium.transform, Vector3.zero);
            // First person: the drawer's own eyes (eye height from CameraRigConfig), looking up at the middle of the screen.
            Transform cameraPose = Pivot("Camera Pose", podium.transform, new Vector3(0f, DrawerEyeHeight, 0f));
            cameraPose.LookAt(new Vector3(0f, ScreenCenterY, ScreenZ));
            Box("Lectern", podium.transform, new Vector3(0f, 0.5f, 0.9f), new Vector3(0.9f, 1f, 0.5f), wood);
            Wire(podium, ("standPoint", stand), ("cameraPose", cameraPose));

            // Audience benches along the sides, keeping a central aisle free for spawning.
            for (int row = 0; row < 4; row++)
            {
                float z = -1f - row * 3f;
                Box($"Bench L{row + 1}", root, new Vector3(-7f, 0.225f, z), new Vector3(7f, 0.45f, 0.7f), wood);
                Box($"Bench R{row + 1}", root, new Vector3(7f, 0.225f, z), new Vector3(7f, 0.45f, 0.7f), wood);
            }

            // The central aisle between the bench rows, so nobody spawns on a bench.
            var spawn = new GameObject("Spawn Area").AddComponent<SpawnArea>();
            spawn.transform.SetParent(root, false);
            spawn.transform.localPosition = new Vector3(0f, 0f, -5.5f);
            SetVector2(spawn, "size", new Vector2(5f, 9f));

            // Pickups may appear anywhere on the audience floor (the spawner keeps them off benches and walls).
            var floorSurface = new GameObject("Pickup Surface (Floor)").AddComponent<PickupSpawnSurface>();
            floorSurface.transform.SetParent(root, false);
            floorSurface.transform.localPosition = new Vector3(0f, 0f, -2.5f);
            SetVector2(floorSurface, "size", new Vector2(RoomWidth - 3f, 23f));

            var bounds = new GameObject("Theater Bounds").AddComponent<TheaterBounds>();
            bounds.transform.SetParent(root, false);

            Transform overview = Pivot("Overview Pose", root, new Vector3(0f, 7f, -13f));
            overview.LookAt(screen.transform.position);

            // Lighting: soft key light plus a spotlight on the screen frame area.
            var sun = new GameObject("Key Light").AddComponent<Light>();
            sun.type = LightType.Directional;
            sun.intensity = 1.1f;
            sun.color = new Color(1f, 0.95f, 0.88f);
            sun.shadows = LightShadows.Soft;
            sun.transform.rotation = Quaternion.Euler(55f, -25f, 0f);
            sun.transform.SetParent(root, true);

            var spot = new GameObject("Stage Spot").AddComponent<Light>();
            spot.type = LightType.Spot;
            spot.range = 25f;
            spot.spotAngle = 60f;
            spot.intensity = 8f;
            spot.color = new Color(1f, 0.92f, 0.8f);
            spot.transform.position = new Vector3(0f, 9f, 2f);
            spot.transform.LookAt(new Vector3(0f, 1f, 10f));
            spot.transform.SetParent(root, true);

            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.45f, 0.42f, 0.55f);
            RenderSettings.ambientEquatorColor = new Color(0.32f, 0.28f, 0.33f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.14f, 0.12f);

            SetLayerRecursively(root.gameObject, environmentLayer);
            return new TheaterRefs
            {
                Screen = screen.transform,
                Podium = podium,
                SpawnArea = spawn,
                Bounds = bounds,
                OverviewPose = overview,
                StagePlaces = places,
                CeremonyPose = ceremonyPose,
                PickupSurfaces = new[] { floorSurface },
                EnvironmentLayer = environmentLayer
            };
        }

        private static GameObject Box(string name, Transform parent, Vector3 localPosition, Vector3 size, Material material)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.localPosition = localPosition;
            box.transform.localScale = size;
            box.GetComponent<MeshRenderer>().sharedMaterial = material;
            return box;
        }
    }
}
