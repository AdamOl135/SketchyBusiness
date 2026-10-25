using System.IO;
using Scrubble.Drawing;
using Scrubble.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Builds the theater map prefab: a big playhouse with an audience floor, rows of velvet seats, a balcony, a stage behind a
    /// proscenium with curtains, the 4:3 canvas screen, the drawing podium, the winners' blocks and set dressing. Everything is
    /// generated from code (soft cartoon meshes plus a few CC0 furniture models), so the look can be tuned and rebuilt in one step.
    /// Units are metres; the screen is at +Z facing the audience at -Z.
    /// </summary>
    internal sealed partial class TheaterBuilder
    {
        // Room (centred on the origin).
        public const float RoomHalfWidth = 20f;
        public const float RoomHalfDepth = 26f;
        public const float WallHeight = 16f;

        // Stage and screen. The screen is 4:3.
        public const float StageHeight = 1.2f;
        public const float StageFrontZ = 17f;
        public const float StageHalfWidth = 12f;
        /// <summary>Where the stairs up to the stage stand (x, mirrored).</summary>
        public const float StairX = 8.5f;
        public const float ScreenWidth = 12f;
        public const float ScreenHeight = 9f;
        public const float ScreenCenterY = 6.5f;
        public const float ScreenZ = 25.3f;
        /// <summary>The drawer stands this far in front of the screen (the same framing as the original, scaled up with the room).</summary>
        public const float PodiumZ = 15.05f;
        /// <summary>Matches CameraRigConfig's first-person eye height, so the drawer's view is their avatar's eyes.</summary>
        public const float DrawerEyeHeight = 1f;

        private const string MeshFolder = "Assets/_Project/Art/Generated/Meshes";

        private readonly Transform root;
        private readonly int layer;
        private readonly string mapName;
        private readonly System.Collections.Generic.HashSet<string> meshNames = new();

        private Material carpet;
        private Material wood;
        private Material wallpaper;
        private Material plaster;
        private Material props;
        private Material gilded;
        private Material cloth;
        private Material bulbs;
        private Material marble;

        private Transform screen;
        private CanvasScreenDisplay screenDisplay;
        private DrawingPodium podium;
        private SpawnArea spawnArea;
        private TheaterBounds bounds;
        private Transform overviewPose;
        private TeleportZone[] stagePlaces;
        private Transform ceremonyPose;
        private PickupSpawnSurface[] pickupSurfaces;

        public TheaterBuilder(string mapName)
        {
            this.mapName = mapName;
            layer = ScrubbleSceneBuilder.EnsureLayer(ScrubbleSceneBuilder.EnvironmentLayerName);
            root = new GameObject(mapName).transform;
        }

        /// <summary>Builds the whole map and returns its root (not yet saved as a prefab).</summary>
        public GameObject Build()
        {
            ScrubbleSceneBuilder.EnsureAssetFolder(MeshFolder);
            CreateMaterials();

            BuildShell();
            BuildStage();
            BuildProscenium();
            BuildCurtains();
            BuildSeating();
            BuildBalcony();
            BuildLighting();
            BuildDressing();
            BuildGameplayPoints();

            var mapRoot = root.gameObject.AddComponent<MapRoot>();
            ScrubbleSceneBuilder.Wire(mapRoot,
                ("screen", screen), ("screenDisplay", screenDisplay), ("podium", podium), ("spawnArea", spawnArea), ("bounds", bounds),
                ("overviewPose", overviewPose), ("ceremonyPose", ceremonyPose));
            ScrubbleSceneBuilder.WireArray(mapRoot, "stagePlaces", stagePlaces);
            WinnersPodiums.Apply(root.gameObject, WinnersPodiums.Theater);
            ScrubbleSceneBuilder.WireArray(mapRoot, "pickupSurfaces", pickupSurfaces);
            SetColor(mapRoot, "ambientSky", new Color(0.52f, 0.44f, 0.52f));
            SetColor(mapRoot, "ambientEquator", new Color(0.40f, 0.32f, 0.34f));
            SetColor(mapRoot, "ambientGround", new Color(0.22f, 0.16f, 0.14f));

            ScrubbleSceneBuilder.SetLayerRecursively(root.gameObject, layer);
            return root.gameObject;
        }

        // ---------- Materials ----------

        private void CreateMaterials()
        {
            carpet = ScrubbleSceneBuilder.ToonMaterial("Toon_Carpet", Color.white, map: ProceduralTextures.Carpet(), tiling: Vector2.one / 2.4f, rim: 0f);
            wood = ScrubbleSceneBuilder.ToonMaterial("Toon_StageWood", Color.white, map: ProceduralTextures.WoodPlanks(), tiling: Vector2.one / 1.6f, rim: 0f, specular: 0.15f);
            wallpaper = ScrubbleSceneBuilder.ToonMaterial("Toon_Wallpaper", Color.white, map: ProceduralTextures.Wallpaper(), tiling: Vector2.one / 1.6f, rim: 0f);
            plaster = ScrubbleSceneBuilder.ToonMaterial("Toon_Plaster", Color.white, map: ProceduralTextures.Plaster(), tiling: Vector2.one / 3f, rim: 0f);
            props = ScrubbleSceneBuilder.ToonMaterial("Toon_TheaterProps", Color.white, useVertexColor: true, rim: 0.08f);
            gilded = ScrubbleSceneBuilder.ToonMaterial("Toon_Gilded", Color.white, useVertexColor: true, specular: 0.7f, rim: 0.1f);
            cloth = ScrubbleSceneBuilder.ToonMaterial("Toon_Curtain", Color.white, useVertexColor: true, doubleSided: true, rim: 0.05f);
            bulbs = ScrubbleSceneBuilder.ToonMaterial("Toon_TheaterBulb", new Color(1f, 0.93f, 0.7f), emission: new Color(2.2f, 1.7f, 0.8f), rim: 0f);
            marble = ScrubbleSceneBuilder.ToonMaterial("Toon_Marble", Color.white, useVertexColor: true, specular: 0.3f, rim: 0.05f);
        }

        // ---------- Shared helpers ----------

        public static Color32 Col(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        private static void SetColor(Object target, string field, Color value)
        {
            var serialized = new SerializedObject(target);
            serialized.FindProperty(field).colorValue = value;
            serialized.ApplyModifiedPropertiesWithoutUndo();
        }

        private Transform Group(string name, Transform parent = null)
        {
            var group = new GameObject(name).transform;
            group.SetParent(parent != null ? parent : root, false);
            return group;
        }

        /// <summary>Saves <paramref name="builder"/> as a mesh asset and adds an object showing it.</summary>
        private GameObject MeshObject(string name, Transform parent, MeshBuilder builder, Material material, bool castShadows = true, Vector3? position = null, Quaternion? rotation = null)
        {
            // Two objects with one name would share (and overwrite) one mesh asset, leaving the first one invisible.
            if (!meshNames.Add(name))
                throw new System.InvalidOperationException($"Duplicate theater mesh name '{name}'.");
            Mesh mesh = builder.ToMesh($"{mapName}_{name}");
            string path = $"{MeshFolder}/{mapName}_{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);

            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = position ?? Vector3.zero;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var renderer = go.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = material;
            renderer.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            return go;
        }

        private BoxCollider Collider(Transform parent, string name, Vector3 center, Vector3 size, Quaternion? rotation = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent != null ? parent : root, false);
            go.transform.localPosition = center;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            var box = go.AddComponent<BoxCollider>();
            box.size = size;
            return box;
        }

        // ---------- Shell: floor, walls, ceiling ----------

        private void BuildShell()
        {
            Transform shell = Group("Shell");
            const float w = RoomHalfWidth;
            const float d = RoomHalfDepth;
            const float h = WallHeight;

            // Floor (carpet) under the audience area; the stage deck covers the far end.
            var floor = new MeshBuilder();
            floor.RoundedBox(new Vector3(0f, -0.1f, 0f), new Vector3(w * 2f, 0.2f, d * 2f), 0f, Col("ffffff"));
            MeshObject("Floor", shell, floor, carpet, castShadows: false);
            Collider(shell, "Floor Collider", new Vector3(0f, -0.25f, 0f), new Vector3(w * 2f + 1f, 0.5f, d * 2f + 1f));

            // Walls (wallpaper), inside faces at +-w and +-d.
            var walls = new MeshBuilder();
            walls.RoundedBox(new Vector3(-w - 0.25f, h * 0.5f, 0f), new Vector3(0.5f, h, d * 2f + 1f), 0f, Col("ffffff"));
            walls.RoundedBox(new Vector3(w + 0.25f, h * 0.5f, 0f), new Vector3(0.5f, h, d * 2f + 1f), 0f, Col("ffffff"));
            walls.RoundedBox(new Vector3(0f, h * 0.5f, -d - 0.25f), new Vector3(w * 2f, h, 0.5f), 0f, Col("ffffff"));
            walls.RoundedBox(new Vector3(0f, h * 0.5f, d + 0.25f), new Vector3(w * 2f, h, 0.5f), 0f, Col("ffffff"));
            MeshObject("Walls", shell, walls, wallpaper);
            Collider(shell, "Left Wall Collider", new Vector3(-w - 0.5f, h * 0.5f, 0f), new Vector3(1f, h, d * 2f + 2f));
            Collider(shell, "Right Wall Collider", new Vector3(w + 0.5f, h * 0.5f, 0f), new Vector3(1f, h, d * 2f + 2f));
            Collider(shell, "Front Wall Collider", new Vector3(0f, h * 0.5f, -d - 0.5f), new Vector3(w * 2f + 2f, h, 1f));
            Collider(shell, "Back Wall Collider", new Vector3(0f, h * 0.5f, d + 0.5f), new Vector3(w * 2f + 2f, h, 1f));

            // Ceiling: plaster with a coffered grid of beams; casts no shadow so the house light reaches the room.
            var ceiling = new MeshBuilder();
            ceiling.RoundedBox(new Vector3(0f, h + 0.25f, 0f), new Vector3(w * 2f, 0.5f, d * 2f), 0f, Col("ffffff"));
            MeshObject("Ceiling", shell, ceiling, plaster, castShadows: false);
            Collider(shell, "Ceiling Collider", new Vector3(0f, h + 0.75f, 0f), new Vector3(w * 2f + 2f, 1f, d * 2f + 2f));

            var beams = new MeshBuilder();
            Color32 beamColor = Col("5a3524");
            Color32 trim = Col("d9a83a");
            for (int i = -3; i <= 3; i++)
            {
                float x = i * 5.5f;
                beams.RoundedBox(new Vector3(x, h - 0.3f, 0f), new Vector3(0.6f, 0.6f, d * 2f), 0.12f, beamColor, 2);
                beams.RoundedBox(new Vector3(x, h - 0.64f, 0f), new Vector3(0.7f, 0.08f, d * 2f), 0.03f, trim, 1);
            }
            for (int i = -4; i <= 4; i++)
            {
                float z = i * 5.8f;
                beams.RoundedBox(new Vector3(0f, h - 0.3f, z), new Vector3(w * 2f, 0.6f, 0.6f), 0.12f, beamColor, 2);
                beams.RoundedBox(new Vector3(0f, h - 0.64f, z), new Vector3(w * 2f, 0.08f, 0.7f), 0.03f, trim, 1);
            }
            MeshObject("Ceiling Beams", shell, beams, gilded, castShadows: false);

            BuildWallTrim(shell);
        }

        /// <summary>Dark wainscot with a gold rail, pilasters with gilded capitals, a cornice, and picture panels between the pilasters.</summary>
        private void BuildWallTrim(Transform shell)
        {
            const float w = RoomHalfWidth;
            const float d = RoomHalfDepth;
            const float h = WallHeight;
            Color32 darkWood = Col("3f2416");
            Color32 gold = Col("e0b040");
            Color32 cream = Col("efe0c2");

            var trim = new MeshBuilder();
            // Wainscot panels and rails along both side walls and the entrance wall.
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (w - 0.1f);
                trim.RoundedBox(new Vector3(x, 0.7f, 0f), new Vector3(0.2f, 1.4f, d * 2f), 0.04f, darkWood, 1);
                trim.RoundedBox(new Vector3(x - side * 0.04f, 1.45f, 0f), new Vector3(0.3f, 0.12f, d * 2f), 0.05f, gold, 1);
                trim.RoundedBox(new Vector3(x - side * 0.04f, 0.08f, 0f), new Vector3(0.3f, 0.16f, d * 2f), 0.04f, darkWood, 1);
                trim.RoundedBox(new Vector3(side * (w - 0.1f), h - 1.0f, 0f), new Vector3(0.5f, 0.5f, d * 2f), 0.1f, cream, 2); // Cornice.
                trim.RoundedBox(new Vector3(side * (w - 0.3f), h - 1.3f, 0f), new Vector3(0.25f, 0.14f, d * 2f), 0.05f, gold, 1);
            }
            trim.RoundedBox(new Vector3(0f, 0.7f, -d + 0.1f), new Vector3(w * 2f, 1.4f, 0.2f), 0.04f, darkWood, 1);
            trim.RoundedBox(new Vector3(0f, 1.45f, -d + 0.14f), new Vector3(w * 2f, 0.12f, 0.3f), 0.05f, gold, 1);
            trim.RoundedBox(new Vector3(0f, h - 1.0f, -d + 0.1f), new Vector3(w * 2f, 0.5f, 0.5f), 0.1f, cream, 2);

            // Pilasters between bays on the side walls.
            for (int i = -3; i <= 3; i++)
            {
                float z = i * 6.8f - (i == 3 ? 0.6f : 0f);
                if (Mathf.Abs(z) > d - 3f)
                    continue;
                foreach (float side in new[] { -1f, 1f })
                {
                    float x = side * (w - 0.3f);
                    trim.RoundedBox(new Vector3(x, 6.3f, z), new Vector3(0.45f, 10.6f, 0.7f), 0.08f, cream, 2);
                    trim.RoundedBox(new Vector3(x, 1.65f, z), new Vector3(0.6f, 0.4f, 0.9f), 0.08f, gold, 2);
                    trim.RoundedBox(new Vector3(x, 11.35f, z), new Vector3(0.65f, 0.5f, 1.0f), 0.1f, gold, 2);
                }
            }
            MeshObject("Wall Trim", shell, trim, props);
        }

        // ---------- Stage ----------

        private void BuildStage()
        {
            Transform stage = Group("Stage");
            float depth = RoomHalfDepth - StageFrontZ;
            float centerZ = StageFrontZ + depth * 0.5f;

            var deck = new MeshBuilder();
            deck.RoundedBox(new Vector3(0f, StageHeight * 0.5f, centerZ), new Vector3(StageHalfWidth * 2f, StageHeight, depth), 0f, Col("ffffff"));
            MeshObject("Deck", stage, deck, wood);
            Collider(stage, "Deck Collider", new Vector3(0f, StageHeight * 0.5f, centerZ), new Vector3(StageHalfWidth * 2f, StageHeight, depth));

            // Gilded lip and apron along the front edge, plus a row of footlights.
            var lip = new MeshBuilder();
            Color32 gold = Col("e0b040");
            lip.RoundedBox(new Vector3(0f, StageHeight - 0.06f, StageFrontZ - 0.05f), new Vector3(StageHalfWidth * 2f + 0.3f, 0.14f, 0.3f), 0.05f, gold, 2);
            lip.RoundedBox(new Vector3(0f, 0.14f, StageFrontZ - 0.05f), new Vector3(StageHalfWidth * 2f + 0.3f, 0.28f, 0.28f), 0.05f, Col("3f2416"), 2);
            lip.RoundedBox(new Vector3(0f, StageHeight * 0.55f, StageFrontZ - 0.1f), new Vector3(StageHalfWidth * 2f, StageHeight * 0.55f, 0.16f), 0.05f, Col("7a1f2b"), 2);
            MeshObject("Stage Trim", stage, lip, gilded);

            var footlights = new MeshBuilder();
            for (float x = -StageHalfWidth + 1f; x <= StageHalfWidth - 0.9f; x += 1.1f)
                footlights.Sphere(new Vector3(x, StageHeight + 0.1f, StageFrontZ + 0.25f), new Vector3(0.14f, 0.1f, 0.14f), Col("ffffff"), 5, 8);
            MeshObject("Footlights", stage, footlights, bulbs, castShadows: false);

            // Steps up to the stage at both ends (rise 0.24, within the avatar's step offset).
            for (int side = -1; side <= 1; side += 2)
            {
                var steps = new MeshBuilder();
                const int count = 5;
                for (int i = 0; i < count; i++)
                {
                    float rise = StageHeight / count;
                    float z = StageFrontZ - 0.5f * (count - i) + 0.25f;
                    steps.RoundedBox(new Vector3(0f, rise * (i + 1) * 0.5f, z), new Vector3(2.4f, rise * (i + 1), 0.5f), 0.03f, Col("6b4430"), 1);
                    Collider(stage, $"Step {side} {i}", new Vector3(side * StairX, rise * (i + 1) * 0.5f, z), new Vector3(2.4f, rise * (i + 1), 0.5f));
                }
                MeshObject($"Steps {(side < 0 ? "Left" : "Right")}", stage, steps, props, position: new Vector3(side * StairX, 0f, 0f));
            }

            BuildScreen(stage);
            BuildWinnersBlocks(stage);
        }

        private void BuildScreen(Transform parent)
        {
            // Gilded frame around the canvas screen.
            var frame = new MeshBuilder();
            Color32 gold = Col("e0b040");
            Color32 dark = Col("2a1a14");
            const float border = 0.45f;
            float z = ScreenZ + 0.12f;
            frame.RoundedBox(new Vector3(0f, ScreenCenterY + ScreenHeight * 0.5f + border * 0.5f, z), new Vector3(ScreenWidth + border * 2f, border, 0.3f), 0.1f, gold, 2);
            frame.RoundedBox(new Vector3(0f, ScreenCenterY - ScreenHeight * 0.5f - border * 0.5f, z), new Vector3(ScreenWidth + border * 2f, border, 0.3f), 0.1f, gold, 2);
            frame.RoundedBox(new Vector3(-ScreenWidth * 0.5f - border * 0.5f, ScreenCenterY, z), new Vector3(border, ScreenHeight, 0.3f), 0.1f, gold, 2);
            frame.RoundedBox(new Vector3(ScreenWidth * 0.5f + border * 0.5f, ScreenCenterY, z), new Vector3(border, ScreenHeight, 0.3f), 0.1f, gold, 2);
            frame.RoundedBox(new Vector3(0f, ScreenCenterY, z + 0.1f), new Vector3(ScreenWidth + 0.3f, ScreenHeight + 0.3f, 0.12f), 0.02f, dark, 1);
            MeshObject("Screen Frame", parent, frame, gilded);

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

        /// <summary>Winners' blocks: 1st in the middle (tallest), 2nd left, 3rd right, facing the audience.</summary>
        private void BuildWinnersBlocks(Transform parent)
        {
            const float placeZ = 21.5f;
            (float x, float height, string colour)[] blocks = { (0f, 0.32f, "e8b92e"), (-2.6f, 0.22f, "c3c9d1"), (2.6f, 0.12f, "c47a3f") };
            stagePlaces = new TeleportZone[3];
            for (int i = 0; i < blocks.Length; i++)
            {
                (float x, float height, string colour) = blocks[i];
                var block = new MeshBuilder();
                block.RoundedBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(2f, height, 2f), 0.1f, Col(colour), 2);
                MeshObject($"Place {i + 1} Block", parent, block, gilded, position: new Vector3(x, StageHeight, placeZ));
                Collider(parent, $"Place {i + 1} Collider", new Vector3(x, StageHeight + height * 0.5f, placeZ), new Vector3(2f, height, 2f));

                var place = new GameObject($"Place {i + 1}").AddComponent<TeleportZone>();
                place.transform.SetParent(parent, false);
                place.transform.localPosition = new Vector3(x, StageHeight + height + 0.05f, placeZ);
                place.transform.localRotation = Quaternion.Euler(0f, 180f, 0f);
                stagePlaces[i] = place;
            }

            // Aimed below the blocks so the winners sit in the upper half, above the standings banner.
            ceremonyPose = ScrubbleSceneBuilder.Pivot("Ceremony Pose", root, new Vector3(0f, 4.3f, 12.6f));
            ceremonyPose.LookAt(new Vector3(0f, 0.2f, placeZ));
        }

        // ---------- Gameplay points ----------

        private void BuildGameplayPoints()
        {
            Transform points = Group("Gameplay");

            // Podium: the drawer stands here; the camera frames the screen from the drawer's own eyes.
            Transform lectern = Group("Podium Props", points);
            var dais = new MeshBuilder();
            dais.Cylinder(new Vector3(0f, 0.05f, 0f), 1.5f, 0.1f, 28, Col("e0b040"));
            dais.Cylinder(new Vector3(0f, 0.13f, 0f), 1.3f, 0.06f, 28, Col("7a1f2b"));
            MeshObject("Dais", lectern, dais, gilded, position: new Vector3(0f, 0f, PodiumZ));
            var stand = new MeshBuilder();
            // Low enough that the drawer's eyes (1.1 m) see the whole screen over it.
            stand.RoundedBox(new Vector3(0f, 0.35f, 0f), new Vector3(0.9f, 0.7f, 0.5f), 0.08f, Col("5a3524"), 2);
            stand.RoundedBox(new Vector3(0f, 0.72f, -0.04f), new Vector3(1.0f, 0.07f, 0.6f), 0.04f, Col("e0b040"), 2, Quaternion.Euler(8f, 0f, 0f));
            MeshObject("Lectern", lectern, stand, props, position: new Vector3(0f, 0.1f, PodiumZ + 0.9f));
            Collider(lectern, "Lectern Collider", new Vector3(0f, 0.5f, PodiumZ + 0.9f), new Vector3(0.9f, 0.8f, 0.5f));

            podium = new GameObject("Drawing Podium").AddComponent<DrawingPodium>();
            podium.transform.SetParent(points, false);
            podium.transform.localPosition = new Vector3(0f, 0f, PodiumZ);
            Transform standPoint = ScrubbleSceneBuilder.Pivot("Stand Point", podium.transform, new Vector3(0f, 0.1f, 0f));
            Transform cameraPose = ScrubbleSceneBuilder.Pivot("Camera Pose", podium.transform, new Vector3(0f, DrawerEyeHeight + 0.1f, 0f));
            cameraPose.LookAt(new Vector3(0f, ScreenCenterY, ScreenZ));
            ScrubbleSceneBuilder.Wire(podium, ("standPoint", standPoint), ("cameraPose", cameraPose));

            // Where players spawn: the open floor in front of the seats.
            spawnArea = new GameObject("Spawn Area").AddComponent<SpawnArea>();
            spawnArea.transform.SetParent(points, false);
            spawnArea.transform.localPosition = new Vector3(0f, 0f, -3f);
            ScrubbleSceneBuilder.SetVector2(spawnArea, "size", new Vector2(12f, 9f));

            // Pickups appear on the open floor and on the stage.
            var floorSurface = new GameObject("Pickup Surface (Floor)").AddComponent<PickupSpawnSurface>();
            floorSurface.transform.SetParent(points, false);
            floorSurface.transform.localPosition = new Vector3(0f, 0f, -4f);
            ScrubbleSceneBuilder.SetVector2(floorSurface, "size", new Vector2(RoomHalfWidth * 2f - 3f, 38f));
            var stageSurface = new GameObject("Pickup Surface (Stage)").AddComponent<PickupSpawnSurface>();
            stageSurface.transform.SetParent(points, false);
            stageSurface.transform.localPosition = new Vector3(0f, StageHeight + 0.4f, 21.5f);
            ScrubbleSceneBuilder.SetVector2(stageSurface, "size", new Vector2(20f, 6f));
            pickupSurfaces = new[] { floorSurface, stageSurface };

            bounds = new GameObject("Theater Bounds").AddComponent<TheaterBounds>();
            bounds.transform.SetParent(points, false);
            ScrubbleSceneBuilder.SetVector3(bounds, "size", new Vector3(RoomHalfWidth * 2f - 1f, 18f, RoomHalfDepth * 2f - 1f));

            overviewPose = ScrubbleSceneBuilder.Pivot("Overview Pose", points, new Vector3(0f, 11f, -15f));
            overviewPose.LookAt(screen.position);
        }
    }
}
