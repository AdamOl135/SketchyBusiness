using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// The ship's collision fixes. The pack's rail only has a collider high above the deck and its barrels have none, so the edge of
    /// the ship is an open drop. This finds the walkable deck with downward rays and puts a low invisible curb round its edge (a jump
    /// or a throw still clears it, so falling into the sea stays possible), and gives the barrels colliders.
    /// </summary>
    internal static class ShipHull
    {
        public const string FenceName = "Hull Fence";
        public const string RampsName = "Stair Ramps";
        private const float Cell = 0.5f;
        private const float CurbHeight = 0.55f;
        private const float MinX = -16f, MaxX = 16f, MinZ = -45f, MaxZ = 56f;

        // Collider names that are not floor: the rail and masts hang above the deck and the basket is a rope net at the bow.
        private static bool IsFloor(Collider collider) =>
            collider.name != "Rail" && !collider.name.StartsWith("Mast") && collider.name != "front_basket";

        /// <summary>Solid barrels (they are decoration with no collider in the pack).</summary>
        public static int AddBarrelColliders(GameObject ship)
        {
            int added = 0;
            foreach (MeshRenderer renderer in ship.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name.StartsWith("Barrel") && renderer.GetComponent<Collider>() == null)
                {
                    renderer.gameObject.AddComponent<MeshCollider>();
                    added++;
                }
            }
            return added;
        }

        /// <summary>
        /// Solid wedges instead of the stairs' own colliders. The pack's steps rise 0.5 m every 0.25 m, which a walking player can not climb,
        /// so the quarterdeck and the foredeck were out of reach; the wedges have a gentle slope through the steps' noses.
        /// </summary>
        public static void RebuildRamps(GameObject ship, int layer)
        {
            Transform old = ship.transform.Find(RampsName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);

            foreach (MeshRenderer renderer in ship.GetComponentsInChildren<MeshRenderer>(true))
            {
                if (renderer.name == "Staircase" || renderer.name == "Small_Steps")
                {
                    foreach (Collider collider in renderer.GetComponents<Collider>())
                        Object.DestroyImmediate(collider);
                }
            }

            var group = new GameObject(RampsName).transform;
            group.SetParent(ship.transform, false);
            AddRamp(group, "Stairs Port", new Vector3(-8f, -0.1f, 26.2f), new Vector3(-8f, 4.4f, 33.2f), 6.5f);
            AddRamp(group, "Stairs Starboard", new Vector3(8f, -0.1f, 26.2f), new Vector3(8f, 4.4f, 33.2f), 6.5f);
            AddRamp(group, "Foredeck Steps", new Vector3(-0.5f, -0.1f, -14.9f), new Vector3(-0.5f, 1.8f, -17f), 7f);
            SetLayer(group.gameObject, layer);
        }

        private static void AddRamp(Transform parent, string name, Vector3 bottom, Vector3 top, float width)
        {
            Vector3 along = top - bottom;
            float length = along.magnitude;
            Vector3 direction = along.normalized;
            Vector3 up = Vector3.Cross(direction, Vector3.right);
            if (up.y < 0f)
                up = -up;
            up.Normalize();

            // A deep wedge: its top is the walking surface and the rest sits inside the solid stairs.
            const float thickness = 3f;
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = (bottom + top) * 0.5f - up * (thickness * 0.5f);
            go.transform.localRotation = Quaternion.LookRotation(direction, up);
            go.AddComponent<BoxCollider>().size = new Vector3(width, thickness, length);
        }

        /// <summary>Replaces the curb round the deck's edge. <paramref name="ship"/> must be in an open scene, unrotated and unscaled.</summary>
        public static int RebuildFence(GameObject ship, int layer)
        {
            Transform old = ship.transform.Find(FenceName);
            if (old != null)
                Object.DestroyImmediate(old.gameObject);
            Physics.SyncTransforms();

            int columns = Mathf.CeilToInt((MaxX - MinX) / Cell);
            int rows = Mathf.CeilToInt((MaxZ - MinZ) / Cell);
            var ground = new float[columns, rows];
            Vector3 origin = ship.transform.position;
            for (int i = 0; i < columns; i++)
            {
                for (int j = 0; j < rows; j++)
                {
                    float best = float.NaN;
                    Vector3 start = origin + new Vector3(MinX + (i + 0.5f) * Cell, 15f, MinZ + (j + 0.5f) * Cell);
                    foreach (RaycastHit hit in Physics.RaycastAll(start, Vector3.down, 30f))
                    {
                        float y = hit.point.y - origin.y;
                        if (hit.normal.y > 0.6f && y > -0.6f && y < 5f && hit.collider.transform.IsChildOf(ship.transform) && IsFloor(hit.collider)
                            && (float.IsNaN(best) || y > best))
                            best = y;
                    }
                    ground[i, j] = best;
                }
            }

            // Cells next to the floor but without floor of their own: the ring of the curb. Each remembers the height it stands at.
            var ring = new float[columns, rows];
            for (int i = 0; i < columns; i++)
            {
                for (int j = 0; j < rows; j++)
                {
                    ring[i, j] = float.NaN;
                    if (!float.IsNaN(ground[i, j]))
                        continue;
                    float height = float.NegativeInfinity;
                    for (int di = -1; di <= 1; di++)
                    {
                        for (int dj = -1; dj <= 1; dj++)
                        {
                            int ni = i + di, nj = j + dj;
                            if (ni >= 0 && nj >= 0 && ni < columns && nj < rows && !float.IsNaN(ground[ni, nj]))
                                height = Mathf.Max(height, ground[ni, nj]);
                        }
                    }
                    if (!float.IsNegativeInfinity(height))
                        ring[i, j] = Mathf.Round(height / Cell) * Cell;
                }
            }

            // Merge runs along x, then identical runs on consecutive rows, so there are a few dozen boxes rather than thousands.
            var group = new GameObject(FenceName).transform;
            group.SetParent(ship.transform, false);
            var open = new Dictionary<(int start, int end, float height), (int firstRow, int lastRow)>();
            int count = 0;
            for (int j = 0; j <= rows; j++)
            {
                var runs = new List<(int start, int end, float height)>();
                if (j < rows)
                {
                    int i = 0;
                    while (i < columns)
                    {
                        if (float.IsNaN(ring[i, j]))
                        {
                            i++;
                            continue;
                        }
                        int start = i;
                        float height = ring[i, j];
                        while (i + 1 < columns && !float.IsNaN(ring[i + 1, j]) && ring[i + 1, j] == height)
                            i++;
                        runs.Add((start, i, height));
                        i++;
                    }
                }

                var finished = new List<(int start, int end, float height)>();
                foreach (var key in open.Keys)
                {
                    if (!runs.Contains(key))
                        finished.Add(key);
                }
                foreach (var key in finished)
                {
                    count += AddBox(group, key, open[key].firstRow, open[key].lastRow);
                    open.Remove(key);
                }
                foreach (var run in runs)
                {
                    if (open.TryGetValue(run, out var span))
                        open[run] = (span.firstRow, j);
                    else
                        open[run] = (j, j);
                }
            }

            SetLayer(group.gameObject, layer);
            return count;
        }

        private static int AddBox(Transform parent, (int start, int end, float height) run, int firstRow, int lastRow)
        {
            float width = (run.end - run.start + 1) * Cell;
            float depth = (lastRow - firstRow + 1) * Cell;
            var go = new GameObject("Curb");
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(MinX + run.start * Cell + width * 0.5f, run.height + CurbHeight * 0.5f - 0.3f, MinZ + firstRow * Cell + depth * 0.5f);
            go.AddComponent<BoxCollider>().size = new Vector3(width, CurbHeight + 0.6f, depth);
            return 1;
        }

        private static void SetLayer(GameObject go, int layer)
        {
            go.layer = layer;
            foreach (Transform child in go.transform)
                SetLayer(child.gameObject, layer);
        }

        /// <summary>The fixes on the existing Ship.prefab (keeps hand edits): no wall behind the screen, solid barrels, a curb round the deck.</summary>
        public static void FixPrefab(string prefabPath)
        {
            var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath);
            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
            instance.transform.position = new Vector3(2000f, 0f, 0f); // Away from anything else in the open scene.
            try
            {
                Transform barrier = instance.transform.Find("Screen Barrier");
                if (barrier != null)
                    Object.DestroyImmediate(barrier.gameObject);
                int barrels = AddBarrelColliders(instance);
                RebuildRamps(instance, instance.layer);
                int curbs = RebuildFence(instance, instance.layer);
                instance.transform.position = Vector3.zero;
                PrefabUtility.ApplyPrefabInstance(instance, InteractionMode.AutomatedAction);
                Debug.Log($"[Scrubble] Ship: removed the wall behind the screen, {barrels} barrels solid, {curbs} curb boxes round the deck.");
            }
            finally
            {
                Object.DestroyImmediate(instance);
            }
        }
    }
}
