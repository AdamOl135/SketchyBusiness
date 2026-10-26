using UnityEngine;
using UnityEngine.Rendering;

namespace Scrubble.EditorTools
{
    /// <summary>The village's houses, cover props, flowers and the scenery beyond the fence.</summary>
    internal sealed partial class VillageBuilder
    {
        private enum Solidity { None, Box, Trunk }

        /// <summary>Hills, mountains and clouds on rings round the field. The hills are big enough to show above the 4 m fence.</summary>
        internal static readonly (string prefab, float x, float y, float z, float yaw, float scale)[] DistantScenery =
        {
            ("rpgpp_lt_hill_small_01", -140f, 0f, 130f, 20f, 1.4f), ("rpgpp_lt_hill_small_02", 150f, 0f, 150f, 120f, 1.4f),
            ("rpgpp_lt_hill_small_01", 175f, 0f, -60f, 200f, 1.26f), ("rpgpp_lt_hill_small_02", -170f, 0f, -50f, 60f, 1.4f),
            ("rpgpp_lt_hill_small_01", 10f, 0f, -190f, 310f, 1.54f), ("rpgpp_lt_hill_small_02", -20f, 0f, 235f, 0f, 1.8f),
            ("rpgpp_lt_mountain_01", 40f, -2f, 380f, 0f, 1.5f), ("rpgpp_lt_mountain_01", -340f, 0f, -110f, 90f, 1.15f),
            ("rpgpp_lt_mountain_01", 330f, 0f, -160f, 200f, 1.27f), ("rpgpp_lt_mountain_01", -300f, 0f, 260f, 40f, 1.04f),
            ("rpgpp_lt_cloud_01", -90f, 95f, 160f, 30f, 1.5f), ("rpgpp_lt_cloud_02", 110f, 110f, 200f, 100f, 1.5f),
            ("rpgpp_lt_cloud_01", 210f, 90f, -100f, 220f, 1.4f), ("rpgpp_lt_cloud_02", -190f, 100f, -150f, 10f, 1.5f),
            ("rpgpp_lt_cloud_01", 0f, 120f, -260f, 90f, 1.6f), ("rpgpp_lt_cloud_02", -20f, 85f, 90f, 150f, 1.2f)
        };

        // ---------- The two houses beside the screen ----------

        private void BuildHouses()
        {
            Transform houses = Group("Houses");
            // Their gable ends face the field. The pack's pivots are off-centre, so these spots keep both clear of the frame's posts.
            GameObject left = Place("rpgpp_lt_building_01", houses, new Vector3(-14.6f, 0f, 19.3f));
            AddBox(left, 0.97f);
            footprints.Add(new Vector3(-14.6f, 19.3f, 8f));
            GameObject right = Place("rpgpp_lt_building_05", houses, new Vector3(14.8f, 0f, 20.2f));
            AddBox(right, 0.97f);
            footprints.Add(new Vector3(14.8f, 20.2f, 8f));
        }

        // ---------- Cover: solid props placed by hand ----------

        private GameObject Prop(Transform parent, string prefab, float x, float z, float yaw, Solidity solidity, float scale = 1f, float radius = 0.5f, float y = 0f)
        {
            GameObject go = Place(prefab, parent, new Vector3(x, y, z), yaw, scale);
            switch (solidity)
            {
                case Solidity.Box:
                    AddBox(go, 0.9f);
                    break;
                case Solidity.Trunk:
                    AddTrunk(go, radius);
                    break;
            }
            if (solidity != Solidity.None)
                footprints.Add(new Vector3(x, z, Mathf.Max(radius, LocalBounds(go).extents.magnitude * scale * 0.45f)));
            return go;
        }

