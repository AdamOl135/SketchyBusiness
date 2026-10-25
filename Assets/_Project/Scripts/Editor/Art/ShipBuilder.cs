using System.Collections.Generic;
using Scrubble.Drawing;
using Scrubble.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Builds the ship map prefab from the "Colonial Ship" pack: the tall ship scaled up and turned so its bow points down -Z, with
    /// collision added to the deck, rails, stairs, masts and props, the 4:3 canvas screen hung in front of the aft main sail, an endless
    /// sea (a camera-following water plane with a skybox), the drawing podium, the winners' crates and the pickup areas.
    /// Anyone who drops below the water is returned to the spawn area by the host's bounds guard (and gets a splash).
    /// Units are metres; the deck is at y = 0 and the sea at <see cref="WaterHeight"/>. The screen is at +Z facing the open deck at -Z.
    /// </summary>
    internal sealed class ShipBuilder
    {
        // Scale of the pack's ship, and where its deck and the sail's forward face are in the pack's own units.
        public const float ShipScale = 1.2f;
        private const float PackDeckHeight = 3.5f;
        private const float PackSailFrontZ = -2.2f;

        // Screen (4:3), hung in front of the aft main sail.
        public const float ScreenZ = 12f;
        public const float ScreenWidth = 13.33f;
        public const float ScreenHeight = 10f;
        public const float ScreenCenterY = 13f;
        /// <summary>The drawer stands this far in front of the screen (a longer view than the other maps: the sail is high up).</summary>
        public const float PodiumZ = ScreenZ - 15f;
        /// <summary>Matches CameraRigConfig's first-person eye height, so the drawer's view is their avatar's eyes.</summary>
        public const float DrawerEyeHeight = 1f;
        public const float WinnersZ = 8.5f;
        public const float WaterHeight = -4.8f;

        private const string MeshFolder = "Assets/_Project/Art/Generated/Meshes";
        private const string MaterialFolder = "Assets/_Project/Materials";

        // Parts of the pack's ship that get collision (everything walkable or solid on the deck); the rigging, sails and glass do not.
        private static readonly HashSet<string> SolidParts = new()
        {
            "Floor", "Rail", "Hatch1", "Hatch2", "Hatch3", "Hatch4", "Wheel_Area", "front_basket",
            "Mast_01", "Mast_02", "Mast_Parts", "Cannons_Set", "Sandbags", "Doors", "Boxes_01", "Boxes_02", "Boxes_03", "Boxes_04",
            "Cannon_R_01", "Cannon_R_02", "Cannon_R_03", "Cannon_R_04", "Cannon_R_05", "Cannon_R_06", "Cannon_Back_03", "Cannon_Back_04",
            "Treasure_Chest_01", "Treasure_Chest_02", "Cannon_Balls_Set", "Cannon_Balls_Set 1"
        };

        // Rigging is hundreds of thousands of triangles of thin rope: no shadows for it.
        private static readonly HashSet<string> NoShadowParts = new() { "Ropes", "Rigs", "Hooks", "Lanterns", "Ladders" };

        private readonly Transform root;
        private readonly int layer;
        private readonly string mapName;
        private readonly HashSet<string> meshNames = new();

        private Material wood;
        private Material brass;
        private Material water;
        private Material sky;

        private Transform screen;
        private CanvasScreenDisplay screenDisplay;
        private DrawingPodium podium;
        private SpawnArea spawnArea;
        private TheaterBounds bounds;
        private Transform overviewPose;
        private TeleportZone[] stagePlaces;
        private Transform ceremonyPose;
        private PickupSpawnSurface[] pickupSurfaces;

        public ShipBuilder(string mapName)
        {
            this.mapName = mapName;
            layer = ScrubbleSceneBuilder.EnsureLayer(ScrubbleSceneBuilder.EnvironmentLayerName);
            root = new GameObject(mapName).transform;
        }

        public GameObject Build()
        {
            ShipKit.Prepare();
            ScrubbleSceneBuilder.EnsureAssetFolder(MeshFolder);
            CreateMaterials();

            BuildShip();
            BuildScreen();
            BuildWinnersCrates();
            BuildSea();
            BuildLighting();
            BuildGameplayPoints();

            var mapRoot = root.gameObject.AddComponent<MapRoot>();
            ScrubbleSceneBuilder.Wire(mapRoot,
                ("screen", screen), ("screenDisplay", screenDisplay), ("podium", podium), ("spawnArea", spawnArea), ("bounds", bounds),
                ("overviewPose", overviewPose), ("ceremonyPose", ceremonyPose), ("skybox", sky));
            ScrubbleSceneBuilder.WireArray(mapRoot, "stagePlaces", stagePlaces);
            WinnersPodiums.Apply(root.gameObject, WinnersPodiums.Ship);
            ScrubbleSceneBuilder.WireArray(mapRoot, "pickupSurfaces", pickupSurfaces);

            // Collision fixes for the pack: solid barrels, and a low curb round the deck (the pack's rail is no barrier).
            ShipHull.AddBarrelColliders(root.gameObject);
            ShipHull.RebuildRamps(root.gameObject, layer);
            ShipHull.RebuildFence(root.gameObject, layer);

            ScrubbleSceneBuilder.SetLayerRecursively(root.gameObject, layer);
            return root.gameObject;
        }

        // ---------- Materials ----------

        private void CreateMaterials()
        {
            // A little darker than white: the toon shading brightens vertex colours.
            wood = ScrubbleSceneBuilder.ToonMaterial("Toon_ShipWood", new Color(0.6f, 0.58f, 0.56f), useVertexColor: true, rim: 0.05f, specular: 0.12f, ambient: 0.35f);
            brass = ScrubbleSceneBuilder.ToonMaterial("Toon_ShipBrass", Color.white, useVertexColor: true, rim: 0.1f, specular: 0.6f);

            water = LoadOrCreateMaterial("ShipWater", "Scrubble/Water");
            water.SetFloat("_Foam", 0.12f);
            water.SetFloat("_WaveScale", 0.16f);
            EditorUtility.SetDirty(water);
            sky = LoadOrCreateMaterial("ShipSky", "Skybox/Procedural");
            sky.SetFloat("_SunSize", 0.06f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 0.85f);
            sky.SetColor("_SkyTint", new Color(0.45f, 0.55f, 0.72f));
            sky.SetColor("_GroundColor", new Color(0.62f, 0.74f, 0.86f));
            sky.SetFloat("_Exposure", 1.25f);
            EditorUtility.SetDirty(sky);
        }

        private static Material LoadOrCreateMaterial(string name, string shaderName)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find(shaderName));
                AssetDatabase.CreateAsset(material, path);
            }
            return material;
        }

        public static Color32 Col(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        // ---------- Helpers ----------

        private Transform Group(string name, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent != null ? parent : root, false);
            return group;
        }

        private GameObject MeshObject(string name, Transform parent, MeshBuilder builder, Material material, bool castShadows = true, Vector3? position = null)
        {
            if (!meshNames.Add(name))
                throw new System.InvalidOperationException($"Duplicate ship mesh name '{name}'.");
            Mesh mesh = builder.ToMesh($"{mapName}_{name}");
            string path = $"{MeshFolder}/{mapName}_{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = position ?? Vector3.zero;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private BoxCollider Collider(Transform parent, string name, Vector3 center, Vector3 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = center;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        // ---------- The ship ----------

        private void BuildShip()
        {
            // Turned half way round (the bow points towards -Z) and scaled; the pack's deck lands at y = 0 and the aft main sail's
            // forward face at z = ScreenZ.
            var ship = (GameObject)PrefabUtility.InstantiatePrefab(AssetDatabase.LoadAssetAtPath<GameObject>(ShipKit.ShipPrefabPath), root);
            ship.name = "Colonial Ship";
            ship.transform.localPosition = new Vector3(0f, -PackDeckHeight * ShipScale, ScreenZ + ShipScale * PackSailFrontZ);
            ship.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
            ship.transform.localScale = Vector3.one * ShipScale;

            foreach (MeshRenderer renderer in ship.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (SolidParts.Contains(renderer.name))
                    renderer.gameObject.AddComponent<MeshCollider>();
                if (NoShadowParts.Contains(renderer.name))
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
            }
        }

        // ---------- The screen: hung in front of the sail ----------

        private void BuildScreen()
        {
            Transform parent = Group("Screen");
            var frame = new MeshBuilder();
            Color32 plank = Col("5a3a22");
            Color32 gold = Col("c9a13a");
            const float border = 0.5f;
            float z = ScreenZ + 0.08f;
            frame.RoundedBox(new Vector3(0f, ScreenCenterY + ScreenHeight * 0.5f + border * 0.5f, z), new Vector3(ScreenWidth + border * 2f, border, 0.4f), 0.1f, plank, 2);
            frame.RoundedBox(new Vector3(0f, ScreenCenterY - ScreenHeight * 0.5f - border * 0.5f, z), new Vector3(ScreenWidth + border * 2f, border, 0.4f), 0.1f, plank, 2);
            frame.RoundedBox(new Vector3(-ScreenWidth * 0.5f - border * 0.5f, ScreenCenterY, z), new Vector3(border, ScreenHeight, 0.4f), 0.1f, plank, 2);
            frame.RoundedBox(new Vector3(ScreenWidth * 0.5f + border * 0.5f, ScreenCenterY, z), new Vector3(border, ScreenHeight, 0.4f), 0.1f, plank, 2);
            frame.RoundedBox(new Vector3(0f, ScreenCenterY, z + 0.14f), new Vector3(ScreenWidth + 0.3f, ScreenHeight + 0.3f, 0.12f), 0.02f, Col("2a1a10"), 1);
            MeshObject("Screen Frame", parent, frame, wood);

            // Brass rings at the corners where the canvas is lashed to the sail.
            var rings = new MeshBuilder();
            foreach (float sx in new[] { -1f, 1f })
            {
                foreach (float sy in new[] { -1f, 1f })
                    rings.Sphere(new Vector3(sx * (ScreenWidth * 0.5f + border), ScreenCenterY + sy * (ScreenHeight * 0.5f + border), z - 0.15f), new Vector3(0.32f, 0.32f, 0.2f), gold, 6, 10);
            }
            MeshObject("Screen Rings", parent, rings, brass);

            var quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            quad.name = "Canvas Screen";
            Object.DestroyImmediate(quad.GetComponent<Collider>());
            quad.transform.SetParent(parent, false);
            quad.transform.localPosition = new Vector3(0f, ScreenCenterY, ScreenZ);
            quad.transform.localScale = new Vector3(ScreenWidth, ScreenHeight, 1f);
            var renderer = quad.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = ScrubbleSceneBuilder.ScreenMaterial();
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            screenDisplay = quad.AddComponent<CanvasScreenDisplay>();
            screen = quad.transform;
        }

        /// <summary>Winners' crates: 1st in the middle (tallest), 2nd left, 3rd right, facing the audience.</summary>
        private void BuildWinnersCrates()
        {
            Transform parent = Group("Winners");
            (float x, float height, string colour)[] blocks = { (0f, 0.34f, "e8b92e"), (-2.6f, 0.24f, "c3c9d1"), (2.6f, 0.14f, "c47a3f") };
            stagePlaces = new TeleportZone[3];
            for (int i = 0; i < blocks.Length; i++)
            {
                (float x, float height, string colour) = blocks[i];
                var block = new MeshBuilder();
                block.RoundedBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(2f, height, 2f), 0.08f, Col(colour), 2);
                MeshObject($"Place {i + 1} Crate", parent, block, wood, position: new Vector3(x, 0f, WinnersZ));
                Collider(parent, $"Place {i + 1} Collider", new Vector3(x, height * 0.5f, WinnersZ), new Vector3(2f, height, 2f));

                var place = new GameObject($"Place {i + 1}").AddComponent<TeleportZone>();
                place.transform.SetParent(parent, false);
                place.transform.localPosition = new Vector3(x, height + 0.05f, WinnersZ);
                place.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                stagePlaces[i] = place;
            }

            ceremonyPose = ScrubbleSceneBuilder.Pivot("Ceremony Pose", root, new Vector3(0f, 3.8f, -2.6f));
            ceremonyPose.LookAt(new Vector3(0f, 1.2f, WinnersZ));
        }

        // ---------- The sea ----------

        private void BuildSea()
        {
            Transform sea = Group("Sea");
            var plane = GameObject.CreatePrimitive(PrimitiveType.Quad);
            plane.name = "Water";
            Object.DestroyImmediate(plane.GetComponent<Collider>());
            plane.transform.SetParent(sea, false);
            plane.transform.localPosition = new Vector3(0f, WaterHeight, 0f);
            plane.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);
            plane.transform.localScale = new Vector3(6000f, 6000f, 1f);
            var renderer = plane.GetComponent<MeshRenderer>();
            renderer.sharedMaterial = water;
            renderer.shadowCastingMode = ShadowCastingMode.Off;
            renderer.receiveShadows = false;
            plane.AddComponent<WaterFollow>();

            var splashes = sea.gameObject.AddComponent<WaterSplashes>();
            ScrubbleSceneBuilder.SetFloat(splashes, "waterHeight", WaterHeight);
        }

        private void BuildLighting()
        {
            Transform lights = Group("Lighting");
            // The sun: warm, with soft shadows (the big sails shade the deck). It travels towards +Z, so it lights the sail's face
            // that the players see, and the skybox draws its sun behind them.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(lights, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.95f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.8f;
            sun.transform.rotation = Quaternion.Euler(46f, 22f, 0f);
            RenderSettings.sun = sun;
        }

        // ---------- Gameplay points ----------

        private void BuildGameplayPoints()
        {
            Transform points = Group("Gameplay");

            // Podium: the drawer stands here; the camera frames the sail screen from the drawer's own eyes.
            Transform lectern = Group("Podium Props", points);
            var dais = new MeshBuilder();
            dais.Cylinder(new Vector3(0f, 0.05f, 0f), 1.5f, 0.1f, 32, Col("7a5230"));
            dais.Cylinder(new Vector3(0f, 0.12f, 0f), 1.28f, 0.05f, 32, Col("c9a13a"));
            MeshObject("Dais", lectern, dais, wood, position: new Vector3(0f, 0f, PodiumZ));
            var stand = new MeshBuilder();
            // Low enough that the drawer's eyes see the whole screen over it.
            stand.RoundedBox(new Vector3(0f, 0.3f, 0f), new Vector3(0.9f, 0.6f, 0.5f), 0.05f, Col("5a3a22"), 2);
            stand.RoundedBox(new Vector3(0f, 0.64f, -0.04f), new Vector3(1.0f, 0.07f, 0.6f), 0.03f, Col("c9a13a"), 2, Quaternion.Euler(8f, 0f, 0f));
            MeshObject("Lectern", lectern, stand, wood, position: new Vector3(0f, 0.1f, PodiumZ + 0.9f));
            Collider(lectern, "Lectern Collider", new Vector3(0f, 0.5f, PodiumZ + 0.9f), new Vector3(0.9f, 0.8f, 0.5f));

            podium = new GameObject("Drawing Podium").AddComponent<DrawingPodium>();
            podium.transform.SetParent(points, false);
            podium.transform.localPosition = new Vector3(0f, 0f, PodiumZ);
            Transform standPoint = ScrubbleSceneBuilder.Pivot("Stand Point", podium.transform, new Vector3(0f, 0.1f, 0f));
            Transform cameraPose = ScrubbleSceneBuilder.Pivot("Camera Pose", podium.transform, new Vector3(0f, DrawerEyeHeight + 0.1f, 0f));
            cameraPose.LookAt(new Vector3(0f, ScreenCenterY, ScreenZ));
            ScrubbleSceneBuilder.Wire(podium, ("standPoint", standPoint), ("cameraPose", cameraPose));

            // Players spawn on the open deck between the podium and the screen.
            spawnArea = new GameObject("Spawn Area").AddComponent<SpawnArea>();
            spawnArea.transform.SetParent(points, false);
            spawnArea.transform.localPosition = new Vector3(0f, 0f, 3.5f);
            ScrubbleSceneBuilder.SetVector2(spawnArea, "size", new Vector2(16f, 7f));

            var deck = new GameObject("Pickup Surface (Deck)").AddComponent<PickupSpawnSurface>();
            deck.transform.SetParent(points, false);
            deck.transform.localPosition = new Vector3(0f, 0.4f, -1.5f);
            ScrubbleSceneBuilder.SetVector2(deck, "size", new Vector2(20f, 24f));
            pickupSurfaces = new[] { deck };

            // The playable volume: the whole ship, down to just under the sea (below that you are in the water).
            bounds = new GameObject("Ship Bounds").AddComponent<TheaterBounds>();
            bounds.transform.SetParent(points, false);
            // The floor sits well below the surface, so a swimmer sinks for a moment before the guard puts them back on the ship.
            bounds.transform.localPosition = new Vector3(0f, WaterHeight - 14f, 6.5f);
            ScrubbleSceneBuilder.SetVector3(bounds, "size", new Vector3(28f, 60f, 88f));

            overviewPose = ScrubbleSceneBuilder.Pivot("Overview Pose", points, new Vector3(0f, 7f, -12f));
            overviewPose.LookAt(screen.position);
        }
    }
}
