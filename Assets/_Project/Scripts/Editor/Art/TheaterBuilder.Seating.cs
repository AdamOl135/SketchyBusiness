using UnityEngine;

namespace Scrubble.EditorTools
{
    internal sealed partial class TheaterBuilder
    {
        private const float SeatPitch = 0.65f;
        private const int SeatsPerBlock = 8;
        private const float RowSpacing = 1.5f;
        private const int Rows = 8;
        private const float FirstRowZ = -22.5f;
        /// <summary>Centre x of each block of seats on the main floor (aisles between them).</summary>
        private static readonly float[] BlockCenters = { -15.4f, -7.6f, 7.6f, 15.4f };

        private static readonly Color32 Velvet = Col("c4263c");
        private static readonly Color32 VelvetDark = Col("8e1426");
        private static readonly Color32 SeatWood = Col("4a2c1a");
        private static readonly Color32 SeatGold = Col("e0b040");

        /// <summary>One velvet theater seat facing +Z, its origin at the floor under the middle of the seat.</summary>
        private static void AddSeat(MeshBuilder b, Vector3 origin, bool tipUp = false)
        {
            // Side frames with armrests.
            foreach (float side in new[] { -1f, 1f })
            {
                b.RoundedBox(origin + new Vector3(side * 0.30f, 0.27f, 0.0f), new Vector3(0.05f, 0.54f, 0.46f), 0.02f, SeatWood, 1);
                b.RoundedBox(origin + new Vector3(side * 0.30f, 0.57f, 0.03f), new Vector3(0.09f, 0.06f, 0.44f), 0.03f, SeatWood, 2);
                b.Sphere(origin + new Vector3(side * 0.30f, 0.57f, 0.27f), new Vector3(0.055f, 0.045f, 0.055f), SeatGold, 5, 8);
            }
            b.RoundedBox(origin + new Vector3(0f, 0.06f, -0.05f), new Vector3(0.56f, 0.08f, 0.3f), 0.03f, SeatWood, 1);
            // Seat cushion and back (the back leans away from the stage).
            b.RoundedBox(origin + new Vector3(0f, 0.40f, 0.03f), new Vector3(0.50f, 0.13f, 0.46f), 0.055f, Velvet, 2);
            b.RoundedBox(origin + new Vector3(0f, 0.80f, -0.21f), new Vector3(0.52f, 0.64f, 0.10f), 0.06f, Velvet, 2, Quaternion.Euler(-9f, 0f, 0f));
            b.RoundedBox(origin + new Vector3(0f, 1.10f, -0.25f), new Vector3(0.50f, 0.06f, 0.09f), 0.03f, VelvetDark, 1, Quaternion.Euler(-9f, 0f, 0f));
        }

        private void BuildSeating()
        {
            Transform seating = Group("Seating");
            for (int block = 0; block < BlockCenters.Length; block++)
            {
                var seats = new MeshBuilder();
                for (int row = 0; row < Rows; row++)
                {
                    float z = FirstRowZ + row * RowSpacing;
                    for (int i = 0; i < SeatsPerBlock; i++)
                        AddSeat(seats, new Vector3(BlockCenters[block] + (i - (SeatsPerBlock - 1) * 0.5f) * SeatPitch, 0f, z));

                    // One collider per row keeps the physics cheap (avatars fit between the rows, not through them).
                    Collider(seating, $"Row {block}.{row}", new Vector3(BlockCenters[block], 0.5f, z), new Vector3(SeatsPerBlock * SeatPitch, 1f, 0.55f));
                }
                MeshObject($"Seats {block + 1}", seating, seats, props);
            }
        }

        // ---------- Balcony ----------

        private const float BalconyHeight = 5.4f;
        private const float BalconyFrontZ = -16.4f;