        private void BuildScatter()
        {
            Transform props = Group("Props");

            // Trees along the east and west fence and a few in the field.
            Transform trees = Group("Trees", props);
            (string prefab, float x, float z, float yaw, float scale)[] treeSpots =
            {
                ("rpgpp_lt_tree_01", 17.2f, -21f, 20f, 1.15f), ("rpgpp_lt_tree_pine_01", 18.2f, -10f, 0f, 1.2f),
                ("rpgpp_lt_tree_02", 17.3f, -1.5f, 200f, 1.1f), ("rpgpp_lt_tree_pine_01", 18f, 11f, 40f, 1.1f),
                ("rpgpp_lt_tree_02", -17.4f, -22f, 70f, 1.1f), ("rpgpp_lt_tree_01", -18f, -11f, 130f, 1.2f),
                ("rpgpp_lt_tree_pine_01", -17.2f, -2f, 0f, 1.15f), ("rpgpp_lt_tree_02", -18f, 9f, 300f, 1.1f),
                ("rpgpp_lt_tree_01", -7f, -23f, 10f, 1.1f), ("rpgpp_lt_tree_pine_01", 8f, -23.5f, 90f, 1.15f),
                ("rpgpp_lt_tree_02", -10f, 3.5f, 160f, 1.0f), ("rpgpp_lt_tree_01", 8.5f, 1f, 250f, 1.0f),
                ("rpgpp_lt_tree_pine_01", 3.5f, -19.5f, 0f, 1.0f)
            };
            foreach ((string prefab, float x, float z, float yaw, float scale) in treeSpots)
                Prop(trees, prefab, x, z, yaw, Solidity.Trunk, scale, 0.5f);

            // Rocks and stones.
            Transform rocks = Group("Rocks", props);
            Prop(rocks, "rpgpp_lt_rock_01", -14.5f, -14f, 30f, Solidity.Box, 1.4f);
            Prop(rocks, "rpgpp_lt_rock_03", 14f, -17f, 200f, Solidity.Box, 1.3f);
            Prop(rocks, "rpgpp_lt_rock_02", 7f, -3.2f, 100f, Solidity.Box, 1.0f);
            Prop(rocks, "rpgpp_lt_stones_01", -6.5f, 0.5f, 40f, Solidity.Box, 1.2f);
            Prop(rocks, "rpgpp_lt_rock_02", -13f, 15f, 260f, Solidity.Box, 1.1f);
            Prop(rocks, "rpgpp_lt_rock_small_01", 3f, -3f, 0f, Solidity.None, 1.5f);
            Prop(rocks, "rpgpp_lt_rock_small_02", -3.5f, 5f, 90f, Solidity.None, 1.5f);
            Prop(rocks, "rpgpp_lt_rocks_tiny_01", 5f, 6f, 20f, Solidity.None, 1.2f);

            // The well and the wagon.
            Transform village = Group("Village Props", props);
            Prop(village, "rpgpp_lt_well_01", -11f, 6f, 30f, Solidity.Box, 1f);
            GameObject wagon = Prop(village, "rpgpp_lt_wagon_01", 12.5f, 2.5f, -60f, Solidity.Box, 1f);
            wagon.name = "Wagon";

            // Two market stalls near the fence: the awning's thin poles are not solid, but the table under it is.
            Transform stalls = Group("Market Stalls", props);
            BuildStall(stalls, "rpgpp_lt_awning_standing_01a", -15f, 4f, 90f);
            BuildStall(stalls, "rpgpp_lt_awning_standing_01b", 15.3f, 7.5f, -90f);

            // Crates, barrels and sacks as low cover.
            Transform stock = Group("Stock", props);
            Prop(stock, "rpgpp_lt_barrel_01", 6.2f, -2.3f, 0f, Solidity.Box, 1.15f, 0.5f);
            Prop(stock, "rpgpp_lt_barrel_02", 7.4f, -1.7f, 0f, Solidity.Box, 1.15f, 0.5f);
            Prop(stock, "rpgpp_lt_crate_01", 6.4f, -3.6f, 40f, Solidity.Box, 1.4f);
            Prop(stock, "rpgpp_lt_crate_02", 7.8f, -3.4f, 10f, Solidity.Box, 1.4f);
            Prop(stock, "rpgpp_lt_sack_02_set", -5.2f, -1.6f, 20f, Solidity.Box, 1.2f);
            Prop(stock, "rpgpp_lt_crate_03", -6.6f, -2.3f, 75f, Solidity.Box, 1.4f);
            Prop(stock, "rpgpp_lt_box_wood_01", -7.4f, -0.7f, 10f, Solidity.Box, 1.3f);
            Prop(stock, "rpgpp_lt_barrel_01", -16.8f, 14.5f, 0f, Solidity.Box, 1.15f, 0.5f);
            Prop(stock, "rpgpp_lt_crate_02", 16.6f, 12.2f, 20f, Solidity.Box, 1.4f);
            Prop(stock, "rpgpp_lt_sack_01", 17f, 14f, 100f, Solidity.Box, 1.2f);

            // Benches in two rows facing the screen, and a couple of log piles.
            Transform seats = Group("Benches", props);
            foreach (float side in new[] { -1f, 1f })
            {
                Prop(seats, "rpgpp_lt_bench_wood_03", side * 5.2f, 1.2f, 0f, Solidity.Box, 1.4f);
                Prop(seats, "rpgpp_lt_bench_wood_03", side * 8.6f, -1.1f, side * 8f, Solidity.Box, 1.4f);
            }
            Prop(seats, "rpgpp_lt_log_wood_01", -16.3f, -6.5f, 80f, Solidity.Box, 1f);
            Prop(seats, "rpgpp_lt_log_wood_02a", 15.8f, -7f, 15f, Solidity.Box, 1f);
            Prop(seats, "rpgpp_lt_log_wood_02b", -2.5f, -22f, 160f, Solidity.Box, 1f);

            // Sheds against the south corners.
            Transform sheds = Group("Sheds", props);
            Prop(sheds, "rpgpp_lt_shed_wood_01", -16.5f, -18.5f, 90f, Solidity.Box, 1f);
            Prop(sheds, "rpgpp_lt_shed_wood_02", 16f, -19.5f, -90f, Solidity.Box, 1f);
            Prop(sheds, "rpgpp_lt_ladder_01", -14.2f, -18f, 90f, Solidity.None, 1f, y: 0f);
            Prop(sheds, "rpgpp_lt_bird_house_01", 10.5f, 9f, 0f, Solidity.Trunk, 1f, 0.2f);
        }

