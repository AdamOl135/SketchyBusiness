using System;
using UnityEngine;

namespace Scrubble.EditorTools
{
    internal sealed partial class TheaterBuilder
    {
        private const float ProsceniumZ = 18.5f;
        private const float OpeningHalfWidth = 10.5f;
        private const float OpeningHeight = 12.6f;

        /// <summary>The proscenium: a stage-house wall with a gilded arch opening, framed by fluted columns and a crest.</summary>
        private void BuildProscenium()
        {
            Transform arch = Group("Proscenium");
            Color32 cream = Col("efe0c2");
            Color32 gold = Col("e0b040");
            Color32 darkWood = Col("3f2416");
            float wallDepth = 1.4f;
            float frontZ = ProsceniumZ - wallDepth * 0.5f;

            var wall = new MeshBuilder();
            float wallWidth = RoomHalfWidth - OpeningHalfWidth;
            foreach (float side in new[] { -1f, 1f })
                wall.RoundedBox(new Vector3(side * (OpeningHalfWidth + wallWidth * 0.5f), WallHeight * 0.5f, ProsceniumZ), new Vector3(wallWidth, WallHeight, wallDepth), 0f, Col("ffffff"));
            wall.RoundedBox(new Vector3(0f, (OpeningHeight + WallHeight) * 0.5f, ProsceniumZ), new Vector3(OpeningHalfWidth * 2f, WallHeight - OpeningHeight, wallDepth), 0f, Col("ffffff"));
            MeshObject("Stage House Wall", arch, wall, wallpaper);
            foreach (float side in new[] { -1f, 1f })
                Collider(arch, "Wall Collider", new Vector3(side * (OpeningHalfWidth + wallWidth * 0.5f), WallHeight * 0.5f, ProsceniumZ), new Vector3(wallWidth, WallHeight, wallDepth));

            var trim = new MeshBuilder();
            foreach (float side in new[] { -1f, 1f })
            {
                float x = side * (OpeningHalfWidth + 0.7f);
                // Fluted column (a stack of thin cylinders for the flutes), base and gilded capital.
                trim.RoundedBox(new Vector3(x, StageHeight + 6.3f, frontZ), new Vector3(1.5f, OpeningHeight - StageHeight, 1.1f), 0.2f, cream, 3);
                for (int i = -2; i <= 2; i++)
                    trim.Cylinder(new Vector3(x + i * 0.26f, StageHeight + 6.3f, frontZ - 0.52f), 0.07f, OpeningHeight - StageHeight - 0.4f, 6, Col("d9c9a8"));
                trim.RoundedBox(new Vector3(x, StageHeight + 0.35f, frontZ), new Vector3(1.9f, 0.7f, 1.5f), 0.14f, gold, 2);
                trim.RoundedBox(new Vector3(x, OpeningHeight - 0.35f, frontZ), new Vector3(2.0f, 0.9f, 1.6f), 0.18f, gold, 2);
            }
            // Header beam over the opening, with layered gilded moulding.
            float headerY = OpeningHeight + 1.0f;
            trim.RoundedBox(new Vector3(0f, headerY, frontZ), new Vector3(OpeningHalfWidth * 2f + 3.4f, 2.0f, 1.4f), 0.2f, cream, 3);
            trim.RoundedBox(new Vector3(0f, OpeningHeight + 0.1f, frontZ - 0.15f), new Vector3(OpeningHalfWidth * 2f + 1.6f, 0.28f, 1.5f), 0.08f, gold, 2);
            trim.RoundedBox(new Vector3(0f, headerY + 0.95f, frontZ - 0.1f), new Vector3(OpeningHalfWidth * 2f + 3.8f, 0.3f, 1.6f), 0.1f, gold, 2);
            trim.RoundedBox(new Vector3(0f, headerY, frontZ - 0.72f), new Vector3(OpeningHalfWidth * 2f + 1.0f, 1.2f, 0.12f), 0.05f, darkWood, 2);

            // Crest above the arch: a gilded ring with gems and a laurel of spheres.
            Vector3 crest = new(0f, headerY + 2.2f, frontZ - 0.7f);
            Quaternion facing = Quaternion.Euler(90f, 0f, 0f);
            trim.Torus(crest, 1.5f, 0.2f, gold, 36, 10, facing);
            trim.Torus(crest, 1.0f, 0.12f, Col("7a1f2b"), 32, 8, facing);
            trim.Sphere(crest, new Vector3(0.55f, 0.55f, 0.3f), gold, 8, 14);
            for (int i = 0; i < 12; i++)
            {
                float angle = i / 12f * Mathf.PI * 2f;
                trim.Sphere(crest + new Vector3(Mathf.Cos(angle) * 1.5f, Mathf.Sin(angle) * 1.5f, 0f), Vector3.one * 0.17f, i % 2 == 0 ? Col("d6263c") : Col("2fb5c9"), 6, 10);
            }
            foreach (float side in new[] { -1f, 1f })
            {
                for (int i = 0; i < 5; i++)
                    trim.Sphere(crest + new Vector3(side * (2.4f + i * 0.9f), -0.1f - 0.12f * i, 0f), Vector3.one * (0.34f - i * 0.04f), gold, 6, 10);
            }
            MeshObject("Proscenium Trim", arch, trim, gilded);
            Collider(arch, "Column Collider L", new Vector3(-OpeningHalfWidth - 0.7f, 6f, frontZ), new Vector3(1.5f, 12f, 1.1f));
            Collider(arch, "Column Collider R", new Vector3(OpeningHalfWidth + 0.7f, 6f, frontZ), new Vector3(1.5f, 12f, 1.1f));
        }