        private void BuildBalcony()
        {
            Transform balcony = Group("Balcony");
            float depth = BalconyFrontZ - -RoomHalfDepth;
            float centerZ = -RoomHalfDepth + depth * 0.5f;
            Color32 cream = Col("efe0c2");
            Color32 darkWood = Col("3f2416");

            // Deck, fascia and railing.
            var deck = new MeshBuilder();
            deck.RoundedBox(new Vector3(0f, BalconyHeight - 0.25f, centerZ), new Vector3(RoomHalfWidth * 2f, 0.5f, depth), 0f, Col("ffffff"));
            MeshObject("Balcony Deck", balcony, deck, plaster);
            Collider(balcony, "Deck Collider", new Vector3(0f, BalconyHeight - 0.25f, centerZ), new Vector3(RoomHalfWidth * 2f, 0.5f, depth));

            var trim = new MeshBuilder();
            trim.RoundedBox(new Vector3(0f, BalconyHeight - 0.5f, BalconyFrontZ), new Vector3(RoomHalfWidth * 2f, 1.0f, 0.5f), 0.12f, Col("7a1f2b"), 2);
            trim.RoundedBox(new Vector3(0f, BalconyHeight - 1.08f, BalconyFrontZ + 0.02f), new Vector3(RoomHalfWidth * 2f, 0.16f, 0.64f), 0.06f, SeatGold, 2);
            trim.RoundedBox(new Vector3(0f, BalconyHeight + 0.08f, BalconyFrontZ), new Vector3(RoomHalfWidth * 2f, 0.16f, 0.6f), 0.06f, SeatGold, 2);
            // Gilded medallions along the fascia.
            for (int i = -9; i <= 9; i++)
                trim.Sphere(new Vector3(i * 2.1f, BalconyHeight - 0.5f, BalconyFrontZ + 0.3f), new Vector3(0.3f, 0.3f, 0.14f), SeatGold, 6, 10);
            // Railing: posts, a padded top rail and two bars.
            float railTop = BalconyHeight + 1.05f;
            for (float x = -RoomHalfWidth + 0.5f; x <= RoomHalfWidth - 0.4f; x += 1.3f)
                trim.Cylinder(new Vector3(x, BalconyHeight + 0.55f, BalconyFrontZ), 0.045f, 1.0f, 8, SeatGold);
            trim.RoundedBox(new Vector3(0f, railTop, BalconyFrontZ), new Vector3(RoomHalfWidth * 2f, 0.13f, 0.2f), 0.06f, Velvet, 2);
            trim.RoundedBox(new Vector3(0f, BalconyHeight + 0.55f, BalconyFrontZ), new Vector3(RoomHalfWidth * 2f, 0.05f, 0.05f), 0.02f, SeatGold, 1);
            MeshObject("Fascia And Rail", balcony, trim, gilded);
            Collider(balcony, "Rail Collider", new Vector3(0f, BalconyHeight + 0.5f, BalconyFrontZ), new Vector3(RoomHalfWidth * 2f, 1f, 0.3f));

            // Columns holding it up, standing in the aisles.
            var columns = new MeshBuilder();
            foreach (float x in new[] { -19.2f, -11.5f, -4f, 4f, 11.5f, 19.2f })
            {
                Vector3 baseCenter = new(x, 0f, BalconyFrontZ + 0.2f);
                columns.Cylinder(baseCenter + new Vector3(0f, (BalconyHeight - 0.5f) * 0.5f, 0f), 0.34f, BalconyHeight - 0.5f, 14, Col("f2e8d2"));
                columns.Cylinder(baseCenter + new Vector3(0f, 0.15f, 0f), 0.5f, 0.3f, 14, SeatGold, topRadius: 0.4f);
                columns.Cylinder(baseCenter + new Vector3(0f, BalconyHeight - 0.8f, 0f), 0.5f, 0.3f, 14, SeatGold, topRadius: 0.6f);
                columns.Torus(baseCenter + new Vector3(0f, 0.9f, 0f), 0.35f, 0.05f, SeatGold, 16, 6);
                Collider(balcony, "Column Collider", baseCenter + new Vector3(0f, BalconyHeight * 0.5f, 0f), new Vector3(0.7f, BalconyHeight, 0.7f));
            }
            MeshObject("Columns", balcony, columns, gilded);

            // Balcony seating: four rows on rising steps, facing the stage.
            var seats = new MeshBuilder();
            var steps = new MeshBuilder();
            for (int row = 0; row < 4; row++)
            {
                float z = BalconyFrontZ - 1.8f - row * 1.7f;
                float rise = 0.42f * row;
                if (row > 0)
                {
                    float zFront = z + 0.85f;
                    float zBack = -RoomHalfDepth;
                    steps.RoundedBox(new Vector3(0f, BalconyHeight + rise * 0.5f, (zFront + zBack) * 0.5f), new Vector3(RoomHalfWidth * 2f - 0.4f, rise, zFront - zBack), 0.02f, Col("5a3524"), 1);
                    Collider(balcony, $"Balcony Step {row}", new Vector3(0f, BalconyHeight + rise * 0.5f, (zFront + zBack) * 0.5f), new Vector3(RoomHalfWidth * 2f - 0.4f, rise, zFront - zBack));
                }
                foreach (float cx in BlockCenters)
                {
                    for (int i = 0; i < SeatsPerBlock; i++)
                        AddSeat(seats, new Vector3(cx + (i - (SeatsPerBlock - 1) * 0.5f) * SeatPitch, BalconyHeight + rise, z));
                }
            }
            MeshObject("Balcony Seats", balcony, seats, props);
            MeshObject("Balcony Steps", balcony, steps, props);
        }
    }
}
