using Scrubble.World;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The winners' podium of each map: three big rounded blocks (1st in the middle and tallest) that stand in a group which is
    /// switched off until the game-over ceremony. <see cref="Apply"/> rebuilds the blocks, colliders and teleport spots and
    /// re-aims the ceremony camera; everything else in the map prefab is left as it is, so hand edits elsewhere survive.
    /// The map builders call it too, so regenerating a map gives the same podium.
    /// </summary>
    internal static class WinnersPodiums
    {
        public const string GroupName = "Winners Podium";

        private const float Width = 3f;
        private const float Spacing = 3.4f;
        private const float EdgeRadius = 0.12f;
        private const float SpotRadius = 1.6f;

        private static readonly float[] Heights = { 1.4f, 1f, 0.7f };
        private static readonly string[] Colours = { "e8b92e", "c3c9d1", "c47a3f" };

        /// <summary>Where a map's podium stands and how the ceremony camera sees it.</summary>
        public readonly struct Site
        {
            public readonly string PrefabPath;
            public readonly float Z;
            public readonly float FloorY;
            /// <summary>The way the winners face (towards the audience).</summary>
            public readonly float FacingYaw;
            public readonly Vector3 CameraPosition;
            public readonly Vector3 CameraTarget;

            public Site(string prefabPath, float z, float floorY, float facingYaw, Vector3 cameraPosition, Vector3 cameraTarget)
            {
                PrefabPath = prefabPath;
                Z = z;
                FloorY = floorY;
                FacingYaw = facingYaw;
                CameraPosition = cameraPosition;
                CameraTarget = cameraTarget;
            }
        }

        // Theater and hangar: on the stage, audience behind the camera. Ship: on the raised front deck (the bow points to -Z),
        // facing the main deck, with the camera between the mast and the stairs.
        public static readonly Site Theater = new("Assets/_Project/Maps/Theater.prefab", 21.5f, 1.2f, 180f, new Vector3(0f, 5f, 12f), new Vector3(0f, 2.4f, 21.5f));
        public static readonly Site Hangar = new("Assets/_Project/Maps/Hangar.prefab", 22.8f, 1.2f, 180f, new Vector3(0f, 5f, 13f), new Vector3(0f, 2.4f, 22.8f));
        public static readonly Site Ship = new("Assets/_Project/Maps/Ship.prefab", -23f, 1.8f, 0f, new Vector3(0f, 3.6f, -12.5f), new Vector3(0f, 3.8f, -23f));
        // Village: on the grass in front of the screen's timber frame, audience on the field behind the camera.
        public static readonly Site Village = new("Assets/_Project/Maps/Village.prefab", 20.5f, 0f, 180f, new Vector3(0f, 4.5f, 8f), new Vector3(0f, 2.4f, 20.5f));

        [MenuItem("Tools/Scrubble/Resize Winners Podiums (keeps hand edits)")]
        public static void ResizeAll()
        {
            foreach (Site site in new[] { Theater, Hangar, Ship, Village })
                ResizeInPrefab(site);
            AssetDatabase.SaveAssets();
            Debug.Log("[Scrubble] Winners podiums resized in the Theater, Hangar, Ship and Village prefabs.");
        }

        private static void ResizeInPrefab(Site site)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(site.PrefabPath) == null)
                return;

            GameObject root = PrefabUtility.LoadPrefabContents(site.PrefabPath);
            try
            {
                Apply(root, site);
                PrefabUtility.SaveAsPrefabAsset(root, site.PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Rebuilds the podium inside a map (prefab contents or a map being generated).</summary>
        public static void Apply(GameObject root, Site site)
        {
            var map = root.GetComponent<MapRoot>();
            var serialized = new SerializedObject(map);
            SerializedProperty places = serialized.FindProperty("stagePlaces");

            var zones = new TeleportZone[3];
            for (int i = 0; i < zones.Length; i++)
                zones[i] = (TeleportZone)places.GetArrayElementAtIndex(i).objectReferenceValue;

            Transform group = FindDeep(root.transform, GroupName);
            if (group == null)
            {
                group = new GameObject(GroupName) { layer = zones[0].gameObject.layer }.transform;
                group.SetParent(zones[0].transform.parent, false);
            }
            group.localPosition = Vector3.zero;
            group.localRotation = Quaternion.identity;
            group.localScale = Vector3.one;

            // The audience looks along the winners' facing turned round: the second place stands on the audience's left.
            float audienceRight = Mathf.Approximately(site.FacingYaw, 180f) ? 1f : -1f;
            float[] xs = { 0f, -Spacing * audienceRight, Spacing * audienceRight };

            for (int i = 0; i < zones.Length; i++)
            {
                float height = Heights[i];
                Transform block = FindDeep(root.transform, $"Place {i + 1} Block") ?? FindDeep(root.transform, $"Place {i + 1} Crate");
                Transform collider = FindDeep(root.transform, $"Place {i + 1} Collider");

                RebuildBlock(block, group, new Vector3(xs[i], site.FloorY, site.Z), height, Colours[i]);
                RebuildCollider(collider, group, new Vector3(xs[i], site.FloorY + height * 0.5f, site.Z), height);

                zones[i].transform.SetPositionAndRotation(
                    new Vector3(xs[i], site.FloorY + height + 0.05f, site.Z), Quaternion.Euler(0f, site.FacingYaw, 0f));
                var zone = new SerializedObject(zones[i]);
                zone.FindProperty("radius").floatValue = SpotRadius;
                zone.ApplyModifiedPropertiesWithoutUndo();
            }

            var pose = (Transform)serialized.FindProperty("ceremonyPose").objectReferenceValue;
            pose.position = site.CameraPosition;
            pose.LookAt(site.CameraTarget);

            serialized.FindProperty("winnersPodium").objectReferenceValue = group.gameObject;
            serialized.ApplyModifiedPropertiesWithoutUndo();
            group.gameObject.SetActive(false);
        }

        private static void RebuildBlock(Transform block, Transform group, Vector3 position, float height, string colour)
        {
            block.SetParent(group, true);
            block.SetPositionAndRotation(position, Quaternion.identity);
            block.localScale = Vector3.one;

            var builder = new MeshBuilder();
            builder.RoundedBox(new Vector3(0f, height * 0.5f, 0f), new Vector3(Width, height, Width), EdgeRadius, ScrubbleColour(colour), 3);

            var filter = block.GetComponent<MeshFilter>();
            Mesh fresh = builder.ToMesh(filter.sharedMesh != null ? filter.sharedMesh.name : block.name);
            if (filter.sharedMesh != null)
            {
                // Same mesh asset, new shape: everything that points at it keeps working. (Setting the data through the mesh API makes
                // the editor upload it to the GPU; copying the serialized data would leave the old shape on screen until a restart.)
                Mesh target = filter.sharedMesh;
                target.Clear();
                target.SetVertices(fresh.vertices);
                target.SetNormals(fresh.normals);
                target.SetUVs(0, fresh.uv);
                target.SetColors(fresh.colors32);
                target.SetTriangles(fresh.triangles, 0);
                target.RecalculateBounds();
                Object.DestroyImmediate(fresh);
                EditorUtility.SetDirty(target);
            }
            else
            {
                filter.sharedMesh = fresh;
            }
        }

        private static void RebuildCollider(Transform collider, Transform group, Vector3 position, float height)
        {
            collider.SetParent(group, true);
            collider.SetPositionAndRotation(position, Quaternion.identity);
            collider.localScale = Vector3.one;
            var box = collider.GetComponent<BoxCollider>();
            box.center = Vector3.zero;
            box.size = new Vector3(Width, height, Width);
        }

        private static Color32 ScrubbleColour(string hex)
        {
            ColorUtility.TryParseHtmlString("#" + hex, out Color color);
            return color;
        }

        private static Transform FindDeep(Transform parent, string name)
        {
            foreach (Transform child in parent.GetComponentsInChildren<Transform>(true))
            {
                if (child.name == name)
                    return child;
            }
            return null;
        }
    }
}