        /// <summary>Velvet curtains: tied-back main curtains, a scalloped valance, black wings and a backdrop behind the screen.</summary>
        private void BuildCurtains()
        {
            Transform curtains = Group("Curtains");
            Color32 red = Col("d12a40");
            Color32 darkRed = Col("6e0f20");
            Color32 black = Col("2b1f33");
            Color32 blackDark = Col("120c18");
            Color32 gold = Col("e0b040");

            var velvet = new MeshBuilder();
            float curtainZ = ProsceniumZ + 0.85f;
            float top = OpeningHeight - 0.2f;
            float height = top - StageHeight;

            // Tied-back main curtains: gathered at about two thirds of the way down, flaring out below.
            foreach (float side in new[] { -1f, 1f })
            {
                float topWidth = 5.4f;
                AddCurtain(velvet, new Vector3(side * (OpeningHalfWidth - topWidth * 0.5f), top, curtainZ), topWidth, height, 7, 0.28f, red, darkRed,
                    widthAt: v => v < 0.35f ? 1f : v < 0.62f ? Mathf.Lerp(1f, 0.34f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.35f, 0.62f, v)))
                        : Mathf.Lerp(0.34f, 0.9f, Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.62f, 1f, v))),
                    shiftAt: v => side * topWidth * 0.55f * Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(0.3f, 0.62f, v)) * (1f - 0.4f * Mathf.InverseLerp(0.62f, 1f, v)) * 0.9f);
                // Gold tie-back cord and tassel.
                float cordX = side * (OpeningHalfWidth - 0.6f);
                velvet.Torus(new Vector3(cordX, top - height * 0.62f, curtainZ - 0.1f), 0.5f, 0.07f, gold, 20, 6, Quaternion.Euler(0f, 0f, 90f));
                velvet.Sphere(new Vector3(cordX - side * 0.15f, top - height * 0.62f - 0.5f, curtainZ - 0.15f), new Vector3(0.12f, 0.22f, 0.12f), gold, 6, 8);
            }

            // Scalloped valance across the top of the opening.
            const int swags = 5;
            float valanceTop = OpeningHeight - 0.05f;
            velvet.Grid(swags * 14, 8, (u, v) =>
            {
                float local = Mathf.Repeat(u * swags, 1f);
                float drop = 0.45f + 1.15f * Mathf.Sin(local * Mathf.PI);
                float x = Mathf.Lerp(-OpeningHalfWidth, OpeningHalfWidth, u);
                return new Vector3(x, valanceTop - v * drop, curtainZ - 0.25f - 0.28f * Mathf.Sin(v * Mathf.PI) * Mathf.Sin(local * Mathf.PI));
            }, (u, v) =>
            {
                float local = Mathf.Repeat(u * swags, 1f);
                float fold = 0.5f + 0.5f * Mathf.Sin(local * Mathf.PI * 5f + v * 2f);
                return Color32.Lerp(darkRed, red, fold * (0.5f + 0.5f * v));
            });
            for (int i = 0; i <= swags; i++)
                velvet.Sphere(new Vector3(Mathf.Lerp(-OpeningHalfWidth, OpeningHalfWidth, i / (float)swags), valanceTop - 0.2f, curtainZ - 0.5f), Vector3.one * 0.3f, gold, 6, 10);

            // Wings: dark curtains hanging just inside the columns, stepping back.
            for (int i = 0; i < 3; i++)
            {
                foreach (float side in new[] { -1f, 1f })
                {
                    float z = curtainZ + 1.1f + i * 2.4f;
                    AddCurtain(velvet, new Vector3(side * (OpeningHalfWidth - 0.2f + 0.6f), OpeningHeight, z), 2.4f, OpeningHeight - StageHeight, 4, 0.18f, black, blackDark);
                }
            }

            // Backdrop behind the screen.
            AddCurtain(velvet, new Vector3(0f, OpeningHeight + 0.5f, RoomHalfDepth - 0.3f), 2f * StageHalfWidth - 0.4f, OpeningHeight - StageHeight + 0.5f, 22, 0.14f, Col("4a2b67"), Col("1d1030"));

            MeshObject("Velvet", curtains, velvet, cloth);
        }

        /// <summary>A hanging cloth panel with sine folds; <paramref name="widthAt"/> / <paramref name="shiftAt"/> shape it from top (0) to hem (1).</summary>
        private static void AddCurtain(MeshBuilder builder, Vector3 topCenter, float topWidth, float height, int folds, float amplitude, Color32 light, Color32 dark,
            Func<float, float> widthAt = null, Func<float, float> shiftAt = null)
        {
            builder.Grid(folds * 8, 16,
                (u, v) =>
                {
                    float width = topWidth * (widthAt != null ? widthAt(v) : 1f);
                    float shift = shiftAt != null ? shiftAt(v) : 0f;
                    float fold = Mathf.Sin(u * folds * Mathf.PI * 2f);
                    float x = topCenter.x + (u - 0.5f) * width + shift;
                    float y = topCenter.y - v * height;
                    float z = topCenter.z + amplitude * fold * (0.35f + 0.65f * v);
                    return new Vector3(x, y, z);
                },
                (u, v) =>
                {
                    float shade = 0.5f + 0.5f * Mathf.Sin(u * folds * Mathf.PI * 2f);
                    Color32 color = Color32.Lerp(dark, light, shade);
                    float dim = Mathf.Lerp(0.72f, 1f, v);
                    return new Color32((byte)(color.r * dim), (byte)(color.g * dim), (byte)(color.b * dim), 255);
                });
        }
    }
}