        private void BuildStall(Transform parent, string awningPrefab, float x, float z, float yaw)
        {
            Place(awningPrefab, parent, new Vector3(x, 0f, z), yaw);
            GameObject table = Prop(parent, "rpgpp_lt_table_01", x, z, yaw, Solidity.Box, 1f, 1.4f);
            table.name = "Stall Table";
            Prop(parent, "rpgpp_lt_basket_01", x - 0.4f, z, 0f, Solidity.None, 1f, y: 0.95f);
            Prop(parent, "rpgpp_lt_vase_01", x + 0.6f, z + 0.2f, 0f, Solidity.None, 1f, y: 0.95f);

            // Items may appear on the table top (a surface a little above it; the spawner drops them onto what is below).
            var surface = new GameObject("Pickup Surface (Table)").AddComponent<Scrubble.World.PickupSpawnSurface>();
            surface.transform.SetParent(parent, false);
            surface.transform.localPosition = new Vector3(x, 1.3f, z);
            surface.transform.localRotation = Quaternion.Euler(0f, yaw, 0f);
            ScrubbleSceneBuilder.SetVector2(surface, "size", new Vector2(2.2f, 1.1f));
            pickupSurfaces.Add(surface);
        }

        // ---------- Flowers, grass and bushes (not solid) ----------

