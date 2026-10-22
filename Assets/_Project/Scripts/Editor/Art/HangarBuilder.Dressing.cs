using UnityEngine;

namespace Scrubble.EditorTools
{
    internal sealed partial class HangarBuilder
    {
        // ---------- Shelving: aisles on both sides and against the north wall ----------

        // The kit's shelves run 6.2 m along -X from their pivot (and are 1.8 m deep); five metres tall, so they stay clear of the gallery.
        private const float ShelfLength = 6.3f;
        private static readonly string[] ShelfKinds = { "Shelf Variation 02", "Shelf Variation 03", "Shelf Variation 04", "Shelf Variation 05", "Shelf Variation 06", "Shelves Empty", "Shelf Variation 01" };

        private void BuildShelving()
        {
            Transform shelves = Group("Shelving");
            const float aisleX = 14.2f;
            // Between the two staircases on each side.
            for (int i = 0; i < 3; i++)
            {
                float start = -8.1f + i * (ShelfLength + 0.1f);
                string kind = $"Props/Shelves/{ShelfKinds[(i * 2) % ShelfKinds.Length]}";
                string other = $"Props/Shelves/{ShelfKinds[(i * 2 + 3) % ShelfKinds.Length]}";
                // West: turned so the shelf runs +Z from its pivot. East: turned the other way, running -Z.
                Place(kind, shelves, new Vector3(-aisleX, 0f, start), 90f);
                Place(other, shelves, new Vector3(aisleX, 0f, start + ShelfLength), 270f);
            }

            // Two against the north wall, either side of the control deck.
            Place("Props/Shelves/Shelf Variation 06", shelves, new Vector3(-DeckHalfWidth - 0.4f, 0f, InnerZ - 1.2f), 0f);
            Place("Props/Shelves/Shelf Variation 02", shelves, new Vector3(DeckHalfWidth + 0.4f, 0f, InnerZ - 1.2f), 180f);
        }

        // ---------- Ducts: two clusters copied from the pack's own demo, so every junction is known to line up ----------

        private const float DuctHeight = 16.6f;

        private static readonly (string kind, float x, float z, float yaw)[] LowerDucts =
        {
            ("Vent", 11.2f, 10.0f, 180f), ("Vent", 20.2f, 26.0f, 270f), ("Vent", 10.2f, 25.0f, 270f), ("Elbow 02", 20.2f, 26.0f, 270f),
            ("Straight", 21.2f, 19.0f, 0f), ("Elbow 02", 10.2f, 25.0f, 270f), ("Straight", 11.2f, 18.0f, 0f), ("Straight", 21.2f, 13.0f, 0f),
            ("Tee", 12.2f, 11.0f, 90f), ("Straight", 11.2f, 12.0f, 0f), ("Straight", 18.2f, 11.0f, 270f), ("Elbow 01", 19.2f, 4.0f, 0f),
            ("Elbow 02", 21.2f, 12.0f, 0f), ("Straight", 19.2f, 4.0f, 0f), ("Vent", 21.2f, 12.0f, 0f), ("Tee", 19.2f, 10.0f, 180f)
        };

        private static readonly (string kind, float x, float z, float yaw)[] UpperDucts =
        {
            ("Vent", 32.0f, 11.0f, 270f), ("Vent", 30.0f, 8.0f, 0f), ("Vent", 34.0f, 11.0f, 270f), ("Vent", 35.0f, 11.0f, 270f),
            ("Vent", 33.0f, 11.0f, 270f), ("Vent", 30.0f, 8.0f, 180f), ("Vent", 30.0f, 9.0f, 0f), ("Elbow 02", 35.0f, 25.0f, 270f),
            ("Straight", 30.0f, 18.0f, 0f), ("Straight", 36.0f, 18.0f, 0f), ("Elbow 02", 30.0f, 24.0f, 180f), ("Straight", 36.0f, 12.0f, 0f),
            ("Tee", 31.0f, 11.0f, 90f), ("Straight", 30.0f, 12.0f, 0f), ("Elbow 01", 36.0f, 4.0f, 0f), ("Straight", 36.0f, 4.0f, 0f),
            ("Tee", 35.0f, 11.0f, 270f)
        };

