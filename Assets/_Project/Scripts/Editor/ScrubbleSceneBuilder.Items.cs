using System;
using UnityEditor;
using UnityEngine;

namespace Scrubble.EditorTools
{
    /// <summary>
    /// Cartoon meshes for the saboteur's items and their impacts (tomato, shake bomb, poop, bat, crates, splats), generated with
    /// <see cref="MeshBuilder"/> and shaded with the vertex-coloured toon material (with a soft outline so they read at a glance).
    /// </summary>
    public static partial class ScrubbleSceneBuilder
    {
        private const string ItemMeshFolder = Root + "/Art/Generated/Meshes";

        private static Material itemMaterial;
        private static Material sparkMaterial;

        private static Mesh ItemMesh(string name, Action<MeshBuilder> build)
        {
            EnsureAssetFolder(ItemMeshFolder);
            var builder = new MeshBuilder();
            build(builder);
            Mesh mesh = builder.ToMesh("Item_" + name);
            string path = $"{ItemMeshFolder}/Item_{name}.asset";
            AssetDatabase.DeleteAsset(path);
            AssetDatabase.CreateAsset(mesh, path);
            return mesh;
        }

        /// <summary>An object showing <paramref name="mesh"/> with the item material (or the glowing spark one), no collider.</summary>
        private static GameObject ItemObject(string name, Transform parent, Mesh mesh, bool spark = false, Vector3? position = null, Vector3? scale = null, Quaternion? rotation = null)
        {
            if (itemMaterial == null)
            {
                itemMaterial = ToonMaterial("Toon_Items", Color.white, useVertexColor: true, outline: 0.012f, specular: 0.25f, rim: 0.12f);
                sparkMaterial = ToonMaterial("Toon_ItemSpark", new Color(1f, 0.85f, 0.3f), emission: new Color(3f, 2f, 0.6f), rim: 0f);
            }

            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = position ?? Vector3.zero;
            go.transform.localScale = scale ?? Vector3.one;
            go.transform.localRotation = rotation ?? Quaternion.identity;
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            go.AddComponent<MeshRenderer>().sharedMaterial = spark ? sparkMaterial : itemMaterial;
            return go;
        }

        private static Color32 C(string hex) => TheaterBuilder.Col(hex);

        // ---------- Meshes ----------

        /// <summary>A plump tomato (about 0.23 m wide) with a shine, a star of green leaves and a stem.</summary>
        private static Mesh TomatoMesh() => ItemMesh("Tomato", b =>
        {
            b.Sphere(Vector3.zero, new Vector3(0.115f, 0.1f, 0.115f), C("e22d1e"), 10, 16);
            b.Sphere(new Vector3(0.045f, 0.045f, 0.075f), new Vector3(0.028f, 0.016f, 0.012f), C("ff9a8a"), 5, 8, Quaternion.Euler(0f, 20f, -35f));
            for (int i = 0; i < 5; i++)
            {
                float angle = i / 5f * Mathf.PI * 2f;
                Vector3 center = new(Mathf.Cos(angle) * 0.05f, 0.092f, Mathf.Sin(angle) * 0.05f);
                b.Sphere(center, new Vector3(0.05f, 0.011f, 0.02f), C("3aa536"), 5, 8, Quaternion.Euler(0f, -angle * Mathf.Rad2Deg, -12f));
            }
            b.Cylinder(new Vector3(0f, 0.11f, 0f), 0.011f, 0.045f, 8, C("2d7a2a"), topRadius: 0.008f);
        });

        /// <summary>A round cartoon bomb with a gloss, a cap and a curly fuse (the spark is a separate glowing mesh).</summary>
        private static Mesh BombMesh() => ItemMesh("Bomb", b =>
        {
            b.Sphere(Vector3.zero, Vector3.one * 0.12f, C("7a45b5"), 10, 16);
            b.Sphere(new Vector3(0.05f, 0.06f, 0.07f), new Vector3(0.03f, 0.02f, 0.012f), C("d9baf5"), 5, 8, Quaternion.Euler(0f, 25f, -40f));
            b.Cylinder(new Vector3(0f, 0.122f, 0f), 0.04f, 0.04f, 12, C("3a3a46"), topRadius: 0.034f);
            Vector3 previous = new(0f, 0.14f, 0f);
            for (int i = 1; i <= 6; i++)
            {
                float t = i / 6f;
                Vector3 point = new(Mathf.Sin(t * 3.2f) * 0.045f, 0.14f + t * 0.07f, 0f);
                b.Cylinder((previous + point) * 0.5f, 0.0075f, (point - previous).magnitude, 6, C("5a4630"), Quaternion.FromToRotation(Vector3.up, (point - previous).normalized));
                previous = point;
            }
        });