        private void BuildFlora()
        {
            Transform flora = Group("Flora");
            var random = new System.Random(20261026);

            Scatter(flora, random, "rpgpp_lt_grass_small_01a", 60, 1.2f);
            Scatter(flora, random, "rpgpp_lt_grass_small_01b", 60, 1.2f);
            Scatter(flora, random, "rpgpp_lt_flower_01", 22, 1.0f);
            Scatter(flora, random, "rpgpp_lt_flower_02", 22, 1.0f);
            Scatter(flora, random, "rpgpp_lt_flower_03", 26, 1.0f);
            Scatter(flora, random, "rpgpp_lt_plant_01", 14, 1.0f);
            Scatter(flora, random, "rpgpp_lt_plant_02", 14, 1.0f);

            // Bushes hugging the fence, inside and outside.
            Transform bushes = Group("Bushes", flora);
            for (int i = 0; i < 34; i++)
            {
                bool northSouth = random.NextDouble() < 0.4;
                float along = (float)random.NextDouble() * 2f - 1f;
                float side = random.NextDouble() < 0.5 ? -1f : 1f;
                bool inside = random.NextDouble() < 0.55;
                float offset = inside ? 1.2f : -1.8f - (float)random.NextDouble() * 3f;
                float x = northSouth ? along * (HalfX - 2f) : side * (HalfX - offset);
                float z = northSouth ? side * (HalfZ - offset) : along * (HalfZ - 3f);
                if (side > 0f && northSouth && Mathf.Abs(x) < 17f)
                    continue; // The screen frame and the houses fill the north end.
                if (IsBlocked(x, z, 1.4f))
                    continue;
                Place(random.NextDouble() < 0.5 ? "rpgpp_lt_bush_01" : "rpgpp_lt_bush_02", bushes, new Vector3(x, 0f, z), (float)random.NextDouble() * 360f,
                    0.85f + (float)random.NextDouble() * 0.4f);
            }
        }

        private void Scatter(Transform parent, System.Random random, string prefab, int count, float baseScale)
        {
            Transform group = Group(prefab.Replace("rpgpp_lt_", ""), parent);
            int placed = 0;
            for (int attempt = 0; attempt < count * 10 && placed < count; attempt++)
            {
                float x = ((float)random.NextDouble() * 2f - 1f) * (HalfX - 1.5f);
                float z = ((float)random.NextDouble() * 2f - 1f) * (HalfZ - 1.5f);
                if (IsBlocked(x, z, 0.8f) || Mathf.Abs(x) < 3f && z < 10f)
                    continue; // Keep off props and the dirt road.
                Place(prefab, group, new Vector3(x, 0f, z), (float)random.NextDouble() * 360f, baseScale * (0.8f + (float)random.NextDouble() * 0.5f));
                placed++;
            }
        }

        private bool IsBlocked(float x, float z, float margin)
        {
            foreach (Vector3 footprint in footprints)
            {
                float dx = x - footprint.x;
                float dz = z - footprint.y;
                float radius = footprint.z + margin;
                if (dx * dx + dz * dz < radius * radius)
                    return true;
            }
            return false;
        }

        // ---------- Beyond the fence ----------

        private void BuildBackdrop()
        {
            Transform backdrop = Group("Backdrop");

            // Trees and rocks just outside the fence (no collision: the fence's walls keep everyone in).
            Transform outside = Group("Outside Trees", backdrop);
            var random = new System.Random(77);
            string[] treePrefabs = { "rpgpp_lt_tree_01", "rpgpp_lt_tree_02", "rpgpp_lt_tree_pine_01" };
            for (int i = 0; i < 32; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                // A rounded rectangle outside the fence: push a point on the fence line outwards.
                Vector2 direction = new(Mathf.Cos(angle), Mathf.Sin(angle));
                float scaleToFence = Mathf.Min(HalfX / Mathf.Max(Mathf.Abs(direction.x), 0.001f), HalfZ / Mathf.Max(Mathf.Abs(direction.y), 0.001f));
                float distance = scaleToFence + 7f + (float)random.NextDouble() * 16f;
                Vector2 spot = direction * distance;
                // The house roofs and the frame fill the north edge; leave it alone.
                if (spot.y > HalfZ - 4f && Mathf.Abs(spot.x) < HalfX + 2f)
                    continue;
                Place(treePrefabs[random.Next(treePrefabs.Length)], outside, new Vector3(spot.x, 0f, spot.y), (float)random.NextDouble() * 360f,
                    1.3f + (float)random.NextDouble() * 0.9f);
            }

            // Distant hills, mountains and clouds, on rings round the field. They are far too distant to cast shadows.
            Transform scenery = Group("Distant Scenery", backdrop);
            foreach ((string prefab, float x, float y, float z, float yaw, float scale) in DistantScenery)
            {
                GameObject piece = Place(prefab, scenery, new Vector3(x, y, z), yaw, scale);
                foreach (Renderer renderer in piece.GetComponentsInChildren<Renderer>())
                {
                    renderer.shadowCastingMode = ShadowCastingMode.Off;
                    renderer.receiveShadows = false;
                }
            }
        }
    }
}