        private void BuildDucts()
        {
            Transform ducts = Group("Ducts");
            // West over the shelves, east the other cluster mirrored by a half turn about the hall's centre... one cluster each side.
            PlaceDuctCluster(ducts, LowerDucts, new Vector2(15.7f, 15f), new Vector2(-14.5f, 2f), 0f);
            PlaceDuctCluster(ducts, UpperDucts, new Vector2(33f, 14.5f), new Vector2(14.5f, 0f), 0f);
            NoShadows(ducts.gameObject);
        }

        private void PlaceDuctCluster(Transform parent, (string kind, float x, float z, float yaw)[] cluster, Vector2 sourceCentre, Vector2 target, float extraYaw)
        {
            foreach ((string kind, float x, float z, float yaw) in cluster)
            {
                Vector3 offset = Quaternion.Euler(0f, extraYaw, 0f) * new Vector3(x - sourceCentre.x, 0f, z - sourceCentre.y);
                Place($"Props/Ducts/Duct {kind}", parent, new Vector3(target.x + offset.x, DuctHeight, target.y + offset.z), yaw + extraYaw);
            }
        }

        // ---------- Sprinkler lines under the ceiling ----------

        private static readonly string[] SprinklerKinds =
        {
            "Sprinkler 01", "Sprinkler 05", "Sprinkler 01", "Sprinkler 02", "Sprinkler 03", "Sprinkler 05", "Sprinkler 01", "Sprinkler 04"
        };

        private void BuildSprinklers()
        {
            Transform lines = Group("Sprinklers");
            const float height = WallHeight + 0.3f;
            // Two runs along the hall...
            foreach (float x in new[] { -3.5f, 3.5f })
            {
                for (int i = 0; i < 8; i++)
                    Place($"Structures/Structure Props/{SprinklerKinds[(i + (x > 0f ? 3 : 0)) % SprinklerKinds.Length]}", lines, new Vector3(x, height, -24f + i * Tile), 0f);
            }
            // ...and two across it, in the bays between the lamps.
            foreach (float z in new[] { -16.5f, 16.5f })
            {
                for (int i = 0; i < 3; i++)
                    Place($"Structures/Structure Props/{SprinklerKinds[(i * 2 + 1) % SprinklerKinds.Length]}", lines, new Vector3(-9f + i * Tile, height, z), 90f);
            }
            NoShadows(lines.gameObject);
        }

        // ---------- Pipes on the walls ----------

        // (prefab, pivot height, shift along the wall from the bay's middle): chosen so each run fits above the gallery (y 5.7 to 15).
        private static readonly (string kit, float y, float shift)[] UpperPipes =
        {
            ("Pipes 01", 6.6f, 0f), ("Pipes 05", 8.2f, 0f), ("Pipes 04", 14.5f, -1.2f), ("Pipes 02", 6.4f, 1.5f), ("Pipes 06", 14.5f, -1.2f), ("Pipes 03", 13.5f, -2f)
        };

        private void BuildPipes()
        {
            Transform pipes = Group("Pipes");
            int pick = 0;
            foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North })
            {
                string[] upper = UpperCourse(side);
                float start = WallStart(side);
                for (int i = 0; i < upper.Length; i++)
                {
                    float centre = start + (i + 0.5f) * Tile;
                    if (side == Side.North && Mathf.Abs(centre) < ScreenWidth * 0.5f + 1.6f)
                        continue; // Behind the screen.
                    if (upper[i] == "Wall Fan")
                        continue;

                    (string kit, float y, float shift) = UpperPipes[pick++ % UpperPipes.Length];
                    PlaceOnWall($"Structures/Structure Props/{kit}", pipes, side, centre + shift, y);

                    // Under the gallery: a short bundle low on the wall, between the doors.
                    if (GroundCourse(side)[i] == "Wall Plain" && (side != Side.North || Mathf.Abs(centre) > DeckHalfWidth))
                        PlaceOnWall("Structures/Structure Props/Pipes 03", pipes, side, centre - 1.5f, 3.2f);
                }
            }

