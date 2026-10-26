using System.Collections.Generic;
using Scrubble.Drawing;
using Scrubble.World;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Builds the village map prefab from the "RPG Poly Pack - Lite": an open meadow (40 x 52 m, about the size of the theater and
    /// hangar) closed in by a wooden fence, the 4:3 canvas on a big timber frame between two of the pack's houses at the north end,
    /// the drawing podium in the field, scattered cover (trees, a well, a wagon, market stalls, rocks, crates, benches), and the pack's
    /// hills, mountain and clouds beyond the fence under a sunny procedural sky. The pack ships without colliders, so every solid
    /// piece gets a simple box or trunk collider here. Units are metres; the ground is at y = 0 and the screen at +Z faces the field.
    /// </summary>
    internal sealed partial class VillageBuilder
    {
        // The fenced field.
        public const float HalfX = 20f;
        public const float HalfZ = 26f;

        // Screen (4:3), on the timber frame at the north end.
        public const float ScreenZ = 23.9f;
        public const float ScreenWidth = 13.33f;
        public const float ScreenHeight = 10f;
        public const float ScreenCenterY = 6.8f;
        /// <summary>The drawer stands this far in front of the screen (the same view distance as the ship).</summary>
        public const float PodiumZ = ScreenZ - 15f;
        /// <summary>Matches CameraRigConfig's first-person eye height, so the drawer's view is their avatar's eyes.</summary>
        public const float DrawerEyeHeight = 1f;
        public const float WinnersZ = 20.5f;

        // The spawn area (audience), kept free of solid props.
        private static readonly Vector2 SpawnCentre = new(0f, -10f);
        private static readonly Vector2 SpawnSize = new(20f, 10f);

        private const string MeshFolder = "Assets/_Project/Art/Generated/Meshes";
        private const string MaterialFolder = "Assets/_Project/Materials";

        private readonly Transform root;
        private readonly int layer;
        private readonly string mapName;
        private readonly HashSet<string> meshNames = new();
        private readonly Dictionary<string, GameObject> prefabs = new();
        /// <summary>Everything solid that was placed (x, z, radius): flowers and grass keep off these spots.</summary>
        private readonly List<Vector3> footprints = new();

        private Material wood;
        private Material gold;
        private Material ground;
        private Material sky;

        private Transform screen;
        private CanvasScreenDisplay screenDisplay;
        private DrawingPodium podium;
        private SpawnArea spawnArea;
        private TheaterBounds bounds;
        private Transform overviewPose;
        private TeleportZone[] stagePlaces;
        private Transform ceremonyPose;
        private readonly List<PickupSpawnSurface> pickupSurfaces = new();

        public VillageBuilder(string mapName)
        {
            this.mapName = mapName;
            layer = ScrubbleSceneBuilder.EnsureLayer(ScrubbleSceneBuilder.EnvironmentLayerName);
            root = new GameObject(mapName).transform;
        }

        public GameObject Build()
        {
            RpgKit.Prepare();
            ScrubbleSceneBuilder.EnsureAssetFolder(MeshFolder);
            CreateMaterials();

            BuildGround();
            BuildFence();
            BuildScreen();
            BuildGameplayPoints();
            BuildWinnersCrates();
            BuildHouses();
            BuildScatter();
            BuildFlora();
            BuildBackdrop();
            BuildLighting();

            var mapRoot = root.gameObject.AddComponent<MapRoot>();
            ScrubbleSceneBuilder.Wire(mapRoot,
                ("screen", screen), ("screenDisplay", screenDisplay), ("podium", podium), ("spawnArea", spawnArea), ("bounds", bounds),
                ("overviewPose", overviewPose), ("ceremonyPose", ceremonyPose), ("skybox", sky));
            ScrubbleSceneBuilder.WireArray(mapRoot, "stagePlaces", stagePlaces);
            ScrubbleSceneBuilder.WireArray(mapRoot, "pickupSurfaces", pickupSurfaces.ToArray());
            WinnersPodiums.Apply(root.gameObject, WinnersPodiums.Village);

            ScrubbleSceneBuilder.SetLayerRecursively(root.gameObject, layer);
            return root.gameObject;
        }

        // ---------- Materials ----------

        private void CreateMaterials()
        {
            // A little darker than white: the toon shading brightens vertex colours.
            wood = ScrubbleSceneBuilder.ToonMaterial("Toon_VillageWood", new Color(0.62f, 0.58f, 0.54f), useVertexColor: true, rim: 0.05f, specular: 0.05f, ambient: 0.4f);
            gold = ScrubbleSceneBuilder.ToonMaterial("Toon_VillageGold", Color.white, useVertexColor: true, rim: 0.1f, specular: 0.5f);
            ground = ScrubbleSceneBuilder.ToonMaterial("Toon_VillageGround", new Color(0.78f, 0.78f, 0.78f), useVertexColor: true, rim: 0f, ambient: 0.5f);

            sky = LoadOrCreateMaterial("VillageSky", "Skybox/Procedural");
            sky.SetFloat("_SunSize", 0.05f);
            sky.SetFloat("_SunSizeConvergence", 5f);
            sky.SetFloat("_AtmosphereThickness", 0.9f);
            sky.SetColor("_SkyTint", new Color(0.42f, 0.58f, 0.82f));
            sky.SetColor("_GroundColor", new Color(0.6f, 0.72f, 0.55f));
            sky.SetFloat("_Exposure", 1.3f);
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
                throw new System.InvalidOperationException($"Duplicate village mesh name '{name}'.");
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

        /// <summary>Puts an instance of one of the pack's prefabs in the map (still linked to the pack's prefab).</summary>
        private GameObject Place(string prefabName, Transform parent, Vector3 position, float yaw = 0f, float scale = 1f)
        {
            if (!prefabs.TryGetValue(prefabName, out GameObject prefab))
                prefabs[prefabName] = prefab = RpgKit.Load(prefabName);

            var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent != null ? parent : root);
            go.transform.localPosition = position;
            go.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            go.transform.localScale = Vector3.one * scale;
            return go;
        }

        /// <summary>The bounds of an instance's meshes in its own local space (its scale is not included).</summary>
        private static Bounds LocalBounds(GameObject go)
        {
            Matrix4x4 toLocal = go.transform.worldToLocalMatrix;
            Bounds result = default;
            bool any = false;
            foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>())
            {
                Mesh mesh = filter.sharedMesh;
                if (mesh == null)
                    continue;

                Matrix4x4 toRoot = toLocal * filter.transform.localToWorldMatrix;
                Vector3 c = mesh.bounds.center;
                Vector3 e = mesh.bounds.extents;
                for (int i = 0; i < 8; i++)
                {
                    var corner = new Vector3((i & 1) == 0 ? -e.x : e.x, (i & 2) == 0 ? -e.y : e.y, (i & 4) == 0 ? -e.z : e.z);
                    Vector3 point = toRoot.MultiplyPoint3x4(c + corner);
                    if (!any)
                    {
                        result = new Bounds(point, Vector3.zero);
                        any = true;
                    }
                    else
                    {
                        result.Encapsulate(point);
                    }
                }
            }
            return result;
        }

        /// <summary>A solid box round the instance's meshes (a little smaller than them so a roof or a rim does not snag walkers).</summary>
        private BoxCollider AddBox(GameObject go, float shrink = 0.92f)
        {
            Bounds b = LocalBounds(go);
            var box = go.AddComponent<BoxCollider>();
            box.center = b.center;
            box.size = new Vector3(b.size.x * shrink, b.size.y, b.size.z * shrink);
            return box;
        }

        /// <summary>A trunk-sized capsule at the foot of the instance's meshes (the leaves are well above head height).</summary>
        private CapsuleCollider AddTrunk(GameObject go, float radius)
        {
            Bounds b = LocalBounds(go);
            Vector3 foot = LowestPoint(go);
            var capsule = go.AddComponent<CapsuleCollider>();
            capsule.radius = radius / Mathf.Max(go.transform.localScale.x, 0.01f);
            capsule.height = b.max.y;
            capsule.center = new Vector3(foot.x, b.max.y * 0.5f, foot.z);
            return capsule;
        }

        // Average position (in the instance's local space) of the vertices nearest the ground: where a tree's trunk stands.
        private static Vector3 LowestPoint(GameObject go)
        {
            Matrix4x4 toLocal = go.transform.worldToLocalMatrix;
            float lowest = float.MaxValue;
            var points = new List<Vector3>();
            foreach (MeshFilter filter in go.GetComponentsInChildren<MeshFilter>())
            {
                if (filter.sharedMesh == null)
                    continue;
                Matrix4x4 toRoot = toLocal * filter.transform.localToWorldMatrix;
                foreach (Vector3 vertex in filter.sharedMesh.vertices)
                {
                    Vector3 point = toRoot.MultiplyPoint3x4(vertex);
                    points.Add(point);
                    lowest = Mathf.Min(lowest, point.y);
                }
            }

            Vector3 sum = Vector3.zero;
            int count = 0;
            foreach (Vector3 point in points)
            {
                if (point.y > lowest + 0.35f)
                    continue;
                sum += point;
                count++;
            }
            return count > 0 ? sum / count : Vector3.zero;
        }

        private static bool InSpawnArea(float x, float z, float margin = 0f) =>
            Mathf.Abs(x - SpawnCentre.x) <= SpawnSize.x * 0.5f + margin && Mathf.Abs(z - SpawnCentre.y) <= SpawnSize.y * 0.5f + margin;

        // ---------- The ground ----------

        private void BuildGround()
        {
            Transform parent = Group("Ground");

            // One big flat meadow, painted with soft patches of lighter and darker grass and a dirt road (vertex colours). The grid is
            // fine over the field and stretches out towards the horizon, so the sky meets the hills, not an edge.
            const int cells = 200;
            const float fine = 40f;       // Metres (each side of the centre) covered by the fine part of the grid.
            const float reach = 300f;     // Half the size of the whole meadow.
            const float fineShare = 0.6f; // Share of the cells in the fine part.
            Color32 grass = Col("62a03c");
            Color32 light = Col("80b24a");
            Color32 dark = Col("4d8535");
            Color32 dirt = Col("a8895b");
            Color32 worn = Col("b99c6c");

            float Coordinate(float fraction)
            {
                float t = (fraction - 0.5f) * 2f;
                float a = Mathf.Abs(t);
                float distance = a <= fineShare ? a / fineShare * fine : fine + (reach - fine) * Mathf.Pow((a - fineShare) / (1f - fineShare), 2f);
                return Mathf.Sign(t) * distance;
            }

            var meadow = new MeshBuilder();
            meadow.Grid(cells, cells,
                (u, v) => new Vector3(Coordinate(u), 0f, -Coordinate(v)), // Wound so the surface faces up.
                (u, v) =>
                {
                    float x = Coordinate(u);
                    float z = -Coordinate(v);
                    float big = Mathf.PerlinNoise(x * 0.03f + 111f, z * 0.03f + 207f);
                    float small = Mathf.PerlinNoise(x * 0.15f + 33f, z * 0.15f + 91f);
                    float t = Mathf.Clamp01(big * 0.6f + small * 0.4f);
                    Color32 colour = t < 0.5f ? Color32.Lerp(dark, grass, t * 2f) : Color32.Lerp(grass, light, (t - 0.5f) * 2f);

                    // The road: from the south end of the field to the drawing podium, with a worn circle round the podium.
                    float wobble = (Mathf.PerlinNoise(z * 0.2f, 5f) - 0.5f) * 0.8f;
                    float roadEdge = 1.7f + wobble;
                    float onRoad = z > -HalfZ - 2f && z < PodiumZ + 1f ? Mathf.Clamp01((roadEdge - Mathf.Abs(x)) / 0.6f) : 0f;
                    float plaza = Mathf.Clamp01((3.4f + wobble - Vector2.Distance(new Vector2(x, z), new Vector2(0f, PodiumZ))) / 0.7f);
                    float dirtAmount = Mathf.Max(onRoad, plaza);
                    Color32 road = Color32.Lerp(dirt, worn, Mathf.PerlinNoise(x * 0.5f + 8f, z * 0.5f + 2f));
                    return Color32.Lerp(colour, road, dirtAmount);
                });
            MeshObject("Meadow", parent, meadow, ground, castShadows: false);

            // The walking surface: one invisible slab under the field and a margin around it.
            Collider(parent, "Ground Collider", new Vector3(0f, -0.5f, 0f), new Vector3(HalfX * 2f + 40f, 1f, HalfZ * 2f + 40f));
        }

        // ---------- The fence ----------

        private void BuildFence()
        {
            Transform fence = Group("Fence");

            // Corner pieces first (their two arms point along -X and -Z at yaw 0), then straight rails between them, stretched a few
            // percent so the pieces meet exactly.
            const float arm = 2.75f;
            (Vector3 position, float yaw)[] corners =
            {
                (new Vector3(HalfX, 0f, HalfZ), 0f), (new Vector3(HalfX, 0f, -HalfZ), 90f),
                (new Vector3(-HalfX, 0f, -HalfZ), 180f), (new Vector3(-HalfX, 0f, HalfZ), 270f)
            };
            foreach ((Vector3 position, float yaw) in corners)
                Place("rpgpp_lt_fence_wood_01_corner_a", fence, position, yaw);

            const float piece = 3.02f;
            RailRun(fence, new Vector3(-HalfX + arm, 0f, -HalfZ), Vector3.right, (HalfX - arm) * 2f, piece, 0f);
            RailRun(fence, new Vector3(-HalfX + arm, 0f, HalfZ), Vector3.right, (HalfX - arm) * 2f, piece, 0f);
            RailRun(fence, new Vector3(-HalfX, 0f, -HalfZ + arm), Vector3.forward, (HalfZ - arm) * 2f, piece, 90f);
            RailRun(fence, new Vector3(HalfX, 0f, -HalfZ + arm), Vector3.forward, (HalfZ - arm) * 2f, piece, 90f);

            // Invisible walls on the fence line, taller than the fence: nobody gets over it, jumping or flung.
            Transform walls = Group("Fence Colliders", fence);
            const float height = 5f;
            const float thickness = 0.8f;
            Collider(walls, "South", new Vector3(0f, height * 0.5f, -HalfZ), new Vector3(HalfX * 2f + thickness, height, thickness));
            Collider(walls, "North", new Vector3(0f, height * 0.5f, HalfZ), new Vector3(HalfX * 2f + thickness, height, thickness));
            Collider(walls, "West", new Vector3(-HalfX, height * 0.5f, 0f), new Vector3(thickness, height, HalfZ * 2f));
            Collider(walls, "East", new Vector3(HalfX, height * 0.5f, 0f), new Vector3(thickness, height, HalfZ * 2f));
        }

        private void RailRun(Transform parent, Vector3 start, Vector3 direction, float length, float pieceLength, float yaw)
        {
            int count = Mathf.RoundToInt(length / pieceLength);
            float step = length / count;
            for (int i = 0; i < count; i++)
            {
                GameObject rail = Place(i % 2 == 0 ? "rpgpp_lt_fence_wood_01a" : "rpgpp_lt_fence_wood_01b", parent, start + direction * (step * (i + 0.5f)), yaw);
                rail.transform.localScale = new Vector3(step / pieceLength, 1f, 1f);
            }
        }

        // ---------- The screen: a timber frame between two houses ----------

        private void BuildScreen()
        {
            Transform parent = Group("Screen");
            const float frameZ = ScreenZ + 0.35f;

            // Backing board behind the canvas, so the gap between canvas and frame is wood, not sky.
            var backing = new MeshBuilder();
            backing.RoundedBox(new Vector3(0f, ScreenCenterY, 0f), new Vector3(ScreenWidth + 0.8f, ScreenHeight + 0.8f, 0.2f), 0.04f, Col("4b3220"), 1);
            MeshObject("Screen Backing", parent, backing, wood, position: new Vector3(0f, 0f, ScreenZ + 0.15f));

            // The frame: two round posts with pointed tops, a top beam and a bottom beam, lashed with bands, on stone footings.
            const float postX = ScreenWidth * 0.5f + 0.85f;
            float top = ScreenCenterY + ScreenHeight * 0.5f + 0.9f;
            float bottom = ScreenCenterY - ScreenHeight * 0.5f - 0.5f;
            Color32 postColour = Col("7b5a39");
            Color32 beamColour = Col("6a4a2d");
            Color32 bandColour = Col("3b2a1b");
            Color32 tipColour = Col("c9a36a");
            Color32 stone = Col("8d9097");
            var timber = new MeshBuilder();
            float postHeight = top + 1.3f;
            foreach (float side in new[] { -1f, 1f })
            {
                timber.Cylinder(new Vector3(side * postX, postHeight * 0.5f - 0.2f, frameZ), 0.6f, postHeight, 9, postColour);
                timber.Cylinder(new Vector3(side * postX, postHeight - 0.2f + 0.3f, frameZ), 0.6f, 0.6f, 9, tipColour, topRadius: 0.06f);
                foreach (float y in new[] { top, bottom })
                    timber.Cylinder(new Vector3(side * postX, y, frameZ), 0.7f, 0.24f, 9, bandColour);
                timber.RoundedBox(new Vector3(side * postX, 0.2f, frameZ), new Vector3(1.9f, 0.5f, 1.9f), 0.12f, stone, 2);
            }
            float topLength = (postX + 1.2f) * 2f;
            timber.Cylinder(new Vector3(0f, top, frameZ - 0.05f), 0.52f, topLength, 9, beamColour, Quaternion.Euler(0f, 0f, 90f));
            timber.Cylinder(new Vector3(0f, bottom, frameZ - 0.05f), 0.5f, postX * 2f, 9, beamColour, Quaternion.Euler(0f, 0f, 90f));
            foreach (float side in new[] { -1f, 1f })
                timber.Cylinder(new Vector3(side * (postX + 1.2f), top, frameZ - 0.05f), 0.52f, 0.5f, 9, tipColour, Quaternion.Euler(0f, 0f, 90f), 0.08f);
            MeshObject("Screen Frame", parent, timber, wood);

            // Shields hung along the bottom beam, banners on the posts.
            float[] shieldXs = { -5.4f, -2.7f, 0f, 2.7f, 5.4f };
            for (int i = 0; i < shieldXs.Length; i++)
                Place(i % 2 == 0 ? "rpgpp_lt_shield_wall_01a" : "rpgpp_lt_shield_wall_01b", parent, new Vector3(shieldXs[i], bottom, frameZ - 0.62f), 180f, 1.15f);
            foreach (float side in new[] { -1f, 1f })
                Place(side < 0f ? "rpgpp_lt_banner_01a" : "rpgpp_lt_banner_01b", parent, new Vector3(side * postX, top - 0.6f, frameZ - 0.62f), 180f, 1.5f);

            // Footings and solid collision: the frame, and everything between it and the fence.
            Collider(parent, "Frame Collider", new Vector3(0f, 7f, frameZ + 0.7f), new Vector3(postX * 2f + 2f, 14f, 2.8f));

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

            footprints.Add(new Vector3(0f, frameZ, 9f));
        }

        // ---------- Gameplay points ----------

        private void BuildGameplayPoints()
        {
            Transform points = Group("Gameplay");

            // Podium: the drawer stands here; the camera frames the screen from the drawer's own eyes.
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

            // Players spawn on the open grass between the road's south end and the middle of the field.
            spawnArea = new GameObject("Spawn Area").AddComponent<SpawnArea>();
            spawnArea.transform.SetParent(points, false);
            spawnArea.transform.localPosition = new Vector3(SpawnCentre.x, 0f, SpawnCentre.y);
            ScrubbleSceneBuilder.SetVector2(spawnArea, "size", SpawnSize);

            var field = new GameObject("Pickup Surface (Field)").AddComponent<PickupSpawnSurface>();
            field.transform.SetParent(points, false);
            field.transform.localPosition = new Vector3(0f, 0.4f, -1f);
            ScrubbleSceneBuilder.SetVector2(field, "size", new Vector2(HalfX * 2f - 4f, HalfZ * 2f - 6f));
            pickupSurfaces.Add(field);

            // The playable volume: the fenced field, with headroom for jumps and thrown players.
            bounds = new GameObject("Village Bounds").AddComponent<TheaterBounds>();
            bounds.transform.SetParent(points, false);
            bounds.transform.localPosition = new Vector3(0f, -3f, 0f);
            ScrubbleSceneBuilder.SetVector3(bounds, "size", new Vector3(HalfX * 2f + 2f, 40f, HalfZ * 2f + 2f));

            overviewPose = ScrubbleSceneBuilder.Pivot("Overview Pose", points, new Vector3(0f, 8f, -22f));
            overviewPose.LookAt(screen.position);
        }

        /// <summary>Winners' blocks: 1st in the middle (tallest), 2nd left, 3rd right, facing the audience. Rebuilt by <see cref="WinnersPodiums"/>.</summary>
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

            ceremonyPose = ScrubbleSceneBuilder.Pivot("Ceremony Pose", root, new Vector3(0f, 4.5f, 8f));
            ceremonyPose.LookAt(new Vector3(0f, 2.4f, WinnersZ));
        }

        // ---------- Lighting ----------

        private void BuildLighting()
        {
            Transform lights = Group("Lighting");
            // The sun: warm, with soft shadows. It travels towards +Z, so it lights the frame's face that the players see.
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.transform.SetParent(lights, false);
            sun.type = LightType.Directional;
            sun.color = new Color(1f, 0.96f, 0.86f);
            sun.intensity = 1.25f;
            sun.shadows = LightShadows.Soft;
            sun.shadowStrength = 0.75f;
            sun.transform.rotation = Quaternion.Euler(48f, 18f, 0f);
            RenderSettings.sun = sun;
        }
    }
}
