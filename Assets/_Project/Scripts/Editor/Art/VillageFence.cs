using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The village's tall fence: the pack's picket fence pieces stretched up to <see cref="Height"/> (taller than anyone's eyes, so the
    /// land beyond the field stays hidden; the sky, hills and treetops show above it). <see cref="BuildPickets"/> fills the fence line;
    /// the menu item swaps just the fence group (and the distant scenery's sizes) in the existing prefab, so hand edits elsewhere survive.
    /// </summary>
    internal static class VillageFence
    {
        public const float Height = 4f;
        private const string PrefabPath = "Assets/_Project/Maps/Village.prefab";
        private const string WallsName = "Fence Colliders";

        // Picket pieces in a repeating order (natural widths 2.17 and 1.98 m before stretching). The pack's 02b has a plank missing: a gap
        // to see the outside through, so it is left out.
        private static readonly string[] Pieces = { "rpgpp_lt_fence_wood_02a", "rpgpp_lt_fence_wood_02c" };

        /// <summary>Half the thickness of the stretched pickets: the east and west runs stop this far short of the corners, where the north and south runs end.</summary>
        private const float HalfThickness = 0.3f;

        [MenuItem("Tools/Scrubble/Rebuild Village Fence (keeps hand edits)")]
        private static void RebuildInPrefab()
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(PrefabPath) == null)
            {
                Debug.LogWarning("[Scrubble] There is no village map to rebuild the fence in.");
                return;
            }

            RpgKit.Prepare();
            GameObject root = PrefabUtility.LoadPrefabContents(PrefabPath);
            try
            {
                Transform fence = root.transform.Find("Fence");
                for (int i = fence.childCount - 1; i >= 0; i--)
                {
                    if (fence.GetChild(i).name != WallsName)
                        Object.DestroyImmediate(fence.GetChild(i).gameObject);
                }
                BuildPickets(fence, root.layer);
                ResizeDistantScenery(root.transform);
                PrefabUtility.SaveAsPrefabAsset(root, PrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
            AssetDatabase.SaveAssets();
            Debug.Log("[Scrubble] Rebuilt the tall fence in Maps/Village.prefab.");
        }

        // The distant scenery keeps its order in the prefab: set the sizes the generator uses now.
        private static void ResizeDistantScenery(Transform root)
        {
            Transform scenery = root.Find("Backdrop/Distant Scenery");
            if (scenery == null)
                return;

            for (int i = 0; i < VillageBuilder.DistantScenery.Length && i < scenery.childCount; i++)
            {
                (string prefab, _, _, _, _, float scale) = VillageBuilder.DistantScenery[i];
                if (scenery.GetChild(i).name == prefab)
                    scenery.GetChild(i).localScale = Vector3.one * scale;
                else
                    Debug.LogWarning($"[Scrubble] Distant scenery {i} is '{scenery.GetChild(i).name}', not '{prefab}': left alone.");
            }
        }

        public static void BuildPickets(Transform fence, int layer)
        {
            const float hx = VillageBuilder.HalfX;
            const float hz = VillageBuilder.HalfZ;
            Run(fence, layer, new Vector3(-hx - HalfThickness, 0f, -hz), Vector3.right, hx * 2f + HalfThickness * 2f);
            Run(fence, layer, new Vector3(-hx - HalfThickness, 0f, hz), Vector3.right, hx * 2f + HalfThickness * 2f);
            Run(fence, layer, new Vector3(-hx, 0f, -hz + HalfThickness), Vector3.forward, hz * 2f - HalfThickness * 2f);
            Run(fence, layer, new Vector3(hx, 0f, -hz + HalfThickness), Vector3.forward, hz * 2f - HalfThickness * 2f);
        }

        // One straight run of pickets from start along direction, stretched a few percent so the pieces fill it exactly.
        private static void Run(Transform parent, int layer, Vector3 start, Vector3 direction, float length)
        {
            var assets = new Dictionary<string, (GameObject prefab, Bounds bounds)>();
            foreach (string name in Pieces)
            {
                if (assets.ContainsKey(name))
                    continue;
                GameObject prefab = RpgKit.Load(name);
                assets[name] = (prefab, VillageBuilder.LocalBounds(prefab));
            }

            float scale = Height / assets[Pieces[0]].bounds.size.y;

            // As many pieces as come closest to the run's length.
            var chosen = new List<string>();
            float total = 0f;
            while (true)
            {
                string next = Pieces[chosen.Count % Pieces.Length];
                float width = assets[next].bounds.size.x * scale;
                if (total + width * 0.5f > length)
                    break;
                chosen.Add(next);
                total += width;
            }
            float stretch = length / total;

            float yaw = Mathf.Atan2(-direction.z, direction.x) * Mathf.Rad2Deg;
            Quaternion rotation = Quaternion.Euler(0f, yaw, 0f);
            float along = 0f;
            foreach (string name in chosen)
            {
                (GameObject prefab, Bounds bounds) = assets[name];
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
                go.transform.localScale = new Vector3(scale * stretch, scale, scale);
                go.transform.localRotation = rotation;
                float width = bounds.size.x * scale * stretch;
                Vector3 centre = Vector3.Scale(bounds.center, go.transform.localScale);
                // The piece's middle sits on the fence line; its base on the ground.
                go.transform.localPosition = start + direction * (along + width * 0.5f) - rotation * new Vector3(centre.x, 0f, centre.z);
                ScrubbleSceneBuilder.SetLayerRecursively(go, layer);
                along += width;
            }
        }
    }
}