            // Full-height risers in the north corners, where no gallery is in the way.
            foreach (float x in new[] { -InnerX + 1.2f, InnerX - 1.2f })
            {
                PlaceOnWall("Structures/Structure Props/Pipes 01", pipes, Side.North, x, 1.0f);
                PlaceOnWall("Structures/Structure Props/Pipes 01", pipes, Side.North, x + Mathf.Sign(-x) * 0.5f, 9.5f);
            }
            NoShadows(pipes.gameObject);
        }

        // ---------- Props, signs, wall lights ----------

        private void BuildDressing()
        {
            // Small wall fittings are too fine to be worth a shadow each.
            Transform fittings = Group("Wall Fittings");
            BuildWallFittings(fittings);
            NoShadows(fittings.gameObject);

            BuildFloorProps(Group("Props"));
        }

        private void BuildWallFittings(Transform props)
        {
            foreach (Side side in new[] { Side.West, Side.East, Side.South, Side.North })
            {
                string[] ground = GroundCourse(side);
                string[] upper = UpperCourse(side);
                float start = WallStart(side);
                for (int i = 0; i < ground.Length; i++)
                {
                    float centre = start + (i + 0.5f) * Tile;
                    bool behindScreen = side == Side.North && Mathf.Abs(centre) < ScreenWidth * 0.5f + 1.6f;
                    if (ground[i] == "Wall DoorClosed")
                        PlaceOnWall("Structures/Structure Props/Exit Sign", props, side, centre, 3.4f);
                    if (ground[i] == "Wall BayDoor")
                        PlaceOnWall("Structures/Structure Props/Fusebox 01", props, side, centre + 2.4f, 1.7f, 1.0f);
                    if (ground[i] == "Wall Plain" && !behindScreen && (side != Side.North || Mathf.Abs(centre) > DeckHalfWidth))
                        PlaceOnWall("Props/Misc Props/Wall Light", props, side, centre, 3.0f);
                    if (upper[i] != "Wall Fan" && !behindScreen && side != Side.North)
                        PlaceOnWall("Props/Misc Props/Wall Light", props, side, centre, 7.6f);
                    if (i % 3 == 1 && side != Side.North)
                        PlaceOnWall("Props/Misc Props/Security Cam", props, side, start + i * Tile, 8.3f);
                }
            }

            // Fire extinguishers on a few of the ground-floor supports.
            foreach ((Side side, float along) in new[] { (Side.West, -5f), (Side.East, 7f), (Side.South, 3f), (Side.North, -15f), (Side.North, 15f) })
                PlaceOnWall("Props/Misc Props/Fire Extinguisher", props, side, along, 1.25f, 0.4f);
        }

        private void BuildFloorProps(Transform props)
        {
            // Loading area at the south end: pallets with their loads, barrels and crates.
            (string kit, float x, float z, float yaw)[] pallets =
            {
                ("Pallet Variation 02", -17.6f, -23.0f, 0f), ("Pallet Variation 03", -15.0f, -23.3f, 10f), ("Pallet Variation 05", -17.8f, -20.2f, 90f),
                ("Pallet Variation 07", -11.5f, -24.5f, 0f), ("Pallet Variation 01", 11.8f, -24.4f, 180f), ("Pallet Variation 04", 15.4f, -23.0f, 90f),
                ("Pallet Variation 06", 17.6f, -20.3f, 0f), ("Pallet Variation 08", -5.2f, -24.8f, 0f), ("Pallet Variation 09", 5.4f, -24.5f, 20f),
                ("Pallet Variation 08", -19.2f, 21.5f, 90f), ("Pallet Variation 04", 19.0f, 22.4f, 270f), ("Pallet Variation 03", -17.0f, 20.0f, 0f)
            };
            foreach ((string kit, float x, float z, float yaw) in pallets)
                PlaceCentered($"Props/Crates Barrels Pallets/Pallet Variations/{kit}", props, x, z, yaw, new Vector2(1.57f, 1.52f));

            // Crate stacks.
            PlaceCrateStack(props, "Crate Short", -8.4f, -18.0f, 3, 14f);
            PlaceCrateStack(props, "Crate Long", 8.6f, -17.0f, 2, 80f);
            PlaceCrateStack(props, "Crate Short", 9.4f, -17.4f, 1, 0f);
            PlaceCrateStack(props, "Crate Long", -9.6f, 9.5f, 2, 100f);
            PlaceCrateStack(props, "Crate Short", 2.0f, -24.0f, 4, 5f);
            PlaceCrateStack(props, "Crate Short", -2.0f, -24.2f, 2, 20f);

            // Barrel clusters under the gallery and next to the deck.
            foreach (Vector2 spot in new[]
            {
                new Vector2(-19.4f, -11.6f), new Vector2(-18.6f, -12.2f), new Vector2(-19.5f, -10.6f), new Vector2(19.5f, 3.6f), new Vector2(18.7f, 4.3f),
                new Vector2(19.4f, 2.6f), new Vector2(-19.4f, 8.0f), new Vector2(11.3f, 26.2f), new Vector2(11.7f, 25.8f), new Vector2(-11.3f, 26.1f)
            })
                Place("Props/Crates Barrels Pallets/Barrel", props, new Vector3(spot.x, spot.y > 24f ? DeckHeight : 0f, spot.y), random.Next(360));

            Place("Props/Misc Props/Cart", props, new Vector3(-9.5f, 0f, -8.5f), 30f);
            Place("Props/Misc Props/Cart", props, new Vector3(10.5f, 0f, 8.0f), 200f);
            Place("Props/Misc Props/Cart", props, new Vector3(-20f, 0f, 14.2f), 90f);
            foreach (Vector2 spot in new[] { new Vector2(-20.3f, -9.9f), new Vector2(20.3f, 5.6f), new Vector2(-20.3f, 22f), new Vector2(20.3f, -14f), new Vector2(0f, -26.4f) })
                Place("Props/Misc Props/Garbage Bin", props, new Vector3(spot.x, 0f, spot.y), random.Next(360));

            // More loads out on the floor, as cover and as places for pickups to hide.
            PlaceCentered("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 06", props, -9.5f, -14.5f, 25f, new Vector2(1.57f, 1.52f));
            PlaceCentered("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 02", props, 10.0f, -12.5f, 200f, new Vector2(1.57f, 1.52f));
            PlaceCentered("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 09", props, 9.0f, 14.5f, 95f, new Vector2(1.57f, 1.52f));
            PlaceCentered("Props/Crates Barrels Pallets/Pallet Variations/Pallet Variation 05", props, -8.5f, 6.5f, 340f, new Vector2(1.57f, 1.52f));
            PlaceCrateStack(props, "Crate Short", 8.0f, 12.6f, 2, 30f);
            PlaceCrateStack(props, "Crate Long", -7.0f, 8.4f, 2, 70f);

            // Crates on the gallery, against the wall so the 2 m walkway stays open.
            PlaceCrateStack(props, "Crate Long", -20.45f, -3f, 1, 0f, GalleryHeight);
            PlaceCrateStack(props, "Crate Short", 20.5f, 10f, 2, 0f, GalleryHeight);
            PlaceCrateStack(props, "Crate Short", -8f, -26.45f, 1, 0f, GalleryHeight);
        }

        /// <summary>A stack of kit crates (0.6 m high each), jittered a little so it looks piled rather than placed.</summary>
        private void PlaceCrateStack(Transform parent, string kind, float x, float z, int height, float yaw, float baseY = 0f)
        {
            Vector2 footprint = kind == "Crate Long" ? new Vector2(0.64f, 1.27f) : new Vector2(0.67f, 0.67f);
            for (int i = 0; i < height; i++)
            {
                float jitter = (float)(random.NextDouble() - 0.5) * 8f;
                PlaceCentered($"Props/Crates Barrels Pallets/{kind}", parent, x + (float)(random.NextDouble() - 0.5) * 0.06f, z, yaw + jitter, footprint, baseY + i * 0.6f);
            }
        }
    }
}