        /// <summary>A red bomb with a white crossbones mark and a short fuse (about the size of the shake bomb).</summary>
        private static Mesh NeckBombMesh() => ItemMesh("NeckBomb", b =>
        {
            b.Sphere(Vector3.zero, Vector3.one * 0.12f, C("c4261f"), 10, 16);
            b.Sphere(new Vector3(0.05f, 0.06f, 0.07f), new Vector3(0.03f, 0.02f, 0.012f), C("ffb3a8"), 5, 8, Quaternion.Euler(0f, 25f, -40f));
            foreach (float angle in new[] { 40f, -40f })
                b.Cylinder(new Vector3(0f, -0.005f, 0.112f), 0.011f, 0.13f, 6, C("f4efe2"), Quaternion.Euler(0f, 0f, angle), topRadius: 0.011f);
            b.Sphere(new Vector3(0f, 0.04f, 0.1f), new Vector3(0.032f, 0.03f, 0.02f), C("f4efe2"), 6, 10);
            b.Cylinder(new Vector3(0f, 0.122f, 0f), 0.04f, 0.04f, 12, C("3a3a46"), topRadius: 0.034f);
            Vector3 previous = new(0f, 0.14f, 0f);
            for (int i = 1; i <= 5; i++)
            {
                float t = i / 5f;
                Vector3 point = new(Mathf.Sin(t * 3.2f) * 0.04f, 0.14f + t * 0.06f, 0f);
                b.Cylinder((previous + point) * 0.5f, 0.0075f, (point - previous).magnitude, 6, C("5a4630"), Quaternion.FromToRotation(Vector3.up, (point - previous).normalized));
                previous = point;
            }
        });

        /// <summary>The flash of a neck bomb going off: a ball with spikes of orange fire (about 0.6 m wide, scaled up in use).</summary>
        private static Mesh NeckBlastMesh() => ItemMesh("NeckBlast", b =>
        {
            b.Sphere(Vector3.zero, Vector3.one * 0.26f, C("ff9a2a"), 8, 14);
            var random = new System.Random(11);
            for (int i = 0; i < 18; i++)
            {
                Vector3 direction = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f).normalized;
                b.Cylinder(direction * 0.3f, 0.08f, 0.3f, 8, i % 2 == 0 ? C("ffd34a") : C("ff6a1a"), Quaternion.FromToRotation(Vector3.up, direction), topRadius: 0.005f);
            }
        });

        /// <summary>A round green flask with a cork and bubbles (about the size of the shake bomb).</summary>
        private static Mesh PotionMesh() => ItemMesh("Potion", b =>
        {
            b.Sphere(new Vector3(0f, 0f, 0f), new Vector3(0.115f, 0.105f, 0.115f), C("56c23a"), 10, 16);
            b.Sphere(new Vector3(0.05f, 0.05f, 0.07f), new Vector3(0.03f, 0.02f, 0.012f), C("d4fbb0"), 5, 8, Quaternion.Euler(0f, 25f, -40f));
            b.Cylinder(new Vector3(0f, 0.125f, 0f), 0.04f, 0.09f, 12, C("a8e8f0"), topRadius: 0.032f);
            b.Cylinder(new Vector3(0f, 0.19f, 0f), 0.034f, 0.04f, 12, C("8a5a2c"), topRadius: 0.04f);
            foreach (Vector3 bubble in new[] { new Vector3(-0.04f, 0.02f, 0.1f), new Vector3(0.02f, -0.04f, 0.105f), new Vector3(0.05f, 0.01f, 0.095f) })
                b.Sphere(bubble, Vector3.one * 0.016f, C("e8ffd0"), 5, 8);
        });

