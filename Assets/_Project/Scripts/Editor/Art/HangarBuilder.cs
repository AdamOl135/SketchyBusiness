using Scrubble.Drawing;
using Scrubble.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Builds the hangar map prefab out of the "Sci-Fi Construction Kit Modular" pack: a cargo hangar on the kit's 6 m grid with
    /// a catwalk gallery (a second floor, reached by two staircases on each side), shelf aisles, pallets, overhead ducts,
    /// sprinkler lines and pipe runs, and the 4:3 canvas screen on a raised control deck at the north end.
    /// Units are metres; the screen is at +Z facing the open floor at -Z, like the theater, so both maps frame the drawer the same way.
    /// The layout lives in code (the partial files next to this one), so it can be tuned and rebuilt in one step.
    /// </summary>
    internal sealed partial class HangarBuilder
    {
        // The hall (centred on the origin): 7 x 9 kit floor tiles, walls two kit courses high.
        public const float Tile = 6f;
        public const int TilesX = 7;
        public const int TilesZ = 9;
        public const float HalfWidth = Tile * TilesX * 0.5f;
        public const float HalfDepth = Tile * TilesZ * 0.5f;
        public const float WallHeight = 18f;
        /// <summary>The kit's walls are 0.3 m thick and centred on the grid line.</summary>
        private const float WallSurface = 0.15f;
        private const float InnerX = HalfWidth - WallSurface;
        private const float InnerZ = HalfDepth - WallSurface;
        /// <summary>Height of the catwalk deck's top (the kit's catwalk pieces are modelled at this height).</summary>
        public const float GalleryHeight = 4.5f;

        // Control deck and screen. The screen is 4:3.
        public const float DeckHeight = 1.2f;
        public const float DeckFrontZ = 18.5f;
        public const float DeckHalfWidth = 12f;
        public const float ScreenWidth = 12f;
        public const float ScreenHeight = 9f;
        public const float ScreenCenterY = 6.5f;
        public const float ScreenZ = 26.3f;
        /// <summary>The drawer stands this far in front of the screen (the theater's framing).</summary>
        public const float PodiumZ = ScreenZ - 10.25f;
        /// <summary>Matches CameraRigConfig's first-person eye height, so the drawer's view is their avatar's eyes.</summary>
        public const float DrawerEyeHeight = 1f;

        private const string MeshFolder = "Assets/_Project/Art/Generated/Meshes";
        private const string MaterialFolder = "Assets/_Project/Materials";

        private readonly Transform root;
        private readonly int layer;
        private readonly string mapName;
        private readonly System.Collections.Generic.HashSet<string> meshNames = new();
        /// <summary>Seeded, so a rebuild gives the same hangar every time.</summary>
        private readonly System.Random random = new(2718);

        private Material deckPlate;
        private Material steel;
        private Material stripCyan;
        private Material stripAmber;

        private Transform screen;
        private CanvasScreenDisplay screenDisplay;
        private DrawingPodium podium;
        private SpawnArea spawnArea;
        private TheaterBounds bounds;
        private Transform overviewPose;
        private TeleportZone[] stagePlaces;
        private Transform ceremonyPose;
        private PickupSpawnSurface[] pickupSurfaces;

        public HangarBuilder(string mapName)
        {
            this.mapName = mapName;
            layer = ScrubbleSceneBuilder.EnsureLayer(ScrubbleSceneBuilder.EnvironmentLayerName);
            root = new GameObject(mapName).transform;
        }

        /// <summary>Builds the whole map and returns its root (not yet saved as a prefab).</summary>
        public GameObject Build()
        {
            SciFiKit.Prepare();
            ScrubbleSceneBuilder.EnsureAssetFolder(MeshFolder);
            CreateMaterials();

            BuildFloor();
            BuildWalls();
            BuildCeiling();
            BuildControlDeck();
            BuildGalleries();
            BuildShelving();
            BuildDucts();
            BuildSprinklers();
            BuildPipes();
            BuildDressing();
            BuildLighting();
            BuildGameplayPoints();

            var mapRoot = root.gameObject.AddComponent<MapRoot>();
            ScrubbleSceneBuilder.Wire(mapRoot,
                ("screen", screen), ("screenDisplay", screenDisplay), ("podium", podium), ("spawnArea", spawnArea), ("bounds", bounds),
                ("overviewPose", overviewPose), ("ceremonyPose", ceremonyPose));
            ScrubbleSceneBuilder.WireArray(mapRoot, "stagePlaces", stagePlaces);
            WinnersPodiums.Apply(root.gameObject, WinnersPodiums.Hangar);
            ScrubbleSceneBuilder.WireArray(mapRoot, "pickupSurfaces", pickupSurfaces);
            // Cool, slightly teal ambient so the shadows under the galleries stay readable.
            SetColor(mapRoot, "ambientSky", new Color(0.50f, 0.57f, 0.68f));
            SetColor(mapRoot, "ambientEquator", new Color(0.36f, 0.41f, 0.49f));
            SetColor(mapRoot, "ambientGround", new Color(0.20f, 0.21f, 0.24f));

            ScrubbleSceneBuilder.SetLayerRecursively(root.gameObject, layer);
            return root.gameObject;
        }

        // ---------- Materials ----------

        private void CreateMaterials()
        {
            deckPlate = KitLit("Hangar_DeckPlate", "floor_tile", Vector2.one / Tile);
            // Darker than white: the toon shading brightens everything, and next to the kit's PBR panels pale steel looks like plastic.
            steel = ScrubbleSceneBuilder.ToonMaterial("Toon_HangarSteel", new Color(0.55f, 0.58f, 0.64f), useVertexColor: true, rim: 0.06f, specular: 0.25f, ambient: 0.3f);
            stripCyan = ScrubbleSceneBuilder.ToonMaterial("Toon_HangarStripCyan", new Color(0.4f, 0.9f, 1f), emission: new Color(0.35f, 2.2f, 2.8f), rim: 0f);
            stripAmber = ScrubbleSceneBuilder.ToonMaterial("Toon_HangarStripAmber", new Color(1f, 0.7f, 0.25f), emission: new Color(2.6f, 1.3f, 0.3f), rim: 0f);
        }

        /// <summary>A URP Lit material textured with one of the kit's albedo/normal pairs (e.g. "floor_tile" for floor_tile_a/_n).</summary>
        private static Material KitLit(string name, string texture, Vector2 tiling)
        {
            string path = $"{MaterialFolder}/{name}.mat";
            var material = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/Lit"));
                AssetDatabase.CreateAsset(material, path);
            }

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SciFiKit.Root}/Art/Textures/{texture}_a.png");
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>($"{SciFiKit.Root}/Art/Textures/{texture}_n.png");
            material.SetTexture("_BaseMap", albedo);
            material.SetTextureScale("_BaseMap", tiling);
            material.SetTexture("_BumpMap", normal);
            material.SetTextureScale("_BumpMap", tiling);
            if (normal != null)
                material.EnableKeyword("_NORMALMAP");
            material.SetFloat("_Metallic", 0.2f);
            material.SetFloat("_Smoothness", 0.4f);
            EditorUtility.SetDirty(material);
            return material;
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

        /// <summary>Puts an instance of a kit prefab (its path under Prefabs/, no extension) at a position, turned by <paramref name="yaw"/> degrees.</summary>
        private GameObject Place(string kitPath, Transform parent, Vector3 position, float yaw = 0f, Vector3? scale = null)
        {
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(SciFiKit.Load(kitPath), parent != null ? parent : root);
            instance.transform.localPosition = position;
            instance.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            instance.transform.localScale = scale ?? Vector3.one;
            return instance;
        }

        /// <summary>Like <see cref="Place"/>, but positions a prefab whose pivot is at a corner so that its footprint is centred on (x, z).</summary>
        private GameObject PlaceCentered(string kitPath, Transform parent, float x, float z, float yaw, Vector2 footprint, float y = 0f)
        {
            Vector3 corner = Quaternion.Euler(0f, yaw, 0f) * new Vector3(-footprint.x * 0.5f, 0f, -footprint.y * 0.5f);
            return Place(kitPath, parent, new Vector3(x, y, z) + corner, yaw);
        }

        /// <summary>Saves <paramref name="builder"/> as a mesh asset and adds an object showing it.</summary>
        private GameObject MeshObject(string name, Transform parent, MeshBuilder builder, Material material, bool castShadows = true, Vector3? position = null, Quaternion? rotation = null)
        {
            // Two objects with one name would share (and overwrite) one mesh asset, leaving the first one invisible.
            if (!meshNames.Add(name))
                throw new System.InvalidOperationException($"Duplicate hangar mesh name '{name}'.");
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

        private static void NoShadows(GameObject target)
        {
            foreach (Renderer renderer in target.GetComponentsInChildren<Renderer>(true))
                renderer.shadowCastingMode = ShadowCastingMode.Off;
        }

        // ---------- Walls: placing along the hall's four sides ----------

        private enum Side { West, East, South, North }

        /// <summary>The direction from a wall into the hall.</summary>
        private static Vector3 Inward(Side side) => side switch
        {
            Side.West => Vector3.right,
            Side.East => Vector3.left,
            Side.South => Vector3.forward,
            _ => Vector3.back
        };

        /// <summary>The direction along a wall in which the along-coordinate grows (+Z on the long walls, +X on the short ones).</summary>
        private static Vector3 Along(Side side) => side is Side.West or Side.East ? Vector3.forward : Vector3.right;

        private static bool IsLongWall(Side side) => side is Side.West or Side.East;

        private static int SegmentCount(Side side) => IsLongWall(side) ? TilesZ : TilesX;

        /// <summary>Along-coordinate where the wall's first segment starts.</summary>
        private static float WallStart(Side side) => -SegmentCount(side) * Tile * 0.5f;

        /// <summary>A point on the wall's centre plane.</summary>
        private static Vector3 WallPoint(Side side, float along, float y) => side switch
        {
            Side.West => new Vector3(-HalfWidth, y, along),
            Side.East => new Vector3(HalfWidth, y, along),
            Side.South => new Vector3(along, y, -HalfDepth),
            _ => new Vector3(along, y, HalfDepth)
        };

        /// <summary>
        /// The yaw that turns a kit piece's local +X into the hall. The kit models wall props (pipes, lights, fuse boxes,
        /// door faces) sticking out along +X from the wall's centre plane, with the wall running along +Z.
        /// </summary>
        private static float InwardYaw(Side side)
        {
            Vector3 n = Inward(side);
            return Mathf.Atan2(-n.z, n.x) * Mathf.Rad2Deg;
        }

        /// <summary>Places a wall-mounted prop with its pivot at <paramref name="along"/> on the wall, sticking out into the hall.</summary>
        private GameObject PlaceOnWall(string kitPath, Transform parent, Side side, float along, float y, float outward = 0f)
            => Place(kitPath, parent, WallPoint(side, along, y) + Inward(side) * outward, InwardYaw(side));

        /// <summary>Places a piece that fills the wall segment [alongStart, alongStart + length]; its local +Z runs along the wall.</summary>
        private GameObject PlaceSegment(string kitPath, Transform parent, Side side, float alongStart, float y, bool plusXInward = true, float length = Tile)
        {
            float yaw = InwardYaw(side) + (plusXInward ? 0f : 180f);
            Vector3 forward = Quaternion.Euler(0f, yaw, 0f) * Vector3.forward;
            float pivot = Vector3.Dot(forward, Along(side)) > 0f ? alongStart : alongStart + length;
            return Place(kitPath, parent, WallPoint(side, pivot, y), yaw);
        }

        // ---------- Floor, walls and ceiling ----------

        private void BuildFloor()
        {
            Transform floor = Group("Floor");
            string[] tiles = { "Structures/Floor/Floor Tile 01", "Structures/Floor/Floor Tile 02", "Structures/Floor/Floor Tile 03", "Structures/Floor/Floor Tile 04" };
            for (int ix = 0; ix < TilesX; ix++)
            {
                for (int iz = 0; iz < TilesZ; iz++)
                {
                    // Random tile and quarter turn, so the panel pattern does not repeat in a visible grid.
                    float yaw = random.Next(4) * 90f;
                    Vector3 centre = new(-HalfWidth + (ix + 0.5f) * Tile, 0f, -HalfDepth + (iz + 0.5f) * Tile);
                    Vector3 corner = Quaternion.Euler(0f, yaw, 0f) * new Vector3(-Tile * 0.5f, 0f, -Tile * 0.5f);
                    GameObject tile = Place(tiles[random.Next(tiles.Length)], floor, centre + corner, yaw);
                    NoShadows(tile);
                }
            }
        }

        private void BuildWalls()
        {
            Transform walls = Group("Walls");
            foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North })
            {
                Transform group = Group(side.ToString(), walls);
                string[] ground = GroundCourse(side);
                string[] upper = UpperCourse(side);
                float start = WallStart(side);
                int count = SegmentCount(side);
                for (int i = 0; i < count; i++)
                {
                    float along = start + i * Tile;
                    PlaceWallPiece(group, side, ground[i], along, 0f);
                    PlaceWallPiece(group, side, upper[i], along, CourseHeightOffset);
                }

                // A vertical support at every seam (not behind the screen), and a column in each corner.
                for (int i = 0; i <= count; i++)
                {
                    float along = start + i * Tile;
                    if (side == Side.North && Mathf.Abs(along) < ScreenWidth * 0.5f + 1f)
                        continue;
                    if (i == 0 || i == count)
                        continue;
                    PlaceOnWall("Structures/Pillars and Beams/Wall Support", group, side, along, 0.5f);
                    PlaceOnWall("Structures/Pillars and Beams/Wall Support", group, side, along, CourseHeightOffset + 0.5f);
                }
            }

            foreach (float x in new[] { -InnerX + 0.22f, InnerX - 0.22f })
            {
                foreach (float z in new[] { -InnerZ + 0.22f, InnerZ - 0.22f })
                {
                    Place("Structures/Pillars and Beams/Pillar", walls, new Vector3(x, 0f, z));
                    Place("Structures/Pillars and Beams/Pillar", walls, new Vector3(x, 9f, z));
                }
            }

            // The walls only ever shade a thin strip of floor; leaving them out of the shadow pass saves hundreds of casters.
            NoShadows(walls.gameObject);
        }

        /// <summary>The kit's wall pieces are 9 m tall (10 with the foot below the floor); two courses make the 18 m hall.</summary>
        private const float CourseHeightOffset = 9f;

        private void PlaceWallPiece(Transform parent, Side side, string kind, float along, float y)
        {
            string prefab = $"Structures/Walls/{kind}";
            // The fan sticks out of the wall's -X side; the bay door's panel faces +X. Everything else is the same on both faces.
            bool plusX = kind != "Wall Fan";
            GameObject piece = PlaceSegment(prefab, parent, side, along, y, plusX);
            foreach (AudioSource source in piece.GetComponentsInChildren<AudioSource>(true))
                source.enabled = false;
        }

        // Wall layouts, one entry per 6 m segment, from the southwest corner round to the northeast.
        private static string[] GroundCourse(Side side) => side switch
        {
            Side.West => new[] { "Wall Plain", "Wall DoorClosed", "Wall Plain", "Wall BayDoor", "Wall Plain", "Wall Plain", "Wall BayDoor", "Wall DoorClosed", "Wall Plain" },
            Side.East => new[] { "Wall Plain", "Wall BayDoor", "Wall Plain", "Wall Plain", "Wall DoorClosed", "Wall Plain", "Wall BayDoor", "Wall Plain", "Wall DoorClosed" },
            Side.South => new[] { "Wall Plain", "Wall BayDoor", "Wall Plain", "Wall DoorClosed", "Wall Plain", "Wall BayDoor", "Wall Plain" },
            _ => new[] { "Wall Plain", "Wall DoorClosed", "Wall Plain", "Wall Plain", "Wall Plain", "Wall DoorClosed", "Wall Plain" }
        };

        private static string[] UpperCourse(Side side) => side switch
        {
            Side.West => new[] { "Wall Window", "Wall Plain", "Wall Fan", "Wall Window", "Wall Plain", "Wall Window", "Wall Fan", "Wall Plain", "Wall Window" },
            Side.East => new[] { "Wall Plain", "Wall Window", "Wall Plain", "Wall Fan", "Wall Window", "Wall Plain", "Wall Window", "Wall Fan", "Wall Plain" },
            Side.South => new[] { "Wall Window", "Wall Plain", "Wall Window", "Wall Fan", "Wall Window", "Wall Plain", "Wall Window" },
            _ => new[] { "Wall Window", "Wall Plain", "Wall Plain", "Wall Plain", "Wall Plain", "Wall Plain", "Wall Window" }
        };

        private void BuildCeiling()
        {
            Transform ceiling = Group("Ceiling");
            for (int ix = 0; ix < TilesX; ix++)
            {
                for (int iz = 0; iz < TilesZ; iz++)
                {
                    // Skylights in a regular pattern; the rest is plain panelling. None casts a shadow, so the sun reaches the floor.
                    bool skylight = (ix == 1 || ix == 5) && iz % 2 == 1 || ix == 3 && (iz == 2 || iz == 6);
                    string kind = skylight ? "Structures/Ceiling/Ceiling Skylight" : "Structures/Ceiling/Ceiling Closed";
                    GameObject tile = Place(kind, ceiling, new Vector3(-HalfWidth + ix * Tile, WallHeight, -HalfDepth + iz * Tile));
                    NoShadows(tile);
                }
            }

            // A support beam along every grid line under the ceiling.
            Transform beams = Group("Beams", ceiling);
            for (int iz = 1; iz < TilesZ; iz++)
            {
                for (int ix = 0; ix < TilesX; ix++)
                    NoShadows(Place("Structures/Pillars and Beams/Ceiling Support", beams, new Vector3(-HalfWidth + ix * Tile, WallHeight - 0.1f, -HalfDepth + iz * Tile)));
            }
        }
    }
}