        private static Mesh SparkMesh() => ItemMesh("Spark", b =>
        {
            Vector3 tip = new(Mathf.Sin(3.2f) * 0.045f, 0.21f, 0f);
            b.Sphere(tip, Vector3.one * 0.022f, C("ffd34a"), 6, 10);
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f;
                Vector3 direction = new(Mathf.Cos(angle), Mathf.Sin(angle), 0f);
                b.Cylinder(tip + direction * 0.03f, 0.005f, 0.03f, 4, C("ffd34a"), Quaternion.FromToRotation(Vector3.up, direction));
            }
        });

        /// <summary>The classic swirl, with two googly eyes (about 0.32 m tall).</summary>
        private static Mesh PoopMesh() => ItemMesh("Poop", b =>
        {
            Color32 brown = C("7a4a22");
            Color32 light = C("92602f");
            b.Sphere(new Vector3(0f, 0.065f, 0f), new Vector3(0.15f, 0.075f, 0.15f), brown, 8, 16);
            b.Sphere(new Vector3(0f, 0.15f, 0f), new Vector3(0.115f, 0.065f, 0.115f), light, 8, 14);
            b.Sphere(new Vector3(0.005f, 0.225f, 0f), new Vector3(0.08f, 0.055f, 0.08f), brown, 8, 12);
            b.Cylinder(new Vector3(0.025f, 0.30f, 0f), 0.045f, 0.1f, 10, light, Quaternion.Euler(0f, 0f, -14f), topRadius: 0.004f);
            foreach (float side in new[] { -1f, 1f })
            {
                b.Sphere(new Vector3(side * 0.05f, 0.095f, 0.125f), new Vector3(0.036f, 0.04f, 0.02f), C("ffffff"), 6, 10);
                b.Sphere(new Vector3(side * 0.05f, 0.092f, 0.142f), new Vector3(0.017f, 0.02f, 0.01f), C("1b1218"), 5, 8);
            }
        });

        /// <summary>A baseball bat standing up from the origin (grip at the bottom), about 0.95 m long.</summary>
        private static Mesh BatMesh() => ItemMesh("Bat", b =>
        {
            Color32 grip = C("2a2025");
            Color32 wood = C("dba85d");
            const int sides = 18;
            b.Sphere(new Vector3(0f, 0.012f, 0f), new Vector3(0.042f, 0.02f, 0.042f), grip, 6, 14);
            b.Cylinder(new Vector3(0f, 0.14f, 0f), 0.024f, 0.26f, sides, grip, topRadius: 0.0215f);
            b.Torus(new Vector3(0f, 0.27f, 0f), 0.025f, 0.006f, C("d6263c"), 20, 6);
            b.Cylinder(new Vector3(0f, 0.37f, 0f), 0.0215f, 0.2f, sides, wood, topRadius: 0.03f);
            b.Cylinder(new Vector3(0f, 0.58f, 0f), 0.03f, 0.22f, sides, wood, topRadius: 0.042f);
            b.Cylinder(new Vector3(0f, 0.78f, 0f), 0.042f, 0.18f, sides, wood, topRadius: 0.043f);
            b.Sphere(new Vector3(0f, 0.87f, 0f), new Vector3(0.043f, 0.058f, 0.043f), wood, 8, sides);
            b.Torus(new Vector3(0f, 0.74f, 0f), 0.043f, 0.004f, C("f3e3c0"), 22, 5);
        });

        /// <summary>
        /// A cartoon chainsaw standing up from the origin like the bat (the rear handle at the bottom, the bar pointing up), about 0.85 m long:
        /// an orange body with a dark engine cover and a red stripe, a steel guide bar wrapped in a toothed chain.
        /// </summary>
        private static Mesh ChainsawMesh() => ItemMesh("Chainsaw", b =>
        {
            Color32 orange = C("ff7a1a");
            Color32 dark = C("2a2025");
            Color32 steel = C("c9ced6");
            Color32 red = C("d6263c");
            b.RoundedBox(new Vector3(0f, 0.17f, 0f), new Vector3(0.17f, 0.3f, 0.13f), 0.035f, orange, 3);
            b.RoundedBox(new Vector3(0f, 0.2f, 0.07f), new Vector3(0.11f, 0.19f, 0.03f), 0.012f, dark, 2);
            b.Torus(new Vector3(0f, 0.31f, 0f), 0.082f, 0.006f, red, 20, 6, Quaternion.Euler(90f, 0f, 0f));
            // The rear handle: a grip with a loop guard.
            b.Cylinder(new Vector3(0f, 0.025f, 0f), 0.024f, 0.1f, 12, dark);
            b.Torus(new Vector3(0f, 0.075f, 0f), 0.05f, 0.012f, dark, 16, 6, Quaternion.Euler(0f, 90f, 0f));
            // The guide bar and the chain around it.
            b.RoundedBox(new Vector3(0f, 0.6f, 0f), new Vector3(0.045f, 0.56f, 0.03f), 0.012f, steel, 2);
            b.RoundedBox(new Vector3(0f, 0.6f, 0f), new Vector3(0.062f, 0.575f, 0.02f), 0.008f, dark, 2);
            b.Sphere(new Vector3(0f, 0.885f, 0f), new Vector3(0.036f, 0.03f, 0.016f), dark, 6, 10);
            for (int i = 0; i < 10; i++)
            {
                float y = 0.34f + i * 0.055f;
                b.RoundedBox(new Vector3(0.033f, y, 0f), new Vector3(0.016f, 0.026f, 0.026f), 0.004f, steel, 1);
                b.RoundedBox(new Vector3(-0.033f, y + 0.027f, 0f), new Vector3(0.016f, 0.026f, 0.026f), 0.004f, steel, 1);
            }
        });

        /// <summary>A slatted wooden crate (about 0.46 x 0.26 x 0.34 m), open on top.</summary>
        private static Mesh CrateMesh() => ItemMesh("Crate", b =>
        {
            Color32 wood = C("b9814a");
            Color32 dark = C("8a5b30");
            b.RoundedBox(new Vector3(0f, 0.02f, 0f), new Vector3(0.44f, 0.04f, 0.32f), 0.01f, dark, 1);
            for (int i = 0; i < 3; i++)
            {
                float y = 0.06f + i * 0.075f;
                b.RoundedBox(new Vector3(0f, y, 0.16f), new Vector3(0.46f, 0.06f, 0.02f), 0.01f, wood, 1);
                b.RoundedBox(new Vector3(0f, y, -0.16f), new Vector3(0.46f, 0.06f, 0.02f), 0.01f, wood, 1);
                b.RoundedBox(new Vector3(0.22f, y, 0f), new Vector3(0.02f, 0.06f, 0.34f), 0.01f, wood, 1);
                b.RoundedBox(new Vector3(-0.22f, y, 0f), new Vector3(0.02f, 0.06f, 0.34f), 0.01f, wood, 1);
            }
            foreach (Vector2 corner in new[] { new Vector2(1, 1), new Vector2(-1, 1), new Vector2(1, -1), new Vector2(-1, -1) })
                b.RoundedBox(new Vector3(corner.x * 0.22f, 0.13f, corner.y * 0.16f), new Vector3(0.03f, 0.26f, 0.03f), 0.008f, dark, 1);
        });

        /// <summary>A cabbage head (about 0.34 m) of overlapping leaves.</summary>
        private static Mesh CabbageMesh() => ItemMesh("Cabbage", b =>
        {
            b.Sphere(new Vector3(0f, 0.15f, 0f), new Vector3(0.15f, 0.14f, 0.15f), C("8dcf5c"), 8, 14);
            for (int i = 0; i < 6; i++)
            {
                float angle = i / 6f * Mathf.PI * 2f;
                Vector3 center = new(Mathf.Cos(angle) * 0.1f, 0.14f, Mathf.Sin(angle) * 0.1f);
                b.Sphere(center, new Vector3(0.09f, 0.14f, 0.05f), i % 2 == 0 ? C("b6e585") : C("6fb84a"), 6, 10, Quaternion.Euler(0f, -angle * Mathf.Rad2Deg + 90f, Mathf.Cos(angle) * 10f));
            }
            b.Sphere(new Vector3(0f, 0.26f, 0f), new Vector3(0.07f, 0.04f, 0.07f), C("d8f5a8"), 6, 10);
        });

        /// <summary>A cartoon syringe lying along +Y from its plunger to its needle tip (about 0.4 m): clear barrel, green liquid, grip rings.</summary>
        private static Mesh NeedleMesh() => ItemMesh("Needle", b =>
        {
            Color32 glass = C("d6f1ff");
            Color32 liquid = C("63e38a");
            Color32 plastic = C("f2f2f5");
            Color32 steel = C("c9ced6");
            b.Cylinder(new Vector3(0f, 0.14f, 0f), 0.034f, 0.22f, 14, glass);
            b.Cylinder(new Vector3(0f, 0.12f, 0f), 0.028f, 0.16f, 14, liquid);
            b.Cylinder(new Vector3(0f, 0.255f, 0f), 0.05f, 0.016f, 14, plastic);
            b.Cylinder(new Vector3(0f, 0.285f, 0f), 0.012f, 0.06f, 8, plastic);
            b.Cylinder(new Vector3(0f, 0.32f, 0f), 0.034f, 0.014f, 14, plastic);
            b.Cylinder(new Vector3(0f, 0.012f, 0f), 0.045f, 0.012f, 14, plastic);
            b.Cylinder(new Vector3(0f, -0.045f, 0f), 0.022f, 0.05f, 10, steel, topRadius: 0.006f);
            b.Cylinder(new Vector3(0f, -0.115f, 0f), 0.006f, 0.1f, 8, steel, topRadius: 0.002f);
            b.Torus(new Vector3(0f, 0.2f, 0f), 0.035f, 0.004f, C("1fa760"), 16, 5);
            b.Torus(new Vector3(0f, 0.08f, 0f), 0.035f, 0.004f, C("1fa760"), 16, 5);
        });

        /// <summary>A round purple flask with a cork (about 0.3 m), the glow comes from its material's emission-free bright colours.</summary>
        private static Mesh SerumMesh() => ItemMesh("Serum", b =>
        {
            b.Sphere(new Vector3(0f, 0.11f, 0f), new Vector3(0.1f, 0.1f, 0.1f), C("a64cf0"), 10, 16);
            b.Sphere(new Vector3(0.04f, 0.15f, 0.07f), new Vector3(0.03f, 0.02f, 0.012f), C("efd9ff"), 5, 8, Quaternion.Euler(0f, 25f, -40f));
            b.Cylinder(new Vector3(0f, 0.235f, 0f), 0.034f, 0.09f, 12, C("cdb9e8"), topRadius: 0.03f);
            b.Cylinder(new Vector3(0f, 0.295f, 0f), 0.03f, 0.04f, 10, C("a8783f"));
            b.Torus(new Vector3(0f, 0.19f, 0f), 0.04f, 0.006f, C("f2d24a"), 18, 5);
            for (int i = 0; i < 4; i++)
            {
                float angle = i / 4f * Mathf.PI * 2f + 0.5f;
                b.Sphere(new Vector3(Mathf.Cos(angle) * 0.075f, 0.09f + i * 0.02f, Mathf.Sin(angle) * 0.075f), Vector3.one * 0.012f, C("f3dcff"), 4, 6);
            }
        });

        /// <summary>A flat splat that faces +Z: a blob with droplets around it, in a tint.</summary>
        private static Mesh SplatMesh(string name, string colour, string highlight, int seed) => ItemMesh(name, b =>
        {
            var random = new System.Random(seed);
            Color32 baseColor = C(colour);
            b.Sphere(Vector3.zero, new Vector3(0.24f, 0.24f, 0.03f), baseColor, 8, 16);
            for (int i = 0; i < 10; i++)
            {
                float angle = (i + (float)random.NextDouble() * 0.4f) / 10f * Mathf.PI * 2f;
                float distance = 0.2f + (float)random.NextDouble() * 0.12f;
                float size = 0.04f + (float)random.NextDouble() * 0.06f;
                Vector3 center = new(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0f);
                b.Sphere(center, new Vector3(size * 1.5f, size, 0.025f), baseColor, 6, 10, Quaternion.Euler(0f, 0f, angle * Mathf.Rad2Deg));
            }
            for (int i = 0; i < 4; i++)
            {
                float angle = (float)random.NextDouble() * Mathf.PI * 2f;
                float distance = 0.34f + (float)random.NextDouble() * 0.1f;
                b.Sphere(new Vector3(Mathf.Cos(angle) * distance, Mathf.Sin(angle) * distance, 0f), new Vector3(0.025f, 0.025f, 0.015f), baseColor, 5, 8);
            }
            b.Sphere(new Vector3(-0.07f, 0.08f, 0.02f), new Vector3(0.06f, 0.035f, 0.012f), C(highlight), 5, 10, Quaternion.Euler(0f, 0f, 30f));
        });

        /// <summary>A purple burst for the shake bomb: a puffy core with spikes all around.</summary>
        private static Mesh PuffMesh() => ItemMesh("Puff", b =>
        {
            b.Sphere(Vector3.zero, Vector3.one * 0.26f, C("9a5fd6"), 8, 14);
            var random = new System.Random(5);
            for (int i = 0; i < 14; i++)
            {
                Vector3 direction = new Vector3((float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f, (float)random.NextDouble() - 0.5f).normalized;
                b.Cylinder(direction * 0.3f, 0.07f, 0.26f, 8, i % 2 == 0 ? C("c79bf2") : C("7a45b5"), Quaternion.FromToRotation(Vector3.up, direction), topRadius: 0.005f);
            }
        });
    }
}
